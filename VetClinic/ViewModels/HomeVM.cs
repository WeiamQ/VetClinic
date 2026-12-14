using VetClinic.Models;

namespace VetClinic.ViewModels
{
    // Everything the home page needs, for every kind of user
    public class HomeVM
    {
        // ----- Public part (visitors and everyone) -----
        public List<Service> Services { get; set; } = new();
        public List<Veterinarian> Vets { get; set; } = new();
        public List<Availability> Hours { get; set; } = new();

        // ----- Member -----
        public int PetCount { get; set; }
        public Appointment? NextAppointment { get; set; }
        public List<Vaccination> OverdueVaccinations { get; set; } = new();

        // ----- Veterinarian -----
        public string? VetName { get; set; }
        public List<Appointment> TodayAppointments { get; set; } = new();

        // ----- Veterinarian and Admin -----
        public int PendingCount { get; set; }

        // ----- Admin -----
        public int VetCount { get; set; }
        public int MemberCount { get; set; }
        public int AppointmentCount { get; set; }
        public decimal Revenue { get; set; }
    }
}