using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form the veterinarian fills when an appointment is completed
    public class CompleteAppointmentVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please write the examination note.")]
        [StringLength(2000, ErrorMessage = "{0} can be at most {1} characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Examination Note")]
        public string? ExaminationNote { get; set; }
    }
}