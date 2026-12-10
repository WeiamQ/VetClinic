using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for adding / editing a pet.
    // IMPORTANT: there is NO OwnerId here. The owner is always the logged-in user,
    // set by the server
    public class PetFormVM : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Name")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Species")]
        public string? Species { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Breed")]
        public string? Breed { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Birth Date")]
        public DateTime? BirthDate { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Range(0.01, 500.0, ErrorMessage = "{0} must be between {1} and {2}.")]
        [Display(Name = "Weight (kg)")]
        public decimal? Weight { get; set; }

        // A rule that needs today's date 
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BirthDate.HasValue && BirthDate.Value.Date > DateTime.Today)
            {
                yield return new ValidationResult(
                    "Birth Date cannot be in the future.",
                    new[] { nameof(BirthDate) });
            }
        }
    }
}