using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // "My Pets": every member manages ONLY their own pets
    [Authorize(Roles = DbSeeder.MemberRole)]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public PetsController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // The Id of the logged-in user.
        // It comes from the login cookie, which is encrypted and signed by the server,
        // so the user cannot change it 
        private string CurrentUserId => _userManager.GetUserId(User)!;

        // ⭐ IDOR protection: find a pet ONLY if it belongs to the logged-in user.
        // Another member's pet -> null -> 404.
        private async Task<Pet?> FindMyPetAsync(int id)
        {
            var userId = CurrentUserId;
            return await _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
        }

        // GET /Pets  -> only MY pets
        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId;
            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(pets);
        }

        // GET /Pets/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetFormVM());
        }

        // POST /Pets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetFormVM form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var pet = new Pet
            {
                Name = form.Name!.Trim(),
                Species = form.Species!.Trim(),
                Breed = form.Breed!.Trim(),
                BirthDate = form.BirthDate!.Value.Date,
                Weight = form.Weight ?? 0,
                OwnerId = CurrentUserId   // ⭐ the SERVER decides the owner, never the form
            };

            _db.Pets.Add(pet);
            await _db.SaveChangesAsync();

            TempData["Message"] = $"{pet.Name} was added.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Pets/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var pet = await FindMyPetAsync(id);
            if (pet is null)
            {
                return NotFound();   // not found OR not mine: the same answer
            }

            var form = new PetFormVM
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                Weight = pet.Weight
            };
            return View(form);
        }

        // POST /Pets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetFormVM form)
        {
            form.Id = id;

            var pet = await FindMyPetAsync(id);   // check the owner AGAIN on POST
            if (pet is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            pet.Name = form.Name!.Trim();
            pet.Species = form.Species!.Trim();
            pet.Breed = form.Breed!.Trim();
            pet.BirthDate = form.BirthDate!.Value.Date;
            pet.Weight = form.Weight ?? 0;

            await _db.SaveChangesAsync();

            TempData["Message"] = $"{pet.Name} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Pets/Delete/5  -> only asks
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var pet = await FindMyPetAsync(id);
            if (pet is null)
            {
                return NotFound();
            }

            return View(pet);
        }

        // POST /Pets/Delete/5  -> really deletes
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pet = await FindMyPetAsync(id);
            if (pet is null)
            {
                return NotFound();
            }

            bool hasAppointments = await _db.Appointments.AnyAsync(a => a.PetId == id);
            if (hasAppointments)
            {
                TempData["Error"] = $"{pet.Name} has appointments, so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _db.Pets.Remove(pet);   // its vaccinations are deleted too (Cascade)
            await _db.SaveChangesAsync();

            TempData["Message"] = $"{pet.Name} was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}