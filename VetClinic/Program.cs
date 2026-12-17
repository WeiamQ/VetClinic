using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using VetClinic.Services;
using VetClinic.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    // This project has no real e-mail sender, so no e-mail confirmation
    options.SignIn.RequireConfirmedAccount = false;

    // The assignment requires the admin password "sau" (3 lowercase letters),
    // so the default password rules are relaxed.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()   // enables roles: Admin, Veterinarian, Member
    .AddUserManager<AppUserManager>()   // our UserManager: new accounts get the Member role
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddApiEndpoints();   // /api/auth/login gives a Bearer token (used by MCP clients)

// A second way to log in: Bearer token (for MCP clients that cannot use the browser cookie)
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// The MCP endpoint accepts ONLY logged-in users with a Bearer token
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.BearerScheme);
        policy.RequireAuthenticatedUser();
    });
});

// The login cookie: web pages are redirected to the Login page,
// but the REST API (/api/...) must answer with a status code instead of an HTML page.
builder.Services.ConfigureApplicationCookie(options =>
{
    // Not logged in
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;   // 401
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);   // normal pages: go to Login
        }
        return Task.CompletedTask;
    };

    // Logged in, but the role is not allowed
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;   // 403
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);   // normal pages: "Access denied"
        }
        return Task.CompletedTask;
    };
});

// Business rules, shared by MVC, API and MCP
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();

// MCP server: the tools need to know WHO is calling (the user of the Bearer token)
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)   // every request stands alone
    .WithTools<VetClinicTools>();

builder.Services.AddControllersWithViews();

var app = builder.Build();


// Create the roles and the admin account (only if they are missing)
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

//  use ONE fixed culture on every computer,

var culture = new CultureInfo("en-US");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture }
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // Who are you? (reads the login cookie or the Bearer token)
app.UseAuthorization();    // What are you allowed to do? (checks roles)

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// POST /api/auth/login  { "email": "...", "password": "..." }  ->  { "accessToken": "..." }
app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>();

// The MCP endpoint, protected: without a valid Bearer token -> 401
app.MapMcp("/mcp").RequireAuthorization("McpPolicy");

app.Run();