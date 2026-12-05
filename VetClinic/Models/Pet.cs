using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models
{
    // Entity: a pet registered by its owner
    public class Pet
    {
        public int Id { get; set; }

        [StringLength(50)]
        [Display(Name = "Name")]
        public string Name { get; set; } = "";

        // Example: "Cat", "Dog", "Bird"
        [StringLength(50)]
        [Display(Name = "Species")]
        public string Species { get; set; } = "";

        // Example: "Persian", "Golden Retriever"
        [StringLength(50)]
        [Display(Name = "Breed")]
        public string Breed { get; set; } = "";

        [DataType(DataType.Date)]
        [Display(Name = "Birth Date")]
        public DateTime BirthDate { get; set; }

        [Display(Name = "Weight (kg)")]
        public decimal Weight { get; set; }

        // Optional: the path of the uploaded photo, e.g. "/uploads/pets/pamuk.jpg"
        [StringLength(300)]
        [Display(Name = "Photo")]
        public string? PhotoPath { get; set; }

        // ----- Relationships -----

        // Every pet belongs to ONE owner (a user account from Identity).
        // The Id of an Identity user is a string, e.g. "f7c96d4e-a6f4-..."
        // IMPORTANT: this is set by the server from the logged-in user,
        // never from the form (Week 4: over-posting).
        public string OwnerId { get; set; } = "";
        public IdentityUser? Owner { get; set; }
    }
}