using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp
{
    // The MCP tools of VetClinic. An AI assistant reads the names and descriptions
    // and decides which tool to call. The business rules come from the SAME service layer
    // as the website and the REST API.
    [McpServerToolType]
    public class VetClinicTools
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly ApplicationDbContext _db;
        private readonly IAppointmentService _appointments;
        private readonly IVaccinationService _vaccinations;
        private readonly IHttpContextAccessor _http;

        public VetClinicTools(ApplicationDbContext db,
                              IAppointmentService appointments,
                              IVaccinationService vaccinations,
                              IHttpContextAccessor http)
        {
            _db = db;
            _appointments = appointments;
            _vaccinations = vaccinations;
            _http = http;
        }

        // The user who sent the Bearer token
        private string? CurrentUserId =>
            _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        private static string ToJson(object value) => JsonSerializer.Serialize(value, JsonOptions);

        // ---------- 1) Clinic information (read-only) ----------
        [McpServerTool(Name = "klinik_bilgisi")]
        [Description("Lists the clinic's opening hours, the services (id, name, duration, price) and the " +
                     "veterinarians (id, name, specialty, services, working hours). Use the ids in the other tools.")]
        public async Task<string> KlinikBilgisi()
        {
            var clinicHours = await _db.ClinicHours.OrderBy(c => c.Day).ToListAsync();
            var services = await _db.Services.OrderBy(s => s.Name).ToListAsync();
            var vets = await _db.Veterinarians.Include(v => v.Services).OrderBy(v => v.FullName).ToListAsync();
            var hours = await _db.Availabilities.OrderBy(a => a.Day).ThenBy(a => a.StartTime).ToListAsync();

            return ToJson(new
            {
                clinicOpeningHours = clinicHours.Select(c => $"{c.Day} {c.OpenTime:HH\\:mm}-{c.CloseTime:HH\\:mm}"),
                services = services.Select(s => new { s.Id, s.Name, s.DurationMinutes, s.Price }),
                veterinarians = vets.Select(v => new
                {
                    v.Id,
                    v.FullName,
                    v.Specialty,
                    Services = v.Services.Select(s => s.Name),
                    WorkingHours = hours
                        .Where(h => h.VeterinarianId == v.Id)
                        .Select(h => $"{h.Day} {h.StartTime:HH\\:mm}-{h.EndTime:HH\\:mm}")
                })
            });
        }

        // ---------- 2) Free times (read-only) ----------
        // Like the assignment's example uygun_saatler(hizmetId, tarih):
        // without a veterinarian it lists ALL veterinarians who give the service, with their free times.
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Lists the free appointment start times for a service on one date. " +
                     "Without veterinarianId it lists every veterinarian who gives the service and their free times. " +
                     "The clinic's opening hours, the service duration and the existing appointments are taken into account.")]
        public async Task<string> UygunSaatler(
            [Description("The id of the service (see klinik_bilgisi)")] int serviceId,
            [Description("The date in the format yyyy-MM-dd, for example 2026-12-21")] string date,
            [Description("Optional: the id of one veterinarian. Leave empty for all veterinarians.")] int? veterinarianId = null)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var day))
            {
                return "Error: the date must be in the format yyyy-MM-dd.";
            }

            // ONE veterinarian (the same as before)
            if (veterinarianId is not null)
            {
                var one = await _appointments.GetAvailableSlotsAsync(serviceId, veterinarianId.Value, day);
                if (!one.Success)
                {
                    return "Error: " + one.Error;
                }

                return ToJson(new
                {
                    date = day.ToString("yyyy-MM-dd (dddd)"),
                    count = one.Slots.Count,
                    freeTimes = one.Slots.Select(s => s.ToString("HH:mm"))
                });
            }

            // ALL veterinarians who give this service
            var service = await _db.Services.FindAsync(serviceId);
            if (service is null)
            {
                return "Error: Service not found.";
            }

            var vets = await _db.Veterinarians
                .Where(v => v.Services.Any(s => s.Id == serviceId))
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var result = new List<object>();
            foreach (var vet in vets)
            {
                // The SAME service method as above, once for every veterinarian
                var slots = await _appointments.GetAvailableSlotsAsync(serviceId, vet.Id, day);
                result.Add(new
                {
                    veterinarianId = vet.Id,
                    veterinarian = vet.FullName,
                    freeTimes = slots.Success ? slots.Slots.Select(s => s.ToString("HH:mm")) : Enumerable.Empty<string>(),
                    note = slots.Success
                        ? (slots.Slots.Count == 0 ? "No free time on this day." : null)
                        : slots.Error   // e.g. "does not work on Sunday" or "The clinic is closed on ..."
                });
            }

            return ToJson(new
            {
                service = service.Name,
                durationMinutes = service.DurationMinutes,
                date = day.ToString("yyyy-MM-dd (dddd)"),
                veterinarians = result
            });
        }

        // ---------- 3) Vaccination schedule of MY pets (read-only) ----------
        // Like the assignment's example asi_takvimi(hayvanAdi): the pet can be given by NAME.
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Shows the vaccination schedule of the logged-in user's pets: past vaccines, " +
                     "next doses and whether they are upcoming or overdue. The pet can be given by name " +
                     "(e.g. \"Snow\") or by id. Leave both empty for all my pets. Also gives the pet ids.")]
        public async Task<string> AsiTakvimi(
            [Description("Optional: the name of my pet, for example Snow")] string? petName = null,
            [Description("Optional: the id of my pet")] int? petId = null)
        {
            var userId = CurrentUserId;
            if (userId is null)
            {
                return "Error: you are not logged in.";
            }

            // The SAME service as the REST API (/api/vaccinations): only the user's own pets
            var schedule = await _vaccinations.GetScheduleAsync(userId, petId);
            if (schedule is null)
            {
                return "Error: pet not found.";
            }

            if (!string.IsNullOrWhiteSpace(petName))
            {
                schedule = schedule
                    .Where(p => p.PetName.Equals(petName.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (schedule.Count == 0)
                {
                    return $"Error: you have no pet named \"{petName.Trim()}\".";
                }
            }

            return ToJson(schedule);
        }

        // ---------- 4) Create an appointment (WRITES to the database) ----------
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Books a new appointment for one of the logged-in user's pets. " +
                     "The appointment starts as Pending and must be approved by the clinic. " +
                     "If the time is not possible (clinic closed, vet not working, conflict), the reason is returned.")]
        public async Task<string> RandevuOlustur(
            [Description("The id of my pet (see asi_takvimi)")] int petId,
            [Description("The id of the service (see klinik_bilgisi)")] int serviceId,
            [Description("The id of the veterinarian (see klinik_bilgisi or uygun_saatler)")] int veterinarianId,
            [Description("Start time in the format yyyy-MM-dd HH:mm, for example 2026-12-21 11:00")] string startTime)
        {
            var userId = CurrentUserId;
            if (userId is null)
            {
                return "Error: you are not logged in.";
            }

            if (!DateTime.TryParseExact(startTime, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var start))
            {
                return "Error: the start time must be in the format yyyy-MM-dd HH:mm.";
            }

            // The SAME rules as the website and the REST API
            var result = await _appointments.CreateAsync(userId, petId, serviceId, veterinarianId, start);
            if (!result.Success)
            {
                return "Error: " + result.Error;
            }

            var a = await _db.Appointments
                .Include(x => x.Pet)
                .Include(x => x.Service)
                .Include(x => x.Veterinarian)
                .FirstAsync(x => x.Id == result.Appointment!.Id);

            return ToJson(new
            {
                message = "The appointment was created and is waiting for approval.",
                a.Id,
                StartTime = a.StartTime.ToString("yyyy-MM-dd HH:mm"),
                Pet = a.Pet!.Name,
                Service = a.Service!.Name,
                Veterinarian = a.Veterinarian!.FullName,
                a.DurationMinutes,
                a.Price,
                Status = a.Status.ToString()
            });
        }
    }
}
