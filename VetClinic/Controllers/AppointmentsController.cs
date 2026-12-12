using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // "My Appointments": a member books and sees ONLY their own appointments
    [Authorize(Roles = DbSeeder.MemberRole)]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(ApplicationDbContext db,
                                      UserManager<IdentityUser> userManager,
                                      IAppointmentService appointmentService)
        {
            _db = db;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // GET /Appointments  -> my appointments, newest first
        public async Task<IActionResult> Index()
        {
            var userId = CurrentUserId;
            var appointments = await _db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .Where(a => a.Pet!.OwnerId == userId)   // only appointments of MY pets
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

            return View(appointments);
        }

        // GET /Appointments/Book
        [HttpGet]
        public async Task<IActionResult> Book()
        {
            await FillBookingListsAsync();
            return View(new BookAppointmentVM());
        }

        // POST /Appointments/Book
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(BookAppointmentVM form)
        {
            if (ModelState.IsValid)
            {
                // ALL business rules are in the service layer (shared with API and MCP)
                var result = await _appointmentService.CreateAsync(
                    CurrentUserId,
                    form.PetId!.Value,
                    form.ServiceId!.Value,
                    form.VeterinarianId!.Value,
                    form.StartTime!.Value);

                if (result.Success)
                {
                    TempData["Message"] = "Your appointment was created and is waiting for approval.";
                    return RedirectToAction(nameof(Index));   // PRG
                }

                // The service explains why: show it at the top of the form
                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await FillBookingListsAsync();
            return View(form);
        }

        // POST /Appointments/Cancel/5  -> the owner cancels a future appointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = CurrentUserId;
            var appointment = await _db.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);   // IDOR
            if (appointment is null)
            {
                return NotFound();
            }

            bool canCancel = appointment.StartTime > DateTime.Now
                && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Approved);

            if (!canCancel)
            {
                TempData["Error"] = "This appointment cannot be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _db.SaveChangesAsync();

            TempData["Message"] = "The appointment was cancelled.";
            return RedirectToAction(nameof(Index));
        }

        // Drop-down lists and the working hours table for the booking form
        private async Task FillBookingListsAsync()
        {
            var userId = CurrentUserId;

            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();
            ViewData["Pets"] = new SelectList(pets, "Id", "Name");

            var services = await _db.Services.OrderBy(s => s.Name).ToListAsync();
            ViewData["ServicesList"] = new SelectList(
                services.Select(s => new { s.Id, Text = $"{s.Name} - {s.DurationMinutes} min - {s.Price:0.00} TL" }),
                "Id", "Text");

            var vets = await _db.Veterinarians
                .Include(v => v.Services)
                .OrderBy(v => v.FullName)
                .ToListAsync();
            ViewData["Vets"] = new SelectList(
                vets.Select(v => new { v.Id, Text = $"{v.FullName} ({string.Join(", ", v.Services.Select(s => s.Name))})" }),
                "Id", "Text");

            // Working hours, so the member can choose a good time
            ViewData["Hours"] = await _db.Availabilities
                .Include(a => a.Veterinarian)
                .OrderBy(a => a.Veterinarian!.FullName)
                .ThenBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }
    }
}