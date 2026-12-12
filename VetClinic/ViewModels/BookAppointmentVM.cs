using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The booking form: the member chooses a pet, a service, a veterinarian and a time.
    // All the business rules are checked later by AppointmentService.
    public class BookAppointmentVM
    {
        // Value types are nullable so that [Required] can work 
        [Required(ErrorMessage = "Please choose a pet.")]
        [Display(Name = "Pet")]
        public int? PetId { get; set; }

        [Required(ErrorMessage = "Please choose a service.")]
        [Display(Name = "Service")]
        public int? ServiceId { get; set; }

        [Required(ErrorMessage = "Please choose a veterinarian.")]
        [Display(Name = "Veterinarian")]
        public int? VeterinarianId { get; set; }

        [Required(ErrorMessage = "Please choose a date and time.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Date & Time")]
        public DateTime? StartTime { get; set; }
    }
}