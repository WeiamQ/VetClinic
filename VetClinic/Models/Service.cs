using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: a service offered by the clinic (examination, vaccination, grooming...)
    // Form rules ([Required], [Range], error messages) will go in a ViewModel (Week 6, 2.6)
    public class Service
    {
        public int Id { get; set; }

        [StringLength(100)] // also sets the column size in the database
        [Display(Name = "Service Name")]
        public string Name { get; set; } = "";

        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; }

        [Display(Name = "Price (TL)")]
        public decimal Price { get; set; }

        // ----- Relationships -----

        // The veterinarians who can give this service (many-to-many).
        [Display(Name = "Veterinarians")]
        public List<Veterinarian> Veterinarians { get; set; } = new();
    }
}