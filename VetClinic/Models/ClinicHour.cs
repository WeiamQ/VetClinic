namespace VetClinic.Models
{
    // The opening hours of the clinic: ONE row per open day.
    // A day without a row = the clinic is closed on that day.
    public class ClinicHour
    {
        public int Id { get; set; }

        public DayOfWeek Day { get; set; }

        public TimeOnly OpenTime { get; set; }

        public TimeOnly CloseTime { get; set; }
    }
}