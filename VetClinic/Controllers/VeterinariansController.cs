using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // Admin panel: veterinarians (CRUD), their services and their login accounts
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        // DI gives us TWO services: the database and the user manager
        public VeterinariansController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET /Veterinarians
        public async Task<IActionResult> Index()
        {
            var vets = await _db.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.User)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            return View(vets);
        }

        // GET /Veterinarians/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await FillFormListsAsync(null);
            return View(new VeterinarianFormVM());
        }

        // POST /Veterinarians/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinarianFormVM form)
        {
            await CheckUserAsync(form);

            if (!ModelState.IsValid)
            {
                await FillFormListsAsync(null);
                return View(form);
            }

            var vet = new Veterinarian
            {
                FullName = form.FullName!.Trim(),
                Specialty = form.Specialty!.Trim(),
                Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
                UserId = string.IsNullOrEmpty(form.UserId) ? null : form.UserId,
                // Many-to-many: turn the checked Ids into Service objects
                Services = await _db.Services
                    .Where(s => form.SelectedServiceIds.Contains(s.Id))
                    .ToListAsync()
            };

            _db.Veterinarians.Add(vet);
            await _db.SaveChangesAsync();   

            await MakeVeterinarianAsync(vet.UserId);

            TempData["Message"] = $"Veterinarian \"{vet.FullName}\" was added.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Veterinarians/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            
            var vet = await _db.Veterinarians
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet is null)
            {
                return NotFound();
            }

            var form = new VeterinarianFormVM
            {
                Id = vet.Id,
                FullName = vet.FullName,
                Specialty = vet.Specialty,
                Phone = vet.Phone,
                UserId = vet.UserId,
                SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
            };

            await FillFormListsAsync(vet.Id);
            return View(form);
        }

        // POST /Veterinarians/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinarianFormVM form)
        {
            form.Id = id;   // the address decides which vet is edited

            var vet = await _db.Veterinarians
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet is null)
            {
                return NotFound();
            }

            await CheckUserAsync(form);

            if (!ModelState.IsValid)
            {
                await FillFormListsAsync(vet.Id);
                return View(form);
            }

            var oldUserId = vet.UserId;
            var newUserId = string.IsNullOrEmpty(form.UserId) ? null : form.UserId;

            vet.FullName = form.FullName!.Trim();
            vet.Specialty = form.Specialty!.Trim();
            vet.Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim();
            vet.UserId = newUserId;

            // Many-to-many: remove the unchecked services, add the newly checked ones.
            // EF Core writes the changes to the join table.
            vet.Services.RemoveAll(s => !form.SelectedServiceIds.Contains(s.Id));
            var selected = await _db.Services
                .Where(s => form.SelectedServiceIds.Contains(s.Id))
                .ToListAsync();
            foreach (var service in selected)
            {
                if (!vet.Services.Any(s => s.Id == service.Id))
                {
                    vet.Services.Add(service);
                }
            }

            await _db.SaveChangesAsync();

            // If the account changed: the old one becomes Member again, the new one Veterinarian
            if (oldUserId != newUserId)
            {
                await MakeMemberAsync(oldUserId);
                await MakeVeterinarianAsync(newUserId);
            }

            TempData["Message"] = $"Veterinarian \"{vet.FullName}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Veterinarians/Delete/5  -> only asks
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var vet = await _db.Veterinarians
                .Include(v => v.Services)
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet is null)
            {
                return NotFound();
            }

            return View(vet);
        }

        // POST /Veterinarians/Delete/5  -> really deletes
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vet = await _db.Veterinarians.FindAsync(id);
            if (vet is null)
            {
                return NotFound();
            }

            bool hasAppointments = await _db.Appointments.AnyAsync(a => a.VeterinarianId == id);
            if (hasAppointments)
            {
                TempData["Error"] = $"Veterinarian \"{vet.FullName}\" has appointments, so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            var userId = vet.UserId;

            _db.Veterinarians.Remove(vet);   // availabilities and join rows are deleted too (Cascade)
            await _db.SaveChangesAsync();

            await MakeMemberAsync(userId);   // the account goes back to Member

            TempData["Message"] = $"Veterinarian \"{vet.FullName}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

       

        // Lists for the form: all services (checkboxes) and the accounts that can be linked (drop-down)
        private async Task FillFormListsAsync(int? vetId)
        {
            ViewData["Services"] = await _db.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            // Accounts already linked to ANOTHER veterinarian cannot be chosen
            var takenUserIds = await _db.Veterinarians
                .Where(v => v.UserId != null && v.Id != vetId)
                .Select(v => v.UserId!)
                .ToListAsync();

            // The admin account cannot be a veterinarian
            var admins = await _userManager.GetUsersInRoleAsync(DbSeeder.AdminRole);
            var adminIds = admins.Select(a => a.Id).ToList();

            var users = await _userManager.Users
                .Where(u => !takenUserIds.Contains(u.Id) && !adminIds.Contains(u.Id))
                .OrderBy(u => u.Email)
                .ToListAsync();

            
            ViewData["Users"] = new SelectList(users, "Id", "Email");
        }


        private async Task CheckUserAsync(VeterinarianFormVM form)
        {
            if (string.IsNullOrEmpty(form.UserId))
            {
                return;   // no account chosen: that is allowed
            }

            var user = await _userManager.FindByIdAsync(form.UserId);
            if (user is null)
            {
                ModelState.AddModelError(nameof(form.UserId), "This account does not exist.");
                return;
            }

            if (await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole))
            {
                ModelState.AddModelError(nameof(form.UserId), "The admin account cannot be a veterinarian.");
                return;
            }

            bool taken = await _db.Veterinarians
                .AnyAsync(v => v.UserId == form.UserId && v.Id != form.Id);
            if (taken)
            {
                ModelState.AddModelError(nameof(form.UserId), "This account is already linked to another veterinarian.");
            }
        }

        // Member -> Veterinarian
        private async Task MakeVeterinarianAsync(string? userId)
        {
            if (userId is null) return;
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return;

            if (await _userManager.IsInRoleAsync(user, DbSeeder.MemberRole))
                await _userManager.RemoveFromRoleAsync(user, DbSeeder.MemberRole);
            if (!await _userManager.IsInRoleAsync(user, DbSeeder.VetRole))
                await _userManager.AddToRoleAsync(user, DbSeeder.VetRole);
        }

        // Veterinarian -> Member
        private async Task MakeMemberAsync(string? userId)
        {
            if (userId is null) return;
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return;

            if (await _userManager.IsInRoleAsync(user, DbSeeder.VetRole))
                await _userManager.RemoveFromRoleAsync(user, DbSeeder.VetRole);
            if (!await _userManager.IsInRoleAsync(user, DbSeeder.MemberRole))
                await _userManager.AddToRoleAsync(user, DbSeeder.MemberRole);
        }
    }
}