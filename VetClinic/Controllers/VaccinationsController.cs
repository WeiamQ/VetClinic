using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // Vaccination records of the logged-in member's pets
    [Authorize(Roles = DbSeeder.MemberRole)]
    public class VaccinationsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public VaccinationsController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // IDOR protection: a pet ONLY if it belongs to the logged-in user
        private async Task<Pet?> FindMyPetAsync(int petId)
        {
            var userId = CurrentUserId;
            return await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId);
        }

        // GET /Vaccinations?petId=1  -> vaccinations of MY pet number 1
        public async Task<IActionResult> Index(int petId)
        {
            var pet = await FindMyPetAsync(petId);
            if (pet is null)
            {
                return NotFound();
            }

            var vaccinations = await _db.Vaccinations
                .Where(v => v.PetId == petId)
                .OrderByDescending(v => v.DateGiven)   // newest first
                .ToListAsync();

            ViewData["Pet"] = pet;
            return View(vaccinations);
        }

        // GET /Vaccinations/Create?petId=1
        [HttpGet]
        public async Task<IActionResult> Create(int petId)
        {
            var pet = await FindMyPetAsync(petId);
            if (pet is null)
            {
                return NotFound();
            }

            ViewData["Pet"] = pet;
            return View(new VaccinationFormVM { PetId = petId });
        }

        // POST /Vaccinations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccinationFormVM form)
        {
            // ⭐ PetId came from a hidden field: check the owner AGAIN 
            var pet = await FindMyPetAsync(form.PetId);
            if (pet is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["Pet"] = pet;
                return View(form);
            }

            var vaccination = new Vaccination
            {
                PetId = pet.Id,
                VaccineName = form.VaccineName!.Trim(),
                DateGiven = form.DateGiven!.Value.Date,
                NextDoseDate = form.NextDoseDate?.Date
            };

            _db.Vaccinations.Add(vaccination);
            await _db.SaveChangesAsync();

            TempData["Message"] = $"{vaccination.VaccineName} was added.";
            return RedirectToAction(nameof(Index), new { petId = pet.Id });
        }
        // GET /Vaccinations/Edit/7
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vaccination = await FindMyVaccinationAsync(id);
            if (vaccination is null)
            {
                return NotFound();
            }

            ViewData["Pet"] = vaccination.Pet;
            return View(new VaccinationFormVM
            {
                Id = vaccination.Id,
                PetId = vaccination.PetId,
                VaccineName = vaccination.VaccineName,
                DateGiven = vaccination.DateGiven,
                NextDoseDate = vaccination.NextDoseDate
            });
        }

        // POST /Vaccinations/Edit/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VaccinationFormVM form)
        {
            form.Id = id;

            // The owner is checked through the pet, AGAIN on POST (IDOR)
            var vaccination = await FindMyVaccinationAsync(id);
            if (vaccination is null)
            {
                return NotFound();
            }

            // The pet cannot be changed from the form: always the vaccination's own pet
            form.PetId = vaccination.PetId;

            if (!ModelState.IsValid)
            {
                ViewData["Pet"] = vaccination.Pet;
                return View(form);
            }

            vaccination.VaccineName = form.VaccineName!.Trim();
            vaccination.DateGiven = form.DateGiven!.Value.Date;
            vaccination.NextDoseDate = form.NextDoseDate?.Date;

            await _db.SaveChangesAsync();   // UPDATE (change tracking, no _db.Update())

            TempData["Message"] = $"{vaccination.VaccineName} was updated.";
            return RedirectToAction(nameof(Index), new { petId = vaccination.PetId });
        }

        // IDOR protection: a vaccination ONLY if its pet belongs to the logged-in user
        private async Task<Vaccination?> FindMyVaccinationAsync(int id)
        {
            var userId = CurrentUserId;
            return await _db.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);
        }
        // POST /Vaccinations/Delete/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            // The vaccination itself has no owner: its PET has. Check through the pet.
            var userId = CurrentUserId;
            var vaccination = await _db.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);
            if (vaccination is null)
            {
                return NotFound();
            }

            var petId = vaccination.PetId;

            _db.Vaccinations.Remove(vaccination);
            await _db.SaveChangesAsync();

            TempData["Message"] = "The vaccination record was deleted.";
            return RedirectToAction(nameof(Index), new { petId });
        }
    }
}