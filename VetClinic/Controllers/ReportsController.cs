using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;

namespace VetClinic.Controllers
{
    // The admin's report PAGE. It has no data itself:
    // jQuery in the view reads the data from the REST API (/api/reports/services).
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class ReportsController : Controller
    {
        // GET /Reports
        public IActionResult Index()
        {
            return View();
        }
    }
}