using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

// The home page is open to everyone (no [Authorize]),
// but it shows a different dashboard for each role.
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public HomeController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        // Public part: read from the database, so a new service or vet appears automatically
        var vm = new HomeVM
        {
            Services = await _db.Services.OrderBy(s => s.Name).ToListAsync(),
            Vets = await _db.Veterinarians
                .Include(v => v.Services)          // many-to-many through the join table
                .OrderBy(v => v.FullName)
                .ToListAsync(),
            Hours = await _db.Availabilities
                .OrderBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .ToListAsync()
        };

        // The dashboard part depends on the role
        if (User.IsInRole(DbSeeder.AdminRole))
        {
            await FillAdminAsync(vm);
        }
        else if (User.IsInRole(DbSeeder.VetRole))
        {
            await FillVetAsync(vm);
        }
        else if (User.IsInRole(DbSeeder.MemberRole))
        {
            await FillMemberAsync(vm);
        }

        return View(vm);
    }

    // Member: my pets, my next appointment, overdue vaccinations
    private async Task FillMemberAsync(HomeVM vm)
    {
        var userId = _userManager.GetUserId(User);
        var now = DateTime.Now;
        var today = DateTime.Today;

        vm.PetCount = await _db.Pets.CountAsync(p => p.OwnerId == userId);

        vm.NextAppointment = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Where(a => a.Pet!.OwnerId == userId
                     && a.StartTime > now
                     && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .OrderBy(a => a.StartTime)
            .FirstOrDefaultAsync();     // the closest one, or null

        vm.OverdueVaccinations = await _db.Vaccinations
            .Include(v => v.Pet)
            .Where(v => v.Pet!.OwnerId == userId
                     && v.NextDoseDate != null
                     && v.NextDoseDate < today)
            .OrderBy(v => v.NextDoseDate)
            .ToListAsync();
    }

    // Veterinarian: today's appointments and the ones waiting for approval
    private async Task FillVetAsync(HomeVM vm)
    {
        var userId = _userManager.GetUserId(User);
        var vet = await _db.Veterinarians.FirstOrDefaultAsync(v => v.UserId == userId);
        if (vet is null)
        {
            return;   // a vet account without a vet profile
        }

        vm.VetName = vet.FullName;

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        vm.TodayAppointments = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Where(a => a.VeterinarianId == vet.Id
                     && a.StartTime >= today && a.StartTime < tomorrow
                     && a.Status != AppointmentStatus.Rejected
                     && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        vm.PendingCount = await _db.Appointments
            .CountAsync(a => a.VeterinarianId == vet.Id && a.Status == AppointmentStatus.Pending);
    }

    // Admin: numbers for the whole clinic
    private async Task FillAdminAsync(HomeVM vm)
    {
        vm.VetCount = await _db.Veterinarians.CountAsync();
        vm.MemberCount = (await _userManager.GetUsersInRoleAsync(DbSeeder.MemberRole)).Count;
        vm.AppointmentCount = await _db.Appointments.CountAsync();
        vm.PendingCount = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);

        // SQLite cannot SUM a decimal column, so we bring the prices to memory and sum them in C#
        var prices = await _db.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed)
            .Select(a => a.Price)
            .ToListAsync();
        vm.Revenue = prices.Sum();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}