using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    // The "manager" of our database.
    // IdentityDbContext already contains the user tables (AspNetUsers, AspNetRoles...).
    // We add our own tables below.
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Each DbSet = one table in the database
        public DbSet<Service> Services { get; set; }
        public DbSet<Veterinarian> Veterinarians { get; set; }
        public DbSet<Availability> Availabilities { get; set; }
        public DbSet<Pet> Pets { get; set; }
        public DbSet<Vaccination> Vaccinations { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<ClinicHour> ClinicHours { get; set; }   // opening hours of the clinic


        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Required: creates the Identity tables. Never remove this line.
            base.OnModelCreating(builder);

            // Appointments are historical and financial records.
            // Do NOT delete them automatically when a service, vet or pet is deleted.
            builder.Entity<Appointment>()
                .HasOne(a => a.Service)
                .WithMany()
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Veterinarian)
                .WithMany()
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Pet)
                .WithMany()
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Only ONE row per day for the clinic hours (e.g. one "Monday")
            builder.Entity<ClinicHour>()
                .HasIndex(c => c.Day)
                .IsUnique();
        }
    }
}