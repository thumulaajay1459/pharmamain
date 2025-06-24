using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;
using PharmacyManagement.Models;
using PharmacyManagement.DTOs;
using System.Linq;
using System.Threading.Tasks;
using BCrypt.Net;

namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/doctors")]
    [ApiController]
    public class DoctorsAdminController : ControllerBase
    {
        private readonly DataContext _context;
        public DoctorsAdminController(DataContext context)
        {
            _context = context;
        }

        // GET: api/doctors
        [HttpGet]
        public async Task<IActionResult> GetAllDoctors()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Select(d => new {
                    d.Id,
                    d.Email,
                    Username = d.User != null ? d.User.Username : null
                })
                .ToListAsync();
            return Ok(doctors);
        }

        // GET: api/doctors/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDoctorById(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Where(d => d.Id == id)
                .Select(d => new {
                    d.Id,
                    d.Email,
                    Username = d.User != null ? d.User.Username : null
                })
                .FirstOrDefaultAsync();
            if (doctor == null)
                return NotFound();
            return Ok(doctor);
        }

        // POST: api/doctors
        [HttpPost]
        public async Task<IActionResult> AddDoctor([FromBody] AddDoctorDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password) || string.IsNullOrWhiteSpace(dto.Email))
                return BadRequest(new { message = "Username, password, and email are required." });

            // Username validation: at least 6 chars, at least one numeric
            if (dto.Username.Length < 6 || !dto.Username.Any(char.IsDigit))
                return BadRequest(new { message = "Username must be at least 6 characters and contain at least one numeric digit." });

            // Password validation: 6 chars, at least one number, one uppercase, one special char
            if (dto.Password.Length < 6 ||
                !dto.Password.Any(char.IsUpper) ||
                !dto.Password.Any(char.IsDigit) ||
                !dto.Password.Any(ch => !char.IsLetterOrDigit(ch)))
                return BadRequest(new { message = "Password must be at least 6 characters, contain one uppercase letter, one number, and one special character." });

            var exists = await _context.Users.AnyAsync(u => u.Username == dto.Username);
            if (exists)
                return BadRequest(new { message = "A user with this username already exists." });

            var user = new User
            {
                Username = dto.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = "Doctor",
                IsApproved = true // Admin-created doctors are auto-approved
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var doctor = new Doctor
            {
                Email = dto.Email ?? string.Empty,
                UserId = user.Id
            };
            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Doctor and user created successfully.", doctorId = doctor.Id, userId = user.Id });
        }

        // PUT: api/doctors/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDoctor(int id, [FromBody] AddDoctorDto dto)
        {
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
            if (doctor == null)
                return NotFound();

            doctor.Email = dto.Email;
            if (doctor.User != null)
            {
                doctor.User.Username = dto.Username;
                if (!string.IsNullOrWhiteSpace(dto.Password))
                {
                    doctor.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
                }
            }
            await _context.SaveChangesAsync();
            return Ok(new { message = "Doctor updated successfully." });
        }

        // DELETE: api/doctors/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
            if (doctor == null)
                return NotFound();

            // Find all orders for this doctor
            var orders = _context.Orders.Where(o => o.DoctorId == doctor.Id).ToList();
            var orderIds = orders.Select(o => o.Id).ToList();

            // Delete related order details
            var orderDetails = _context.OrderDetails.Where(od => orderIds.Contains(od.OrderId));
            _context.OrderDetails.RemoveRange(orderDetails);

            // Delete related orders
            _context.Orders.RemoveRange(orders);

            // Delete related medicine requests
            var requests = _context.MedicineRequests.Where(r => r.DoctorId == doctor.Id);
            _context.MedicineRequests.RemoveRange(requests);

            // Delete the doctor
            _context.Doctors.Remove(doctor);

            // Delete the user account for this doctor
            if (doctor.User != null)
                _context.Users.Remove(doctor.User);

            await _context.SaveChangesAsync();
            return Ok(new { message = "Doctor and user deleted successfully." });
        }

        // GET: api/doctors/orders-summary
        [HttpGet("orders-summary")]
        public async Task<IActionResult> GetDoctorsOrdersSummary()
        {
            var summary = await _context.OrderDetails
                .Include(od => od.Order)
                .Include(od => od.Drug)
                .Include(od => od.Order.Doctor)
                .Select(od => new {
                    DrugName = od.Name ?? (od.Drug != null ? od.Drug.Name : "[Deleted Drug]"),
                    Manufacturer = od.Manufacturer ?? (od.Drug != null ? od.Drug.Manufacturer : null),
                    Price = od.Name != null ? od.Price : (od.Drug != null ? od.Drug.Price : 0),
                    ExpiryDate = od.Name != null ? od.ExpiryDate : (od.Drug != null ? od.Drug.ExpiryDate : (DateTime?)null),
                    SupplierName = !string.IsNullOrEmpty(od.Manufacturer)
                        ? od.Manufacturer
                        : (od.Drug != null && od.Drug.Supplier != null && od.Drug.Supplier.User != null
                            ? od.Drug.Supplier.User.Username
                            : null),
                    DoctorName = od.Order.Doctor != null && od.Order.Doctor.UserId != 0 ?
                        _context.Users.Where(u => u.Id == od.Order.Doctor.UserId).Select(u => u.Username).FirstOrDefault() : null,
                    Quantity = od.Quantity,
                    Date = od.Order.OrderDate
                })
                .ToListAsync();

            return Ok(summary);
        }
    }
}
