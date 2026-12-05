using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: an appointment of a pet with a veterinarian for a service
    public class Appointment
    {
        public int Id { get; set; }

        [Display(Name = "Date & Time")]
        public DateTime StartTime { get; set; }

        // Copied from the service when the appointment is created.
        // If the service price changes later, old appointments keep their real price.
        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; }

        [Display(Name = "Price (TL)")]
        public decimal Price { get; set; }

        // A new appointment always starts as Pending (Bekliyor)
        [Display(Name = "Status")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        // Written by the veterinarian after a completed appointment
        [StringLength(2000)]
        [Display(Name = "Examination Note")]
        public string? ExaminationNote { get; set; }

        // ----- Relationships -----

        // Which pet?
        [Display(Name = "Pet")]
        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        // Which veterinarian?
        [Display(Name = "Veterinarian")]
        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        // Which service?
        [Display(Name = "Service")]
        public int ServiceId { get; set; }
        public Service? Service { get; set; }
    }
}