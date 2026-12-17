using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Services
{
    // One vaccination line in the schedule
    public class VaccinationItem
    {
        public string VaccineName { get; set; } = "";
        public DateTime DateGiven { get; set; }
        public DateTime? NextDoseDate { get; set; }
        public string Status { get; set; } = "";   // "upcoming", "overdue" or "no next dose"
    }

    // The vaccination schedule of ONE pet
    public class PetVaccinationSchedule
    {
        public int PetId { get; set; }
        public string PetName { get; set; } = "";
        public string Species { get; set; } = "";
        public List<VaccinationItem> Vaccinations { get; set; } = new();
    }

    public interface IVaccinationService
    {
        // The schedule of the owner's pets (or of one pet).
        // Returns null if petId is given but it is not one of the owner's pets.
        Task<List<PetVaccinationSchedule>?> GetScheduleAsync(string ownerId, int? petId);
    }

    public class VaccinationService : IVaccinationService
    {
        private readonly ApplicationDbContext _db;

        public VaccinationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<PetVaccinationSchedule>?> GetScheduleAsync(string ownerId, int? petId)
        {
            // ONLY the owner's pets (IDOR protection)
            var pets = await _db.Pets
                .Where(p => p.OwnerId == ownerId && (petId == null || p.Id == petId))
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (petId is not null && pets.Count == 0)
                return null;   // not found, or belongs to someone else

            var petIds = pets.Select(p => p.Id).ToList();
            var vaccinations = await _db.Vaccinations
                .Where(v => petIds.Contains(v.PetId))
                .ToListAsync();

            var today = DateTime.Today;

            return pets.Select(p => new PetVaccinationSchedule
            {
                PetId = p.Id,
                PetName = p.Name,
                Species = p.Species,
                Vaccinations = vaccinations
                    .Where(v => v.PetId == p.Id)
                    .OrderBy(v => v.NextDoseDate ?? DateTime.MaxValue)   // the closest next dose first
                    .Select(v => new VaccinationItem
                    {
                        VaccineName = v.VaccineName,
                        DateGiven = v.DateGiven,
                        NextDoseDate = v.NextDoseDate,
                        Status = v.NextDoseDate is null ? "no next dose"
                               : v.NextDoseDate.Value.Date < today ? "overdue"
                               : "upcoming"
                    })
                    .ToList()
            }).ToList();
        }
    }
}