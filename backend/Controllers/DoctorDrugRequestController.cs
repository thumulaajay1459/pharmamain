using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.DTOs;
using PharmacyManagement.Models;
using PharmacyManagement.Data;
using System.Security.Claims;

namespace PharmacyManagement.Controllers
{
    [ApiController]
    [Route("api/doctor/drug-requests")]
    [Authorize(Roles = "Doctor")]
    public class DoctorDrugRequestController : ControllerBase
    {
        private readonly DataContext _context;

        public DoctorDrugRequestController(DataContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> RequestDrug([FromBody] MedicineRequestDto requestDto)
        {
            if (requestDto == null || string.IsNullOrWhiteSpace(requestDto.MedicineName) || requestDto.Quantity < 1)
            {
                return BadRequest(new { message = "Invalid request data." });
            }

            var username = User.Identity?.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            if (user == null || !string.Equals(user.Role, "Doctor", StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new { message = "Not a valid doctor." });
            }

            // Require doctor profile to exist
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor == null)
            {
                return BadRequest(new { message = "Doctor profile not found. Please contact admin to create your profile." });
            }

            

            var medicineRequest = new MedicineRequest
            {
                DoctorId = doctor.Id,
                MedicineName = requestDto.MedicineName,
                Quantity = requestDto.Quantity,
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
                // Removed DoctorName assignment as Doctor.Name no longer exists
            };
            _context.MedicineRequests.Add(medicineRequest);
            await _context.SaveChangesAsync();

            // Fetch all requests for this doctor after the new one is added
            var allRequests = await _context.MedicineRequests
                .Where(mr => mr.DoctorId == doctor.Id)
                .OrderByDescending(mr => mr.RequestedAt)
                .Select(mr => new {
                    mr.Id,
                    mr.MedicineName,
                    mr.Status,
                    mr.Quantity,
                    mr.RequestedAt
                })
                .ToListAsync();

            // Return the created medicine request details and all requests
            return Ok(new {
                message = $"Medicine request submitted successfully for doctor: {doctor.Email} (ID: {doctor.Id})",
                medicineRequest = new {
                    medicineRequest.Id,
                    medicineRequest.DoctorId,
                    medicineRequest.MedicineName,
                    medicineRequest.Quantity,
                    medicineRequest.Status,
                    medicineRequest.RequestedAt
                },
                allRequests
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetRequestedMedicines()
        {
            var username = User.Identity?.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null || !string.Equals(user.Role, "Doctor", StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new { message = "Not a valid doctor." });
            }
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor == null)
            {
                return BadRequest(new { message = "Doctor profile not found. Please contact admin to create your profile." });
            }
            var requests = await _context.MedicineRequests
                .Where(mr => mr.DoctorId == doctor.Id)
                .OrderByDescending(mr => mr.RequestedAt)
                .Select(mr => new {
                    mr.Id,
                    mr.MedicineName,
                    mr.Status,
                    mr.Quantity,
                    mr.RequestedAt
                })
                .ToListAsync();
            return Ok(requests);
        }
    }
}
