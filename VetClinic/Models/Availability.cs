using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Entity: a weekly time range when a veterinarian is available
    // Example: Monday 09:00 - 17:00
    public class Availability
    {
        public int Id { get; set; }

        [Display(Name = "Day")]
        public DayOfWeek Day { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeOnly StartTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeOnly EndTime { get; set; }

        // Relationship: every availability belongs to ONE veterinarian
        [Display(Name = "Veterinarian")]
        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }
    }
}