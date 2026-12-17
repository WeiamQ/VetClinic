using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for adding / editing one day of the clinic's opening hours
    public class ClinicHourFormVM : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please choose a day.")]
        public DayOfWeek? Day { get; set; }

        [Required]
        [DataType(DataType.Time)]
        [Display(Name = "Opens at")]
        public TimeOnly? OpenTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        [Display(Name = "Closes at")]
        public TimeOnly? CloseTime { get; set; }

        // Extra rule: the closing time must be after the opening time
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (OpenTime is not null && CloseTime is not null && CloseTime <= OpenTime)
            {
                yield return new ValidationResult(
                    "The closing time must be after the opening time.",
                    new[] { nameof(CloseTime) });
            }
        }
    }
}