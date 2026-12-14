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

    // The business rules of appointments, in ONE place.
    // Used by the MVC pages, the REST API and the MCP server (assignment requirement).
    public interface IAppointmentService
    {
        // Creates a new appointment in the "Pending" status, or explains why it is not possible
        Task<BookingResult> CreateAsync(string ownerId, int petId, int serviceId, int veterinarianId, DateTime startTime);

        // Status changes. They return null on success, or an error message.
        Task<string?> ApproveAsync(int appointmentId);                       // Pending  -> Approved
        Task<string?> RejectAsync(int appointmentId);                        // Pending  -> Rejected
        Task<string?> CompleteAsync(int appointmentId, string? note);        // Approved -> Completed (+ note)
    }
}