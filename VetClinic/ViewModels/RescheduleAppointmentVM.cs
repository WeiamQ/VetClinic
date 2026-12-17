using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for changing the time of an appointment.
    // Only the new time comes from the form; pet, service and vet stay the same.
    public class RescheduleAppointmentVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please choose the new date and time.")]
        [Display(Name = "New date & time")]
        public DateTime? StartTime { get; set; }
    }
}