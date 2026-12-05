using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: a service offered by the clinic (examination, vaccination, grooming...)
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
    }
}