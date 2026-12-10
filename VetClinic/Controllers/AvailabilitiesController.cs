using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // Admin panel: the weekly availability times of ONE veterinarian
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class AvailabilitiesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AvailabilitiesController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /Availabilities?vetId=3  -> the times of veterinarian 3
        public async Task<IActionResult> Index(int vetId)
        {
            var vet = await _db.Veterinarians.FindAsync(vetId);
            if (vet is null)
            {
                return NotFound();
            }

            var times = await _db.Availabilities
                .Where(a => a.VeterinarianId == vetId)
                .OrderBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .ToListAsync();

            ViewData["Vet"] = vet;   // side data: the vet's name for the title
            return View(times);
        }

        // GET /Availabilities/Create?vetId=3
        [HttpGet]
        public async Task<IActionResult> Create(int vetId)
        {
            var vet = await _db.Veterinarians.FindAsync(vetId);
            if (vet is null)
            {
                return NotFound();
            }

            ViewData["Vet"] = vet;
            return View(new AvailabilityFormVM { VeterinarianId = vetId });
        }

        // POST /Availabilities/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AvailabilityFormVM form)
        {
            var vet = await _db.Veterinarians.FindAsync(form.VeterinarianId);
            if (vet is null)
            {
                return NotFound();
            }

            // Business rule: times of the same vet on the same day must not overlap.
            if (ModelState.IsValid)
            {
                // 1) Ask the database only for this vet's times on this day (small list)
                var sameDay = await _db.Availabilities
                    .Where(a => a.VeterinarianId == form.VeterinarianId && a.Day == form.Day)
                    .ToListAsync();

                // 2) Compare the times in memory, consciously (Week 11, client evaluation)
                //    Two ranges overlap if: newStart < oldEnd AND oldStart < newEnd
                bool overlaps = sameDay.Any(a =>
                    form.StartTime < a.EndTime && a.StartTime < form.EndTime);

                if (overlaps)
                {
                    ModelState.AddModelError(string.Empty,
                        "This time overlaps with another availability of this veterinarian on the same day.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewData["Vet"] = vet;
                return View(form);
            }

            var availability = new Availability
            {
                VeterinarianId = form.VeterinarianId,
                Day = form.Day!.Value,
                StartTime = form.StartTime!.Value,
                EndTime = form.EndTime!.Value
            };

            _db.Availabilities.Add(availability);
            await _db.SaveChangesAsync();

            TempData["Message"] = $"{availability.Day} {availability.StartTime:HH\\:mm}-{availability.EndTime:HH\\:mm} was added.";
            return RedirectToAction(nameof(Index), new { vetId = form.VeterinarianId });
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var availability = await _db.Availabilities.FindAsync(id);
            if (availability is null)
            {
                return NotFound();
            }

            var vetId = availability.VeterinarianId;

            _db.Availabilities.Remove(availability);
            await _db.SaveChangesAsync();

            TempData["Message"] = "The availability time was deleted.";
            return RedirectToAction(nameof(Index), new { vetId });
        }
    }
}