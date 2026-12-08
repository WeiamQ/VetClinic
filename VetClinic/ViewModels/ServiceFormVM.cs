using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    // The form for adding / editing a service.
    
    public class ServiceFormVM
    {
        // 0 = a new service, otherwise the Id of the service being edited
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
        [Display(Name = "Service Name")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Range(5, 480, ErrorMessage = "{0} must be between {1} and {2}.")]
        [Display(Name = "Duration (minutes)")]
        public int? DurationMinutes { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Range(0.0, 100000.0, ErrorMessage = "{0} must be between {1} and {2}.")]
        [Display(Name = "Price (TL)")]
        public decimal? Price { get; set; }
    }
}