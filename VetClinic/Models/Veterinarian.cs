using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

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

        // ----- Relationships -----

        // The login account of this veterinarian (one-to-one).
        // Optional: the admin can add a vet first and link the account later.
        [Display(Name = "User Account")]
        public string? UserId { get; set; }
        public IdentityUser? User { get; set; }

        // The services this veterinarian can give (many-to-many).
        // EF Core creates the join table automatically.
        [Display(Name = "Services")]
        public List<Service> Services { get; set; } = new();
    }
}