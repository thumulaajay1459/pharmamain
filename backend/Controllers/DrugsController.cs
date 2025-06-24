using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PharmacyManagement.Data;
using PharmacyManagement.Models;

namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Supplier,Doctor")]
    [Route("api/[controller]")]
    [ApiController]
    public class DrugsController : ControllerBase
    {
        private readonly DataContext _context;
        private readonly ILogger<DrugsController> _logger;

        public DrugsController(DataContext context, ILogger<DrugsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/drugs
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<ActionResult<IEnumerable<Drug>>> GetDrugs()
        {
            var drugs = await _context.Drugs.Include(d => d.Supplier)
                .Where(d => d.Quantity > 0)
                .ToListAsync();
            return drugs;
        }

        // GET: api/drugs/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Drug>> GetDrug(int id)
        {
            var drug = await _context.Drugs.FindAsync(id);
            if (drug == null) return NotFound();
            return drug;
        }

        // POST: api/drugs
        [HttpPost]
        [Authorize(Roles = "Supplier")]
        public async Task<ActionResult<Drug>> CreateDrug([FromBody] PharmacyManagement.DTOs.DrugCreateDto dto)
        {
            try
            {
                _logger.LogInformation($"Attempting to create drug with name: {dto.Name}");
                
                var username = User.Identity?.Name;
                if (string.IsNullOrEmpty(username))
                {
                    _logger.LogWarning("No user context found");
                    return Unauthorized("No user context");
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);
                if (user == null)
                {
                    _logger.LogWarning($"User not found: {username}");
                    return Unauthorized("User not found");
                }

                var supplier = await _context.Suppliers
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (supplier == null)
                {
                    _logger.LogWarning($"Supplier not found for user: {username}");
                    return Unauthorized("Supplier not found");
                }

                var drug = new Drug
                {
                    Name = dto.Name,
                    Manufacturer = dto.Manufacturer,
                    Quantity = dto.Quantity,
                    Price = dto.Price,
                    ExpiryDate = dto.ExpiryDate,
                    SupplierId = supplier.Id,
                    Supplier = supplier
                };

                // Validate expiry date
                if (dto.ExpiryDate.Date < DateTime.UtcNow.Date)
                {
                    return BadRequest(new { message = "Expiry date cannot be before today." });
                }

                _context.Drugs.Add(drug);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Successfully created drug: {drug.Id} for supplier: {supplier.Id}");
                return CreatedAtAction(nameof(GetDrug), new { id = drug.Id }, drug);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error creating drug: {ex.Message}");
                return StatusCode(500, new { message = $"Error creating drug: {ex.Message}" });
            }
        }

        // PUT: api/drugs/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Supplier")]
        public async Task<IActionResult> UpdateDrug(int id, Drug drug)
        {
            if (id != drug.Id) return BadRequest();

            // Get current supplier from user context
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("No user context");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
            if (user == null)
                return Unauthorized("Supplier user not found");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier profile not found");

            // Ensure the drug belongs to this supplier
            var existingDrug = await _context.Drugs.FirstOrDefaultAsync(d => d.Id == id && d.SupplierId == supplier.Id);
            if (existingDrug == null)
                return Forbid();

            // Update allowed fields
            existingDrug.Name = drug.Name;
            existingDrug.Manufacturer = drug.Manufacturer;
            existingDrug.Quantity = drug.Quantity;
            existingDrug.Price = drug.Price;
            existingDrug.ExpiryDate = drug.ExpiryDate;
            existingDrug.StockQuantity = drug.StockQuantity; // Fix: update stock quantity
            // Add other fields as needed

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/drugs/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDrug(int id)
        {
            var drug = await _context.Drugs.FindAsync(id);
            if (drug == null) return NotFound();

            // Ensure the drug belongs to the authenticated supplier
            var supplierId = User.FindFirst("SupplierId")?.Value;
            if (supplierId == null || drug.SupplierId.ToString() != supplierId)
            {
                return Forbid();
            }

            _context.Drugs.Remove(drug);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/drugs/expired
        [HttpGet("expired")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<Drug>>> GetExpiredDrugs()
        {
            var today = DateTime.UtcNow;
            var expired = await _context.Drugs.Where(d => d.Quantity > 0 && d.ExpiryDate < today).ToListAsync();
            return expired;
        }

        // DELETE: api/drugs/admin/{id}
        [HttpDelete("admin/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDeleteDrug(int id)
        {
            var drug = await _context.Drugs.FindAsync(id);
            if (drug == null) return NotFound();
            _context.Drugs.Remove(drug);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/drugs/supplier
        [HttpGet("supplier")]
        [Authorize(Roles = "Supplier")]
        public async Task<ActionResult<IEnumerable<Drug>>> GetDrugsForSupplier()
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("No user context");
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return Unauthorized("User not found");
            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier not found");

            var drugs = await _context.Drugs
                .Where(d => d.Supplier != null && d.Supplier.Id == supplier.Id)
                .ToListAsync();

            return drugs;
        }

        // GET: api/drugs/sales-report
        [HttpGet("sales-report")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetSalesReport()
        {
            var sales = await _context.Set<OrderDetails>()
                .Include(od => od.Drug)
                .GroupBy(od => new { od.DrugId, od.Drug.Name })
                .Select(g => new {
                    DrugId = g.Key.DrugId,
                    DrugName = g.Key.Name,
                    TotalQuantitySold = g.Sum(x => x.Quantity),
                    TotalSales = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.TotalQuantitySold)
                .ToListAsync();
            return Ok(sales);
        }
    }
}