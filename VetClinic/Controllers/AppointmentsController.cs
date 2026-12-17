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

        // GET /Appointments/Reschedule/5  -> the "change time" form
        [HttpGet]
        public async Task<IActionResult> Reschedule(int id)
        {
            var appointment = await FindMyAppointmentAsync(id);
            if (appointment is null)
            {
                return NotFound();   // not found OR someone else's appointment (IDOR)
            }

            if (!CanChange(appointment))
            {
                TempData["Error"] = "Only a future pending or approved appointment can be changed.";
                return RedirectToAction(nameof(Index));
            }

            await FillRescheduleDataAsync(appointment);
            return View(new RescheduleAppointmentVM { Id = id, StartTime = appointment.StartTime });
        }

        // POST /Appointments/Reschedule/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, RescheduleAppointmentVM form)
        {
            form.Id = id;   // the id comes from the URL, not from the form

            var appointment = await FindMyAppointmentAsync(id);
            if (appointment is null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // The SAME rules as booking, in the service layer
                var result = await _appointmentService.RescheduleAsync(CurrentUserId, id, form.StartTime!.Value);

                if (result.Success)
                {
                    TempData["Message"] = "The time was changed. The appointment is waiting for approval again.";
                    return RedirectToAction(nameof(Index));   // PRG
                }

                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await FillRescheduleDataAsync(appointment);
            return View(form);
        }

        // POST /Appointments/Cancel/5  -> the owner cancels a future appointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var appointment = await FindMyAppointmentAsync(id);   // IDOR
            if (appointment is null)
            {
                return NotFound();
            }

            if (!CanChange(appointment))
            {
                TempData["Error"] = "This appointment cannot be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _db.SaveChangesAsync();

            TempData["Message"] = "The appointment was cancelled.";
            return RedirectToAction(nameof(Index));
        }

        // Helpers 

        // One of MY appointments (with pet, service and vet), or null
        private async Task<Appointment?> FindMyAppointmentAsync(int id)
        {
            var userId = CurrentUserId;
            return await _db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);
        }

        // A future appointment that is Pending or Approved can be changed or cancelled
        private static bool CanChange(Appointment a) =>
            a.StartTime > DateTime.Now
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved);

        // Data for the Reschedule page: the appointment and the working hours of ITS vet
        private async Task FillRescheduleDataAsync(Appointment appointment)
        {
            ViewData["Appointment"] = appointment;
            ViewData["Hours"] = await _db.Availabilities
                .Where(a => a.VeterinarianId == appointment.VeterinarianId)
                .OrderBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }

        // Drop-down lists and the working hours for the booking form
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

            // The vets as a LIST (not a SelectList),
            // because each <option> needs an extra data-services attribute for jQuery
            ViewData["VetList"] = await _db.Veterinarians
                .Include(v => v.Services)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            // Working hours, so the member can choose a good time
            ViewData["Hours"] = await _db.Availabilities
                .OrderBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }
    }
}