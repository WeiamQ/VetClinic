using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class AppointmentService : IAppointmentService
    {
        // Free times are offered every 15 minutes (09:00, 09:15, 09:30 ...)
        private const int SlotStepMinutes = 15;

        private readonly ApplicationDbContext _db;

        public AppointmentService(ApplicationDbContext db)
        {
            _db = db;
        }

        // ---------- Create ----------

        public async Task<BookingResult> CreateAsync(string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime)
        {
            // Rule 1: the pet must belong to this owner (IDOR protection)
            var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
            if (pet is null)
                return BookingResult.Fail("Pet not found.");

            var service = await _db.Services.FindAsync(serviceId);
            if (service is null)
                return BookingResult.Fail("Service not found.");

            // Rule 2: the veterinarian must give this service
            var vet = await _db.Veterinarians
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);
            if (vet is null)
                return BookingResult.Fail("Veterinarian not found.");
            if (!vet.Services.Any(s => s.Id == serviceId))
                return BookingResult.Fail($"{vet.FullName} does not give the service \"{service.Name}\".");

            // Rules 3, 4, 5, 6: the time (shared with RescheduleAsync)
            var timeError = await CheckTimeAsync(pet, vet, startTime, service.DurationMinutes, ignoreAppointmentId: null);
            if (timeError is not null)
                return BookingResult.Fail(timeError);

            // All rules passed: create the appointment
            var appointment = new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ServiceId = service.Id,
                StartTime = startTime,
                DurationMinutes = service.DurationMinutes,   // copied at booking time
                Price = service.Price,                       // copied at booking time
                Status = AppointmentStatus.Pending           // always starts as "Bekliyor"
            };

            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();

            return BookingResult.Ok(appointment);
        }

        // ---------- Reschedule (the owner changes the time) ----------

        public async Task<BookingResult> RescheduleAsync(string ownerId, int appointmentId, DateTime newStartTime)
        {
            // Only MY appointment (IDOR protection)
            var appointment = await _db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Pet!.OwnerId == ownerId);
            if (appointment is null)
                return BookingResult.Fail("Appointment not found.");

            bool isActive = appointment.Status == AppointmentStatus.Pending
                         || appointment.Status == AppointmentStatus.Approved;
            if (!isActive || appointment.StartTime <= DateTime.Now)
                return BookingResult.Fail("Only a future pending or approved appointment can be changed.");

            if (newStartTime == appointment.StartTime)
                return BookingResult.Fail("Please choose a different time.");

            // The SAME time rules as booking. The appointment itself is ignored in the conflict check.
            // The duration was copied at booking time, so we use the appointment's own duration.
            var timeError = await CheckTimeAsync(appointment.Pet!, appointment.Veterinarian!,
                                                 newStartTime, appointment.DurationMinutes, appointment.Id);
            if (timeError is not null)
                return BookingResult.Fail(timeError);

            appointment.StartTime = newStartTime;
            appointment.Status = AppointmentStatus.Pending;   // the vet must approve the new time
            await _db.SaveChangesAsync();

            return BookingResult.Ok(appointment);
        }

        // ---------- The time rules, in ONE place (used by Create and Reschedule) ----------
        // Returns null if the time is OK, or the reason why it is not.
        private async Task<string?> CheckTimeAsync(Pet pet, Veterinarian vet, DateTime startTime,
                                                   int durationMinutes, int? ignoreAppointmentId)
        {
            // Rule 3: the appointment must be in the future
            if (startTime <= DateTime.Now)
                return "The appointment time must be in the future.";

            // The service duration is part of the calculation (assignment requirement)
            var endTime = startTime.AddMinutes(durationMinutes);
            if (endTime.Date != startTime.Date)
                return "The appointment must end on the same day.";

            var start = TimeOnly.FromDateTime(startTime);
            var end = TimeOnly.FromDateTime(endTime);

            // Rule 4: the CLINIC must be open during the whole appointment
            var clinic = await _db.ClinicHours.FirstOrDefaultAsync(c => c.Day == startTime.DayOfWeek);
            if (clinic is null)
                return $"The clinic is closed on {startTime.DayOfWeek}.";
            if (start < clinic.OpenTime || end > clinic.CloseTime)
                return $"The clinic is open on {startTime.DayOfWeek} from {clinic.OpenTime:HH\\:mm} to {clinic.CloseTime:HH\\:mm}.";

            // Rule 5: the whole appointment must be inside the VET's availability on that day
            var dayTimes = await _db.Availabilities
                .Where(a => a.VeterinarianId == vet.Id && a.Day == startTime.DayOfWeek)
                .ToListAsync();

            bool insideWorkingHours = dayTimes.Any(a => start >= a.StartTime && end <= a.EndTime);

            if (!insideWorkingHours)
            {
                if (dayTimes.Count == 0)
                    return $"{vet.FullName} does not work on {startTime.DayOfWeek}.";

                var hours = string.Join(", ", dayTimes
                    .OrderBy(a => a.StartTime)
                    .Select(a => $"{a.StartTime:HH\\:mm}-{a.EndTime:HH\\:mm}"));
                return $"{vet.FullName} is not available at this time. Working hours on {startTime.DayOfWeek}: {hours}.";
            }

            // Rule 6: no conflict with other active appointments (Pending or Approved)
            var dayStart = startTime.Date;
            var dayEnd = dayStart.AddDays(1);

            var sameDay = await _db.Appointments
                .Where(a => a.StartTime >= dayStart && a.StartTime < dayEnd
                         && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                         && (a.VeterinarianId == vet.Id || a.PetId == pet.Id)
                         && (ignoreAppointmentId == null || a.Id != ignoreAppointmentId))   // not itself
                .ToListAsync();

            // Two appointments overlap if: newStart < oldEnd AND oldStart < newEnd
            var conflict = sameDay.FirstOrDefault(a =>
                startTime < a.StartTime.AddMinutes(a.DurationMinutes) && a.StartTime < endTime);

            if (conflict is not null)
            {
                var from = conflict.StartTime.ToString("HH:mm");
                var to = conflict.StartTime.AddMinutes(conflict.DurationMinutes).ToString("HH:mm");

                if (conflict.VeterinarianId == vet.Id)
                    return $"This time conflicts with another appointment of {vet.FullName} ({from}-{to}).";

                return $"{pet.Name} already has another appointment at this time ({from}-{to}).";
            }

            return null;   // the time is OK
        }

        // ---------- Free times (used by the MCP tool "uygun_saatler") ----------

        public async Task<SlotsResult> GetAvailableSlotsAsync(int serviceId, int veterinarianId, DateTime date)
        {
            var service = await _db.Services.FindAsync(serviceId);
            if (service is null)
                return SlotsResult.Fail("Service not found.");

            var vet = await _db.Veterinarians
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);
            if (vet is null)
                return SlotsResult.Fail("Veterinarian not found.");
            if (!vet.Services.Any(s => s.Id == serviceId))
                return SlotsResult.Fail($"{vet.FullName} does not give the service \"{service.Name}\".");

            var day = date.Date;
            if (day < DateTime.Today)
                return SlotsResult.Fail("The date is in the past.");

            // Opening hours of the clinic on that weekday
            var clinic = await _db.ClinicHours.FirstOrDefaultAsync(c => c.Day == day.DayOfWeek);
            if (clinic is null)
                return SlotsResult.Fail($"The clinic is closed on {day.DayOfWeek}.");

            // Working hours of the vet on that weekday
            var dayTimes = await _db.Availabilities
                .Where(a => a.VeterinarianId == veterinarianId && a.Day == day.DayOfWeek)
                .ToListAsync();
            if (dayTimes.Count == 0)
                return SlotsResult.Fail($"{vet.FullName} does not work on {day.DayOfWeek}.");

            // Active appointments of the vet on that day
            var dayEnd = day.AddDays(1);
            var busy = await _db.Appointments
                .Where(a => a.VeterinarianId == veterinarianId
                         && a.StartTime >= day && a.StartTime < dayEnd
                         && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .ToListAsync();

            var duration = TimeSpan.FromMinutes(service.DurationMinutes);
            var step = TimeSpan.FromMinutes(SlotStepMinutes);
            var clinicOpen = clinic.OpenTime.ToTimeSpan();
            var clinicClose = clinic.CloseTime.ToTimeSpan();
            var free = new List<DateTime>();

            foreach (var a in dayTimes.OrderBy(a => a.StartTime))
            {
                // Try every start time; the WHOLE service must fit before the end of the working hours
                for (var t = a.StartTime.ToTimeSpan(); t + duration <= a.EndTime.ToTimeSpan(); t += step)
                {
                    // ...and inside the clinic's opening hours
                    if (t < clinicOpen || t + duration > clinicClose)
                        continue;

                    var slotStart = day + t;
                    var slotEnd = slotStart + duration;

                    if (slotStart <= DateTime.Now)
                        continue;   // already passed

                    // Same overlap rule as CheckTimeAsync
                    bool overlaps = busy.Any(b =>
                        slotStart < b.StartTime.AddMinutes(b.DurationMinutes) && b.StartTime < slotEnd);

                    if (!overlaps)
                        free.Add(slotStart);
                }
            }

            return SlotsResult.Ok(free);
        }

        // ---------- Status changes ----------

        public Task<string?> ApproveAsync(int appointmentId)
            => ChangeStatusAsync(appointmentId, AppointmentStatus.Pending, AppointmentStatus.Approved, null);

        public Task<string?> RejectAsync(int appointmentId)
            => ChangeStatusAsync(appointmentId, AppointmentStatus.Pending, AppointmentStatus.Rejected, null);

        public Task<string?> CompleteAsync(int appointmentId, string? note)
            => ChangeStatusAsync(appointmentId, AppointmentStatus.Approved, AppointmentStatus.Completed, note);

        // One place for the rule: a status can change only from the allowed status
        private async Task<string?> ChangeStatusAsync(int appointmentId, AppointmentStatus from,
                                                      AppointmentStatus to, string? note)
        {
            var appointment = await _db.Appointments.FindAsync(appointmentId);
            if (appointment is null)
                return "Appointment not found.";

            if (appointment.Status != from)
                return $"Only a {from} appointment can become {to}. This appointment is {appointment.Status}.";

            // A future appointment cannot be completed: the examination has not happened yet
            if (to == AppointmentStatus.Completed && appointment.StartTime > DateTime.Now)
                return "An appointment can be completed only after its start time.";

            appointment.Status = to;

            if (to == AppointmentStatus.Completed)
                appointment.ExaminationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            await _db.SaveChangesAsync();
            return null;   // null = success
        }
    }
}