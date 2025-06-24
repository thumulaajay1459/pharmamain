using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;
using PharmacyManagement.DTOs;
using PharmacyManagement.Models;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PharmacyManagement.Controllers
{
    [ApiController]
    [Route("api/supplier/drugs")]
    [Authorize(Roles = "Supplier")]
    public class SupplierDrugsController : ControllerBase
    {
        private readonly DataContext _context;

        public SupplierDrugsController(DataContext context)
        {
            _context = context;
        }

        // POST: api/supplier/drugs
        [HttpPost]
        public async Task<IActionResult> AddDrug([FromBody] DrugCreateDto dto)
        {
            // Get username from JWT
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("Invalid supplier.");

            // Find the supplier entity
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
            if (user == null)
                return Unauthorized("Supplier user not found.");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier profile not found.");

            // Check if drug with same name, expiry date, price, and supplier exists
            var existingDrug = await _context.Drugs.FirstOrDefaultAsync(d =>
                d.Name.ToLower() == dto.Name.ToLower() &&
                d.ExpiryDate.Date == dto.ExpiryDate.Date &&
                d.Price == dto.Price &&
                d.SupplierId == supplier.Id
            );

            if (existingDrug != null)
            {
                // Update quantity only if all match
                existingDrug.Quantity += dto.Quantity;
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    existingDrug.Id,
                    existingDrug.Name,
                    existingDrug.Quantity,
                    existingDrug.Price,
                    ExpiryDate = existingDrug.ExpiryDate.ToString("yyyy-MM-dd"),
                    SupplierName = supplier.User != null ? supplier.User.Username : "Unknown"
                });
            }

            var drug = new Drug
            {
                Name = dto.Name,
                Quantity = dto.Quantity,
                Price = dto.Price,
                Manufacturer = supplier.User != null ? supplier.User.Username : "Unknown",
                SupplierId = supplier.Id,
                ExpiryDate = dto.ExpiryDate.Date // Only store the date part
            };

            _context.Drugs.Add(drug);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                drug.Id,
                drug.Name,
                drug.Quantity,
                drug.Price,
                ExpiryDate = drug.ExpiryDate.ToString("yyyy-MM-dd"), // Return only date as string
                SupplierName = supplier.User != null ? supplier.User.Username : "Unknown"
            });
        }

        // DELETE: api/supplier/drugs/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDrug(int id)
        {
            // Get username from JWT
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("Invalid supplier.");

            // Find the supplier entity
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
            if (user == null)
                return Unauthorized("Supplier user not found.");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier profile not found.");

            // Find the drug and ensure it belongs to this supplier
            var drug = await _context.Drugs.FirstOrDefaultAsync(d => d.Id == id && d.SupplierId == supplier.Id);
            if (drug == null)
                return NotFound("Drug not found or does not belong to this supplier.");

            // Do NOT set DrugId to null in OrderDetails; preserve sold history
            // var soldOrderDetails = await _context.OrderDetails.Where(od => od.DrugId == drug.Id).ToListAsync();
            // foreach (var od in soldOrderDetails)
            // {
            //     od.DrugId = null;
            // }

            _context.Drugs.Remove(drug);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Drug deleted successfully. Sold details (if any) are retained for reporting." });
        }

        // GET: api/supplier/drugs
       
        [HttpGet]
        public async Task<IActionResult> GetDrugs()
        {
            // Get username from JWT
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("Invalid supplier.");

            // Find the supplier entity
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
            if (user == null)
                return Unauthorized("Supplier user not found.");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier profile not found.");

            // Get all drugs for this supplier
            var drugs = await _context.Drugs
                .Where(d => d.SupplierId == supplier.Id)
                .Select(d => new {
                    d.Id,
                    d.Name,
                    d.Quantity,
                    d.Price,
                    d.ExpiryDate,
                    d.Manufacturer
                })
                .ToListAsync();

            return Ok(drugs);
        }
        // GET: api/supplier/drugs/sold
        [HttpGet("sold")]
        public async Task<IActionResult> GetSoldDrugs()
        {
            // Get username from JWT
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("Invalid supplier.");

            // Find the supplier entity
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
            if (user == null)
                return Unauthorized("Supplier user not found.");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return Unauthorized("Supplier profile not found.");

            // Get all sold drugs (OrderDetails) for this supplier, even if the drug is deleted
            var sold = await _context.OrderDetails
                .Where(od => od.Manufacturer == user.Username)
                .Select(od => new {
                    Name = string.IsNullOrEmpty(od.Name) ? "[Deleted Drug]" : od.Name,
                    Manufacturer = string.IsNullOrEmpty(od.Manufacturer) ? user.Username : od.Manufacturer,
                    Price = od.Price != 0 ? od.Price : (decimal?)null,
                    Quantity = od.Quantity,
                    TotalPrice = od.TotalPrice != 0 ? od.TotalPrice : od.Price * od.Quantity,
                    ExpiryDate = od.ExpiryDate != default(DateTime) ? od.ExpiryDate : (DateTime?)null
                })
                .ToListAsync();

            return Ok(sold);
        }
    }
}
