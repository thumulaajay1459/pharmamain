using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;
using PharmacyManagement.DTOs;
using PharmacyManagement.Models;
using System.Threading.Tasks;
using BCrypt.Net;

namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/doctor-management")]
    [ApiController]
    public class DoctorManagementController : ControllerBase
    {
        private readonly DataContext _context;
        public DoctorManagementController(DataContext context)
        {
            _context = context;
        }

        // POST: api/doctor-management/add
        [HttpPost("add")]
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
                IsApproved = true // Admin-created users are auto-approved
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
    }
}
