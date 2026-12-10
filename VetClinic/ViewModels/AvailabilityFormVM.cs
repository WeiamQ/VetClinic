using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for adding an availability time to a veterinarian
    public class AvailabilityFormVM : IValidatableObject
    {
        // Which veterinarian (comes from the address: /Availabilities/Create?vetId=3)
        public int VeterinarianId { get; set; }

        
        [Required(ErrorMessage = "Please choose a day.")]
        [Display(Name = "Day")]
        public DayOfWeek? Day { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeOnly? EndTime { get; set; }

        // A rule that looks at TWO fields together 
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartTime.HasValue && EndTime.HasValue && EndTime <= StartTime)
            {
                yield return new ValidationResult(
                    "End Time must be after Start Time.",
                    new[] { nameof(EndTime) });
            }
        }
    }
}