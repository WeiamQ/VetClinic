using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // The clinic's opening hours (one row per open day). ONLY the admin can manage them.
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class ClinicHoursController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ClinicHoursController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /ClinicHours
        public async Task<IActionResult> Index()
        {
            var hours = await _db.ClinicHours
                .OrderBy(c => c.Day)
                .ToListAsync();

            return View(hours);
        }

        // GET /ClinicHours/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new ClinicHourFormVM());
        }

        // POST /ClinicHours/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClinicHourFormVM form)
        {
            await CheckDayIsFreeAsync(form);

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            _db.ClinicHours.Add(new ClinicHour
            {
                Day = form.Day!.Value,
                OpenTime = form.OpenTime!.Value,
                CloseTime = form.CloseTime!.Value
            });
            await _db.SaveChangesAsync();   // INSERT

            TempData["Message"] = $"Opening hours for {form.Day} were added.";
            return RedirectToAction(nameof(Index));   // PRG
        }

        // GET /ClinicHours/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hour = await _db.ClinicHours.FindAsync(id);
            if (hour is null)
            {
                return NotFound();
            }

            return View(new ClinicHourFormVM
            {
                Id = hour.Id,
                Day = hour.Day,
                OpenTime = hour.OpenTime,
                CloseTime = hour.CloseTime
            });
        }

        // POST /ClinicHours/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClinicHourFormVM form)
        {
            form.Id = id;   // the id comes from the URL, not from the form

            var hour = await _db.ClinicHours.FindAsync(id);
            if (hour is null)
            {
                return NotFound();
            }

            await CheckDayIsFreeAsync(form);

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            // Change tracking: EF sees the changes, no Update() call is needed
            hour.Day = form.Day!.Value;
            hour.OpenTime = form.OpenTime!.Value;
            hour.CloseTime = form.CloseTime!.Value;
            await _db.SaveChangesAsync();   // UPDATE

            TempData["Message"] = $"Opening hours for {form.Day} were updated.";
            return RedirectToAction(nameof(Index));
        }

        // POST /ClinicHours/Delete/5  -> the clinic becomes CLOSED on that day
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hour = await _db.ClinicHours.FindAsync(id);
            if (hour is null)
            {
                return NotFound();
            }

            _db.ClinicHours.Remove(hour);
            await _db.SaveChangesAsync();   // DELETE

            TempData["Message"] = $"The clinic is now closed on {hour.Day}.";
            return RedirectToAction(nameof(Index));
        }

        // Only ONE row per day: show a friendly message before the database refuses it
        private async Task CheckDayIsFreeAsync(ClinicHourFormVM form)
        {
            if (form.Day is null)
            {
                return;
            }

            bool taken = await _db.ClinicHours
                .AnyAsync(c => c.Day == form.Day && c.Id != form.Id);   // not itself (Edit)

            if (taken)
            {
                ModelState.AddModelError(nameof(form.Day),
                    $"{form.Day} already has opening hours. Please edit that row instead.");
            }
        }
    }
}