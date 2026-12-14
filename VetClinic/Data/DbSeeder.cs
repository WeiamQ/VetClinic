using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    // Creates the database, the roles, the admin account and demo data when the app starts.
    // It only creates what is missing, so it is safe to run every time.
    public static class DbSeeder
    {
        // Role names are written in ONE place, so we never mistype them
        public const string AdminRole = "Admin";
        public const string VetRole = "Veterinarian";
        public const string MemberRole = "Member";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();

            // 0) Create the database and apply all migrations (like Update-Database).
            //    app.db is not in GitHub, so on a new computer the database does not exist yet.
            await db.Database.MigrateAsync();

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

            // 1) Create the three roles if they do not exist
            foreach (var role in new[] { AdminRole, VetRole, MemberRole })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2) Create the admin account if it does not exist
            //    (required by the assignment: studentnumber@sakarya.edu.tr / sau)
            const string adminEmail = "b231200577@sakarya.edu.tr";
            const string adminPassword = "sau";

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception("Admin account could not be created: " + errors);
                }
            }

            // 3) Make sure the admin has the Admin role
            if (!await userManager.IsInRoleAsync(admin, AdminRole))
            {
                await userManager.AddToRoleAsync(admin, AdminRole);
            }

            // 4) New accounts get "Member" automatically (AppUserManager),
            //    but the admin is not a pet owner, so remove it
            if (await userManager.IsInRoleAsync(admin, MemberRole))
            {
                await userManager.RemoveFromRoleAsync(admin, MemberRole);
            }

            // 5) Demo data
            await SeedDemoDataAsync(db, userManager);
        }

        // Demo data, so the project can be tried on ANY computer
        private static async Task SeedDemoDataAsync(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            // ----- Services (only the missing ones, checked by name) -----
            var services = new[]
            {
                new Service { Name = "Examination",     DurationMinutes = 30,  Price = 500 },
                new Service { Name = "Vaccination",     DurationMinutes = 15,  Price = 350 },
                new Service { Name = "Dental Cleaning", DurationMinutes = 45,  Price = 900 },
                new Service { Name = "Surgery",         DurationMinutes = 120, Price = 5000 },
                new Service { Name = "Grooming",        DurationMinutes = 60,  Price = 600 }
            };

            foreach (var service in services)
            {
                if (!await db.Services.AnyAsync(s => s.Name == service.Name))
                {
                    db.Services.Add(service);
                }
            }
            await db.SaveChangesAsync();

            // ----- Veterinarians (password: vet123) -----
            await AddVetAsync(db, userManager,
                "Memi Ahmed", "Small animals", "memi@vetclinic.com",
                new[] { "Examination", "Vaccination" },
                new[] { DayOfWeek.Monday, DayOfWeek.Wednesday }, 9, 17);

            await AddVetAsync(db, userManager,
                "Ramzi Ali", "Exotic animals, Birds", "ramzi@vetclinic.com",
                new[] { "Examination", "Vaccination", "Grooming" },
                new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }, 10, 18);

            await AddVetAsync(db, userManager,
                "Layla Mohammed", "Surgery, Dermatology", "layla@vetclinic.com",
                new[] { "Surgery", "Dental Cleaning", "Examination" },
                new[] { DayOfWeek.Monday, DayOfWeek.Friday, DayOfWeek.Saturday }, 9, 15);

            // ----- Pet owners (password: abc123), each with MORE than one pet -----
            var today = DateTime.Today;

            var mohammed = await AddOwnerAsync(userManager, "mohammed@test.com");
            var rex = await AddPetAsync(db, mohammed, "Rex", "Dog", "Golden Retriever", new DateTime(2021, 4, 10), 30m);
            var koko = await AddPetAsync(db, mohammed, "Koko", "Parrot", "African Grey", new DateTime(2019, 9, 5), 0.45m);

            var jory = await AddOwnerAsync(userManager, "jory@test.com");
            var snow = await AddPetAsync(db, jory, "Snow", "Cat", "Turkish Van", new DateTime(2022, 2, 14), 3.8m);
            var pikachu = await AddPetAsync(db, jory, "Pikachu", "Hamster", "Syrian", new DateTime(2025, 6, 1), 0.15m);

            // ----- Vaccinations (only for pets created just now) -----
            AddVaccination(db, rex, "Rabies", today.AddMonths(-6), today.AddMonths(6));
            AddVaccination(db, rex, "Parvovirus", today.AddMonths(-14), today.AddMonths(-2));
            AddVaccination(db, koko, "Polyomavirus", today.AddYears(-1), null);
            AddVaccination(db, snow, "Rabies", today.AddMonths(-11), today.AddMonths(1));
            AddVaccination(db, snow, "Mixed vaccine (FVRCP)", today.AddMonths(-13), today.AddMonths(-1));

            // ----- Past appointments (only for pets created just now) -----
            var memi = await db.Veterinarians.FirstAsync(v => v.FullName == "Memi Ahmed");
            var ramzi = await db.Veterinarians.FirstAsync(v => v.FullName == "Ramzi Ali");
            var examination = await db.Services.FirstAsync(s => s.Name == "Examination");
            var vaccination = await db.Services.FirstAsync(s => s.Name == "Vaccination");

            // Approved and in the past: the vet can "Complete" it during the demo
            AddAppointment(db, rex, memi, examination,
                LastWeekday(DayOfWeek.Monday).AddHours(10), AppointmentStatus.Approved, null);

            // Completed, with an examination note
            AddAppointment(db, koko, ramzi, vaccination,
                LastWeekday(DayOfWeek.Tuesday).AddHours(11), AppointmentStatus.Completed,
                "Healthy bird. Feathers and beak look good. Next check in 6 months.");

            await db.SaveChangesAsync();
        }

        // Adds ONE veterinarian (with a login account) if a vet with this name does not exist yet
        private static async Task AddVetAsync(ApplicationDbContext db, UserManager<IdentityUser> userManager,
            string fullName, string specialty, string email,
            string[] serviceNames, DayOfWeek[] days, int fromHour, int toHour)
        {
            if (await db.Veterinarians.AnyAsync(v => v.FullName == fullName))
            {
                return;   // already exists: do nothing
            }

            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                await userManager.CreateAsync(user, "vet123");   // AppUserManager gives it "Member"
            }

            // Member -> Veterinarian
            if (await userManager.IsInRoleAsync(user, MemberRole))
                await userManager.RemoveFromRoleAsync(user, MemberRole);
            if (!await userManager.IsInRoleAsync(user, VetRole))
                await userManager.AddToRoleAsync(user, VetRole);

            var vet = new Veterinarian
            {
                FullName = fullName,
                Specialty = specialty,
                UserId = user.Id,
                Services = await db.Services.Where(s => serviceNames.Contains(s.Name)).ToListAsync()
            };
            db.Veterinarians.Add(vet);

            foreach (var day in days)
            {
                db.Availabilities.Add(new Availability
                {
                    Veterinarian = vet,
                    Day = day,
                    StartTime = new TimeOnly(fromHour, 0),
                    EndTime = new TimeOnly(toHour, 0)
                });
            }

            await db.SaveChangesAsync();
        }

        // Adds a pet owner account (password: abc123). AppUserManager gives it the "Member" role.
        private static async Task<IdentityUser> AddOwnerAsync(UserManager<IdentityUser> userManager, string email)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                await userManager.CreateAsync(user, "abc123");
            }
            return user;
        }

        // Adds a pet if THIS owner has no pet with this name.
        // Returns the new pet, or null if it already existed (so its data is not added twice).
        private static async Task<Pet?> AddPetAsync(ApplicationDbContext db, IdentityUser owner,
            string name, string species, string breed, DateTime birthDate, decimal weight)
        {
            if (await db.Pets.AnyAsync(p => p.Name == name && p.OwnerId == owner.Id))
            {
                return null;
            }

            var pet = new Pet
            {
                Name = name,
                Species = species,
                Breed = breed,
                BirthDate = birthDate,
                Weight = weight,
                OwnerId = owner.Id
            };
            db.Pets.Add(pet);
            await db.SaveChangesAsync();
            return pet;
        }

        // Adds a vaccination only for a pet that was created just now
        private static void AddVaccination(ApplicationDbContext db, Pet? pet,
            string vaccineName, DateTime dateGiven, DateTime? nextDose)
        {
            if (pet is null) return;

            db.Vaccinations.Add(new Vaccination
            {
                PetId = pet.Id,
                VaccineName = vaccineName,
                DateGiven = dateGiven,
                NextDoseDate = nextDose
            });
        }

        // Adds an appointment only for a pet that was created just now
        private static void AddAppointment(ApplicationDbContext db, Pet? pet, Veterinarian vet, Service service,
            DateTime startTime, AppointmentStatus status, string? note)
        {
            if (pet is null) return;

            db.Appointments.Add(new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ServiceId = service.Id,
                StartTime = startTime,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Status = status,
                ExaminationNote = note
            });
        }

        // The most recent date (before today) that is the given weekday, e.g. last Monday
        private static DateTime LastWeekday(DayOfWeek day)
        {
            var date = DateTime.Today.AddDays(-1);
            while (date.DayOfWeek != day)
            {
                date = date.AddDays(-1);
            }
            return date;
        }
    }
}