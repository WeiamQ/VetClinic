using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // REST API: the vaccination history and the next doses of MY pets.
    // It uses IVaccinationService, the SAME service as the MCP tool "asi_takvimi".
    // Login: the website cookie OR a Bearer token from /api/auth/login.
    [ApiController]
    [Route("api/vaccinations")]
    [Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = DbSeeder.MemberRole)]
    public class VaccinationsApiController : ControllerBase
    {
        private readonly IVaccinationService _vaccinationService;
        private readonly UserManager<IdentityUser> _userManager;

        public VaccinationsApiController(IVaccinationService vaccinationService,
                                         UserManager<IdentityUser> userManager)
        {
            _vaccinationService = vaccinationService;
            _userManager = userManager;
        }

        // GET /api/vaccinations           -> all my pets
        // GET /api/vaccinations?petId=3   -> one of my pets (404 if it is not mine)
        [HttpGet]
        public async Task<ActionResult<List<PetVaccinationSchedule>>> GetMine(int? petId)
        {
            var userId = _userManager.GetUserId(User)!;

            var schedule = await _vaccinationService.GetScheduleAsync(userId, petId);
            if (schedule is null)
            {
                return NotFound("Pet not found.");   // 404: does not exist OR belongs to someone else
            }

            return Ok(schedule);   // 200
        }
    }
}