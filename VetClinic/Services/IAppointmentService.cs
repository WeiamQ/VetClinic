using VetClinic.Models;

namespace VetClinic.Services
{
    // The result of a booking: either success (with the appointment) or an error message
    public class BookingResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
        public Appointment? Appointment { get; init; }

        public static BookingResult Fail(string error) => new() { Success = false, Error = error };
        public static BookingResult Ok(Appointment appointment) => new() { Success = true, Appointment = appointment };
    }

    // The result of "free times": either the list of free start times or an error message
    public class SlotsResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
        public List<DateTime> Slots { get; init; } = new();

        public static SlotsResult Fail(string error) => new() { Success = false, Error = error };
        public static SlotsResult Ok(List<DateTime> slots) => new() { Success = true, Slots = slots };
    }

    // The business rules of appointments, in ONE place.
    // Used by the MVC pages, the REST API and the MCP server (assignment requirement).
    public interface IAppointmentService
    {
        // Creates a new appointment in the "Pending" status, or explains why it is not possible
        Task<BookingResult> CreateAsync(string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime);

        // The owner moves a future appointment to a new time (same rules as booking).
        // The appointment becomes "Pending" again, because the vet must approve the new time.
        Task<BookingResult> RescheduleAsync(string ownerId, int appointmentId, DateTime newStartTime);

        // The free start times of a vet for a service on one day (working hours + existing appointments)
        Task<SlotsResult> GetAvailableSlotsAsync(int serviceId, int veterinarianId, DateTime date);

        // Status changes. They return null on success, or an error message.
        Task<string?> ApproveAsync(int appointmentId);                       // Pending  -> Approved
        Task<string?> RejectAsync(int appointmentId);                        // Pending  -> Rejected
        Task<string?> CompleteAsync(int appointmentId, string? note);        // Approved -> Completed (+ note)
    }
}