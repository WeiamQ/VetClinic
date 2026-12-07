using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VetClinic.Data
{
    // Our own UserManager: the same as Identity's, with ONE extra rule:
    // every new account starts with the "Member" role.
    // (Later, the admin can change an account to "Veterinarian".)
    public class AppUserManager : UserManager<IdentityUser>
    {
        // This constructor only passes everything to the original UserManager.
        // We do not change anything here.
        public AppUserManager(
            IUserStore<IdentityUser> store,
            IOptions<IdentityOptions> optionsAccessor,
            IPasswordHasher<IdentityUser> passwordHasher,
            IEnumerable<IUserValidator<IdentityUser>> userValidators,
            IEnumerable<IPasswordValidator<IdentityUser>> passwordValidators,
            ILookupNormalizer keyNormalizer,
            IdentityErrorDescriber errors,
            IServiceProvider services,
            ILogger<UserManager<IdentityUser>> logger)
            : base(store, optionsAccessor, passwordHasher, userValidators,
                   passwordValidators, keyNormalizer, errors, services, logger)
        {
        }

        // The Register page calls this method to create a new account.
        public override async Task<IdentityResult> CreateAsync(IdentityUser user, string password)
        {
            // 1) Create the account normally (the original code)
            var result = await base.CreateAsync(user, password);

            // 2) If it was created, give it the Member role
            if (result.Succeeded)
            {
                await AddToRoleAsync(user, DbSeeder.MemberRole);
            }

            return result;
        }
    }
}