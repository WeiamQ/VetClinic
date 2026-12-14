using System.ComponentModel.DataAnnotations;

namespace VetClinic.Dtos
{
    // DTO = Data Transfer Object: ONLY the fields that the API sends or receives.
    // We never return the EF models directly (security, endless loops, clean JSON).

    // ----- Output: one service -----
    public class ServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public List<string> Veterinarians { get; set; } = new();   // only the names
    }

    // ----- Output: one appointment -----
    public class AppointmentDto
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = "";          // "Pending", "Approved"... (text, not a number)
        public string PetName { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public string VeterinarianName { get; set; } = "";
        public string? ExaminationNote { get; set; }
    }

    // ----- Input: book an appointment (POST body) -----
    public class CreateAppointmentDto
    {
        [Required]
        public int? PetId { get; set; }

        [Required]
        public int? ServiceId { get; set; }

        [Required]
        public int? VeterinarianId { get; set; }

        [Required]
        public DateTime? StartTime { get; set; }
    }

    // ----- Output: one line of the report (per service) -----
    public class ServiceReportDto
    {
        public string ServiceName { get; set; } = "";
        public int AppointmentCount { get; set; }
        public decimal Revenue { get; set; }
    }
}