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
    [Route("api/admin/suppliers")]
    [ApiController]
    public class AdminSupplierController : ControllerBase
    {
        private readonly DataContext _context;
        public AdminSupplierController(DataContext context)
        {
            _context = context;
        }

        // POST: api/admin/suppliers
        [HttpPost]
        public async Task<IActionResult> AddSupplier([FromBody] AddSupplierDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password) || string.IsNullOrWhiteSpace(dto.ContactEmail))
                return BadRequest(new { message = "Username, password, and contact email are required." });

            // Username validation: 6 chars, at least one numeric
            if (dto.Username == null || dto.Username.Length < 6 || !dto.Username.Any(char.IsDigit))
                return BadRequest(new { message = "Username must be at least 6 characters and contain at least one numeric digit." });

            // Password validation: 6 chars, at least one number, one uppercase, one special char
            if (dto.Password == null || dto.Password.Length < 6 ||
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
                Role = "Supplier",
                IsApproved = true 
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var supplier = new Supplier
            {
                ContactEmail = dto.ContactEmail,
                UserId = user.Id
            };
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Supplier created successfully.", supplierId = supplier.Id, userId = user.Id });
        }

        // GET: api/admin/suppliers
        [HttpGet]
        public async Task<IActionResult> GetAllSuppliers()
        {
            var suppliers = await _context.Suppliers
                .Include(s => s.User)
                .Select(s => new {
                    s.Id,
                    s.ContactEmail,
                    Username = s.User != null ? s.User.Username : null
                })
                .ToListAsync();
            return Ok(suppliers);
        }

        // DELETE: api/admin/suppliers/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplier(int id)
        {
            var supplier = await _context.Suppliers.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
            if (supplier == null)
                return NotFound(new { message = "Supplier not found." });

            // Remove all drugs for this supplier (if any)
            var drugs = _context.Drugs.Where(d => d.SupplierId == supplier.Id).ToList();
            foreach (var drug in drugs)
            {
                // Remove all order details for this drug
                var orderDetails = _context.OrderDetails.Where(od => od.DrugId == drug.Id);
                _context.OrderDetails.RemoveRange(orderDetails);
            }
            _context.Drugs.RemoveRange(drugs);

            // Remove the supplier
            _context.Suppliers.Remove(supplier);

            // Remove the associated user
            if (supplier.User != null)
                _context.Users.Remove(supplier.User);

            await _context.SaveChangesAsync();
            return Ok(new { message = "Supplier deleted successfully." });
        }
    }
}
