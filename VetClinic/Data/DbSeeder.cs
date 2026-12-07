using Microsoft.AspNetCore.Identity;

namespace VetClinic.Data
{
    // Creates the roles and the admin account when the app starts.
    // It only creates what is missing, so it is safe to run every time.
    public static class DbSeeder
    {
        // Role names are written in ONE place, so we never mistype them
        public const string AdminRole = "Admin";
        public const string VetRole = "Veterinarian";
        public const string MemberRole = "Member";

        public static async Task SeedAsync(IServiceProvider services)
        {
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
        }
    }
}