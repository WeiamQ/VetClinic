using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for adding / editing a vaccination record of a pet
    public class VaccinationFormVM : IValidatableObject
    {
        // 0 = a new vaccination, otherwise the Id of the one being edited
        public int Id { get; set; }

        // Which pet. It comes back with the form, so the controller
        // MUST check that this pet belongs to the logged-in user (IDOR).
        public int PetId { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Vaccine Name")]
        public string? VaccineName { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date Given")]
        public DateTime? DateGiven { get; set; }

        // Optional: some vaccines have no next dose
        [DataType(DataType.Date)]
        [Display(Name = "Next Dose Date")]
        public DateTime? NextDoseDate { get; set; }

        // Rules that look at dates together (Week 6, 5.3)
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DateGiven.HasValue && DateGiven.Value.Date > DateTime.Today)
            {
                yield return new ValidationResult(
                    "Date Given cannot be in the future.",
                    new[] { nameof(DateGiven) });
            }

            if (DateGiven.HasValue && NextDoseDate.HasValue && NextDoseDate.Value.Date <= DateGiven.Value.Date)
            {
                yield return new ValidationResult(
                    "Next Dose Date must be after Date Given.",
                    new[] { nameof(NextDoseDate) });
            }
        }
    }
}