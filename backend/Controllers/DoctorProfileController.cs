using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.Models;
using PharmacyManagement.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PharmacyManagementSystemNew.Controllers
{
    [ApiController]
    [Route("api/doctor/profile")]
    [Authorize(Roles = "Doctor")]
    public class DoctorProfileController : ControllerBase
    {
        private readonly DataContext _context;
        public DoctorProfileController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult GetProfile()
        {
            var username = User.FindFirstValue(System.Security.Claims.ClaimTypes.Name);
            var doctor = _context.Doctors.FirstOrDefault(d => d.User != null && d.User.Username == username);
            if (doctor == null)
                return NotFound("Doctor not found.");
            return Ok(new { id = doctor.Id, username = doctor.User?.Username, email = doctor.Email });
        }
    }
}
