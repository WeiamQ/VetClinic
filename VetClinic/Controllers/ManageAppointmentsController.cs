using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;
using VetClinic.ViewModels;

namespace VetClinic.Controllers
{
    // Admin: manages ALL appointments.
    // Veterinarian: manages ONLY their own appointments (approve, reject, complete + note).
    [Authorize(Roles = DbSeeder.AdminRole + "," + DbSeeder.VetRole)]
    public class ManageAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public ManageAppointmentsController(ApplicationDbContext db,
                                            UserManager<IdentityUser> userManager,
                                            IAppointmentService appointmentService)
        {
            _db = db;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        // ⭐ The appointments this user is allowed to see:
        //    Admin -> all, Veterinarian -> only their own (IDOR protection)
        private async Task<IQueryable<Appointment>> VisibleAppointmentsAsync()
        {
            IQueryable<Appointment> query = _db.Appointments
                .Include(a => a.Pet).ThenInclude(p => p!.Owner)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service);

            if (User.IsInRole(DbSeeder.AdminRole))
            {
                return query;
            }

            var userId = _userManager.GetUserId(User);
            var vet = await _db.Veterinarians.FirstOrDefaultAsync(v => v.UserId == userId);
            if (vet is null)
            {
                return query.Where(a => false);   // a vet account without a vet profile sees nothing
            }

            return query.Where(a => a.VeterinarianId == vet.Id);
        }

        // Can this user touch this appointment?
        private async Task<bool> CanManageAsync(int id)
        {
            var query = await VisibleAppointmentsAsync();
            return await query.AnyAsync(a => a.Id == id);
        }

        // GET /ManageAppointments?status=Pending
        public async Task<IActionResult> Index(AppointmentStatus? status)
        {
            var query = await VisibleAppointmentsAsync();

            // Optional filter from the query string
            if (status is not null)
            {
                query = query.Where(a => a.Status == status);
            }

            var appointments = await query
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            ViewData["Status"] = status;
            return View(appointments);
        }

        // POST /ManageAppointments/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            if (!await CanManageAsync(id))
            {
                return NotFound();
            }

            var error = await _appointmentService.ApproveAsync(id);   // the rule is in the service layer
            if (error is null)
                TempData["Message"] = "The appointment was approved.";
            else
                TempData["Error"] = error;

            return RedirectToAction(nameof(Index));
        }

        // POST /ManageAppointments/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            if (!await CanManageAsync(id))
            {
                return NotFound();
            }

            var error = await _appointmentService.RejectAsync(id);
            if (error is null)
                TempData["Message"] = "The appointment was rejected.";
            else
                TempData["Error"] = error;

            return RedirectToAction(nameof(Index));
        }

        // GET /ManageAppointments/Complete/5  -> the note form
        [HttpGet]
        public async Task<IActionResult> Complete(int id)
        {
            var query = await VisibleAppointmentsAsync();
            var appointment = await query.FirstOrDefaultAsync(a => a.Id == id);
            if (appointment is null)
            {
                return NotFound();
            }

            if (appointment.Status != AppointmentStatus.Approved)
            {
                TempData["Error"] = "Only an approved appointment can be completed.";
                return RedirectToAction(nameof(Index));
            }

            if (appointment.StartTime > DateTime.Now)
            {
                TempData["Error"] = "An appointment can be completed only after its start time.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["Appointment"] = appointment;
            return View(new CompleteAppointmentVM { Id = id });
        }

        // POST /ManageAppointments/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id, CompleteAppointmentVM form)
        {
            form.Id = id;

            var query = await VisibleAppointmentsAsync();
            var appointment = await query.FirstOrDefaultAsync(a => a.Id == id);
            if (appointment is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["Appointment"] = appointment;
                return View(form);
            }

            var error = await _appointmentService.CompleteAsync(id, form.ExaminationNote);
            if (error is null)
                TempData["Message"] = "The appointment was completed and the note was saved.";
            else
                TempData["Error"] = error;

            return RedirectToAction(nameof(Index));
        }

        // POST /ManageAppointments/Delete/5
        // Only the ADMIN can delete an appointment record (veterinarians cannot).
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = DbSeeder.AdminRole)]
        public async Task<IActionResult> Delete(int id)
        {
            var appointment = await _db.Appointments.FindAsync(id);
            if (appointment is null)
            {
                return NotFound();
            }

            _db.Appointments.Remove(appointment);
            await _db.SaveChangesAsync();   // DELETE

            TempData["Message"] = "The appointment was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}