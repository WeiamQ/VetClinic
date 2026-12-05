using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: a veterinarian working at the clinic
    public class Veterinarian
    {
        public int Id { get; set; }

        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        // Example: "Small animals, Surgery"
        [StringLength(200)]
        [Display(Name = "Specialties")]
        public string Specialty { get; set; } = "";

        // Optional: the "?" means this field can be empty
        [StringLength(20)]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }
    }
}