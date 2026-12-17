using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetClinic.Areas.Identity.Pages.Account
{
    // OUR Register page. Because it is in Areas/Identity/Pages/Account/Register,
    // ASP.NET uses it INSTEAD of the hidden Register page of the Identity library.
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public RegisterModel(UserManager<IdentityUser> userManager,
                             SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // The form fields (like a ViewModel)
        [BindProperty]
        public InputModel Input { get; set; } = new();

        // Where to go after registering (e.g. back to the page that asked for login)
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(100, MinimumLength = 2)]
            [Display(Name = "Full name")]
            public string FullName { get; set; } = "";

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = "";

            // The rule of THIS page: at least 6 characters
            // (Program.cs has the general Identity password rules)
            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = "";

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The passwords do not match.")]
            public string ConfirmPassword { get; set; } = "";
        }

        // GET /Identity/Account/Register  -> show the empty form
        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        // POST /Identity/Account/Register  -> create the account
        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            returnUrl ??= Url.Content("~/");   // default: the home page

            if (!ModelState.IsValid)
            {
                return Page();   // show the form again with the errors
            }

            var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };

            // AppUserManager.CreateAsync -> also gives the "Member" role
            var result = await _userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                // e.g. "Username 'x' is already taken." or password rule errors
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return Page();
            }

            // Save the full name in the AspNetUserClaims table (no new column, no migration)
            await _userManager.AddClaimAsync(user, new Claim("FullName", Input.FullName.Trim()));

            // Log in directly after registering
            await _signInManager.SignInAsync(user, isPersistent: false);

            // A one-time flag for the home page: "Welcome" instead of "Welcome back"
            // (TempData is deleted automatically after it is read)
            TempData["NewUser"] = true;

            return LocalRedirect(returnUrl);
        }
    }
}