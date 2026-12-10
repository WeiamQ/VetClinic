using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
  
    public class VeterinarianFormVM
    {
        // 0 = a new veterinarian
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
        [Display(Name = "Full Name")]
        public string? FullName { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(200, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Specialties")]
        public string? Specialty { get; set; }

        // Optional (no [Required]), but if it is written it must be start with 05
       
        [RegularExpression(@"^05\d{9}$", ErrorMessage = "{0} must be a mobile number like 05321234567.")]
        [DataType(DataType.PhoneNumber)]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        // The Ids of the checked services (many-to-many).
        // Every checked checkbox sends one number, e.g. SelectedServiceIds=1&SelectedServiceIds=3
        [Display(Name = "Services")]
        public List<int> SelectedServiceIds { get; set; } = new();

 
        [Display(Name = "User Account")]
        public string? UserId { get; set; }
    }
}