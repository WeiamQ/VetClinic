using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // Admin panel: services of the clinic (CRUD).
    // Only users in the Admin role can open these pages.
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _db;

      
        public ServicesController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /Services  -> list of all services
        public async Task<IActionResult> Index()
        {
            var services = await _db.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(services);
        }

        // GET /Services/Create  -> show the empty form
        [HttpGet]
        public IActionResult Create()
        {
            return View(new ServiceFormVM());
        }

        // POST /Services/Create  -> save the new service
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceFormVM form)
        {
            // Business rule the name must be unique
            await CheckNameIsUnique(form);

            if (!ModelState.IsValid)
            {
                return View(form);   // 200: the same form, with the errors
            }

            // We create the entity ourselves from the ViewModel 
            var service = new Service
            {
                Name = form.Name!.Trim(),
                DurationMinutes = form.DurationMinutes ?? 0,
                Price = form.Price ?? 0
            };

            _db.Services.Add(service);
            await _db.SaveChangesAsync();   // INSERT

            TempData["Message"] = $"Service \"{service.Name}\" was added.";
            return RedirectToAction(nameof(Index));   
        }

        // GET /Services/Edit/5  -> show the form filled with the service
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _db.Services.FindAsync(id);
            if (service is null)
            {
                return NotFound();
            }

            var form = new ServiceFormVM
            {
                Id = service.Id,
                Name = service.Name,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price
            };
            return View(form);
        }

        // POST /Services/Edit/5  -> save the changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceFormVM form)
        {
            // The ADDRESS decides which service is edited, not the form
            form.Id = id;

            var service = await _db.Services.FindAsync(id);
            if (service is null)
            {
                return NotFound();
            }

            await CheckNameIsUnique(form);

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            service.Name = form.Name!.Trim();
            service.DurationMinutes = form.DurationMinutes ?? 0;
            service.Price = form.Price ?? 0;

            // No _db.Update(): EF Core tracks the changes 
            await _db.SaveChangesAsync();   // UPDATE (only the changed columns)

            TempData["Message"] = $"Service \"{service.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Services/Delete/5  -> only ASKS "are you sure?"
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _db.Services.FindAsync(id);
            if (service is null)
            {
                return NotFound();
            }

            return View(service);
        }

        // POST /Services/Delete/5  -> really deletes
        // (GET and POST have the same parameter, so the POST method needs another name)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _db.Services.FindAsync(id);
            if (service is null)
            {
                return NotFound();
            }

            // Appointments are protected with Restrict (see ApplicationDbContext)
            bool hasAppointments = await _db.Appointments.AnyAsync(a => a.ServiceId == id);
            if (hasAppointments)
            {
                TempData["Error"] = $"Service \"{service.Name}\" has appointments, so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _db.Services.Remove(service);
            await _db.SaveChangesAsync();   // DELETE

            TempData["Message"] = $"Service \"{service.Name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Adds an error to the Name field if another service already has this name
        private async Task CheckNameIsUnique(ServiceFormVM form)
        {
            if (string.IsNullOrWhiteSpace(form.Name))
            {
                return;   // [Required] already reports this
            }

            var name = form.Name.Trim().ToLower();
            bool exists = await _db.Services
                .AnyAsync(s => s.Name.ToLower() == name && s.Id != form.Id);

            if (exists)
            {
                ModelState.AddModelError(nameof(form.Name), "A service with this name already exists.");
            }
        }
    }
}