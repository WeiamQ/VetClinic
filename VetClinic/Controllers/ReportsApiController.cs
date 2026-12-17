using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;

namespace VetClinic.Controllers
{
    // Reports for the clinic. ONLY the admin can see them.
    // Login: the website cookie ("Identity.Application") OR a Bearer token ("Identity.Bearer").
    [ApiController]
    [Route("api/reports")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = DbSeeder.AdminRole)]
    public class ReportsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public ReportsApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /api/reports/services
        // GET /api/reports/services?from=2026-12-01&to=2026-12-31
        // For every service: how many appointments, and the revenue (completed appointments only)
        [HttpGet("services")]
        public async Task<ActionResult<List<ServiceReportDto>>> ByService(DateTime? from, DateTime? to)
        {
            if (from is not null && to is not null && from > to)
            {
                return BadRequest("'from' must be before 'to'.");   // 400
            }

            // Rejected and cancelled appointments are not counted
            var query = _db.Appointments
                .Include(a => a.Service)
                .Where(a => a.Status != AppointmentStatus.Rejected
                         && a.Status != AppointmentStatus.Cancelled);

            if (from is not null)
            {
                query = query.Where(a => a.StartTime >= from);
            }
            if (to is not null)
            {
                var end = to.Value.Date.AddDays(1);   // include the whole "to" day
                query = query.Where(a => a.StartTime < end);
            }

            var appointments = await query.ToListAsync();   // SQL runs here

            // GroupBy + Count + Sum in memory, because SQLite cannot SUM decimal columns
            var report = appointments
                .GroupBy(a => a.Service!.Name)
                .Select(g => new ServiceReportDto
                {
                    ServiceName = g.Key,
                    AppointmentCount = g.Count(),
                    Revenue = g.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Price)
                })
                .OrderByDescending(r => r.Revenue)
                .ThenByDescending(r => r.AppointmentCount)
                .ToList();

            return Ok(report);   // 200
        }
    }
}