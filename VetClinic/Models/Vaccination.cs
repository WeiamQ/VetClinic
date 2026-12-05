using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: one vaccination record of a pet
    public class Vaccination
    {
        public int Id { get; set; }

        // Example: "Rabies", "Mixed vaccine"
        [StringLength(100)]
        [Display(Name = "Vaccine Name")]
        public string VaccineName { get; set; } = "";

        [DataType(DataType.Date)]
        [Display(Name = "Date Given")]
        public DateTime DateGiven { get; set; }

        // Optional: some vaccines have no next dose
        [DataType(DataType.Date)]
        [Display(Name = "Next Dose Date")]
        public DateTime? NextDoseDate { get; set; }

        // Relationship: every vaccination belongs to ONE pet
        [Display(Name = "Pet")]
        public int PetId { get; set; }   // foreign key: the Id of the pet

        public Pet? Pet { get; set; }    // navigation property: the pet object itself
    }
}