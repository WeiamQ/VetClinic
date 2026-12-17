using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class AppointmentService : IAppointmentService
    {
        // Free times are offered every 15 minutes 
        private const int SlotStepMinutes = 15;

        private readonly ApplicationDbContext _db;

        public AppointmentService(ApplicationDbContext db)
        {
            _db = db;
        }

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

            // Rule 3: the appointment must be in the future
            if (startTime <= DateTime.Now)
                return BookingResult.Fail("The appointment time must be in the future.");

            // The service duration is part of the calculation (assignment requirement)
            var endTime = startTime.AddMinutes(service.DurationMinutes);
            if (endTime.Date != startTime.Date)
                return BookingResult.Fail("The appointment must end on the same day.");

            // Rule 4: the whole appointment must be inside the vet's availability on that day
            var dayTimes = await _db.Availabilities
                .Where(a => a.VeterinarianId == veterinarianId && a.Day == startTime.DayOfWeek)
                .ToListAsync();

            var start = TimeOnly.FromDateTime(startTime);
            var end = TimeOnly.FromDateTime(endTime);
            bool insideWorkingHours = dayTimes.Any(a => start >= a.StartTime && end <= a.EndTime);

            if (!insideWorkingHours)
            {
                if (dayTimes.Count == 0)
                    return BookingResult.Fail($"{vet.FullName} does not work on {startTime.DayOfWeek}.");

                var hours = string.Join(", ", dayTimes
                    .OrderBy(a => a.StartTime)
                    .Select(a => $"{a.StartTime:HH\\:mm}-{a.EndTime:HH\\:mm}"));
                return BookingResult.Fail(
                    $"{vet.FullName} is not available at this time. Working hours on {startTime.DayOfWeek}: {hours}.");
            }

            // Rule 5: no conflict with other active appointments (Pending or Approved)
            var dayStart = startTime.Date;
            var dayEnd = dayStart.AddDays(1);

            var sameDay = await _db.Appointments
                .Where(a => a.StartTime >= dayStart && a.StartTime < dayEnd
                         && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                         && (a.VeterinarianId == veterinarianId || a.PetId == petId))
                .ToListAsync();

            // Two appointments overlap if: newStart < oldEnd AND oldStart < newEnd
            var conflict = sameDay.FirstOrDefault(a =>
                startTime < a.StartTime.AddMinutes(a.DurationMinutes) && a.StartTime < endTime);

            if (conflict is not null)
            {
                var from = conflict.StartTime.ToString("HH:mm");
                var to = conflict.StartTime.AddMinutes(conflict.DurationMinutes).ToString("HH:mm");

                if (conflict.VeterinarianId == veterinarianId)
                    return BookingResult.Fail($"This time conflicts with another appointment of {vet.FullName} ({from}-{to}).");

                return BookingResult.Fail($"{pet.Name} already has another appointment at this time ({from}-{to}).");
            }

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
            var free = new List<DateTime>();

            foreach (var a in dayTimes.OrderBy(a => a.StartTime))
            {
                // Try every start time; the WHOLE service must fit before the end of the working hours
                for (var t = a.StartTime.ToTimeSpan(); t + duration <= a.EndTime.ToTimeSpan(); t += step)
                {
                    var slotStart = day + t;
                    var slotEnd = slotStart + duration;

                    if (slotStart <= DateTime.Now)
                        continue;   // already passed

                    // Same overlap rule as CreateAsync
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