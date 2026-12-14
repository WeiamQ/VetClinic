using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;

namespace VetClinic.Controllers
{
    // REST API for services. Returns JSON, not HTML.
    // Public: visitors may see the services and prices (like the home page).
    [ApiController]
    [Route("api/services")]
    public class ServicesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public ServicesApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /api/services
        // GET /api/services?search=eye&maxDuration=30&maxPrice=600
        [HttpGet]
        public async Task<ActionResult<List<ServiceDto>>> GetAll(
            string? search, int? maxDuration, decimal? maxPrice)
        {
            // 400 Bad Request: wrong filter values
            if (maxDuration is < 1)
            {
                return BadRequest("maxDuration must be at least 1.");
            }
            if (maxPrice is < 0)
            {
                return BadRequest("maxPrice cannot be negative.");
            }

            // IQueryable: the filters are added step by step and run in ONE SQL query
            var query = _db.Services
                .Include(s => s.Veterinarians)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim().ToLower();
                query = query.Where(s => s.Name.ToLower().Contains(text));   // case-insensitive
            }

            if (maxDuration is not null)
            {
                query = query.Where(s => s.DurationMinutes <= maxDuration);
            }

            var services = await query.OrderBy(s => s.Name).ToListAsync();   // SQL runs here

            // SQLite cannot compare decimal columns in SQL,
            // so the price filter runs in memory (LINQ to Objects)
            if (maxPrice is not null)
            {
                services = services.Where(s => s.Price <= maxPrice).ToList();
            }

            // Model -> DTO
            var result = services.Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                Veterinarians = s.Veterinarians.Select(v => v.FullName).OrderBy(n => n).ToList()
            }).ToList();

            return Ok(result);   // 200 OK
        }

        // GET /api/services/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ServiceDto>> GetById(int id)
        {
            var s = await _db.Services
                .Include(s => s.Veterinarians)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (s is null)
            {
                return NotFound();   // 404 Not Found
            }

            return Ok(new ServiceDto   // 200 OK
            {
                Id = s.Id,
                Name = s.Name,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                Veterinarians = s.Veterinarians.Select(v => v.FullName).OrderBy(n => n).ToList()
            });
        }
    }
}