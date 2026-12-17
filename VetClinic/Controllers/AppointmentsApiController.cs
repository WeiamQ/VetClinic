using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // REST API for the appointments of the LOGGED-IN member.
    // Every query is filtered by the owner, so nobody can see someone else's data (IDOR).
    // Login: the website cookie ("Identity.Application") OR a Bearer token from /api/auth/login ("Identity.Bearer").
    [ApiController]
    [Route("api/appointments")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = DbSeeder.MemberRole)]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AppointmentsApiController(ApplicationDbContext db,
                                         UserManager<IdentityUser> userManager,
                                         IAppointmentService appointmentService)
        {
            _db = db;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // Only MY appointments, with the related data loaded
        private IQueryable<Appointment> MyAppointments()
        {
            var userId = CurrentUserId;
            return _db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .Where(a => a.Pet!.OwnerId == userId);
        }

        // Model -> DTO (one place, used by every action)
        private static AppointmentDto ToDto(Appointment a) => new AppointmentDto
        {
            Id = a.Id,
            StartTime = a.StartTime,
            DurationMinutes = a.DurationMinutes,
            Price = a.Price,
            Status = a.Status.ToString(),
            PetName = a.Pet!.Name,
            ServiceName = a.Service!.Name,
            VeterinarianName = a.Veterinarian!.FullName,
            ExaminationNote = a.ExaminationNote
        };

        // GET /api/appointments
        // GET /api/appointments?status=Pending&from=2026-12-01&to=2026-12-31
        [HttpGet]
        public async Task<ActionResult<List<AppointmentDto>>> GetMine(
            AppointmentStatus? status, DateTime? from, DateTime? to)
        {
            if (from is not null && to is not null && from > to)
            {
                return BadRequest("'from' must be before 'to'.");   // 400
            }

            var query = MyAppointments();

            // LINQ filters, added only when they are given
            if (status is not null)
            {
                query = query.Where(a => a.Status == status);
            }
            if (from is not null)
            {
                query = query.Where(a => a.StartTime >= from);
            }
            if (to is not null)
            {
                var end = to.Value.Date.AddDays(1);          // include the whole "to" day
                query = query.Where(a => a.StartTime < end);
            }

            var appointments = await query.OrderBy(a => a.StartTime).ToListAsync();
            return Ok(appointments.Select(ToDto).ToList());   // 200
        }

        // GET /api/appointments/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AppointmentDto>> GetById(int id)
        {
            var appointment = await MyAppointments().FirstOrDefaultAsync(a => a.Id == id);
            if (appointment is null)
            {
                return NotFound();   // 404: does not exist OR belongs to someone else
            }

            return Ok(ToDto(appointment));   // 200
        }

        // POST /api/appointments
        // Body (JSON): { "petId": 3, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-21T10:00:00" }
        [HttpPost]
        public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
        {
            // [ApiController] already returned 400 if a [Required] field is missing

            var userId = CurrentUserId;

            // 404 if the pet is not mine, or the service / vet does not exist
            if (!await _db.Pets.AnyAsync(p => p.Id == dto.PetId && p.OwnerId == userId))
            {
                return NotFound("Pet not found.");
            }
            if (!await _db.Services.AnyAsync(s => s.Id == dto.ServiceId))
            {
                return NotFound("Service not found.");
            }
            if (!await _db.Veterinarians.AnyAsync(v => v.Id == dto.VeterinarianId))
            {
                return NotFound("Veterinarian not found.");
            }

            // The SAME business rules as the website (working hours, conflicts...)
            var result = await _appointmentService.CreateAsync(
                userId,
                dto.PetId!.Value,
                dto.ServiceId!.Value,
                dto.VeterinarianId!.Value,
                dto.StartTime!.Value);

            if (!result.Success)
            {
                return BadRequest(result.Error);   // 400 with the reason
            }

            // Load it again with Pet, Service and Vet, to build the DTO
            var created = await MyAppointments().FirstAsync(a => a.Id == result.Appointment!.Id);

            // 201 Created + a "Location" header pointing to GET /api/appointments/{id}
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
        }
    }
}