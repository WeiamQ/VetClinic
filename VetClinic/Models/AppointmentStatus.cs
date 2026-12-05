using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The possible states of an appointment.
    // A new appointment always starts as Pending.
    public enum AppointmentStatus
    {
        [Display(Name = "Pending")]
        Pending = 0,     // waiting for approval (Bekliyor)

        [Display(Name = "Approved")]
        Approved = 1,    // approved by admin or veterinarian

        [Display(Name = "Rejected")]
        Rejected = 2,    // rejected by admin or veterinarian

        [Display(Name = "Completed")]
        Completed = 3,   // the examination is done; the vet can write a note

        [Display(Name = "Cancelled")]
        Cancelled = 4    // cancelled by the pet owner
    }
}