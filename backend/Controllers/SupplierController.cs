using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;

using PharmacyManagementSystem;


using PharmacyManagement.Models;

namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Doctor,Supplier")]
    [Route("api/[controller]")]
    [ApiController]
    public class SuppliersController : ControllerBase
    {
        private readonly DataContext _context;

        public SuppliersController(DataContext context)
        {
            _context = context;
        }

        // GET: api/suppliers/dashboard
        [HttpGet("dashboard")]
        [Authorize(Roles = "Supplier")]
        public async Task<ActionResult<object>> GetSupplierDashboard()
        {
            try
            {
                var username = User.Identity?.Name;
                if (string.IsNullOrEmpty(username))
                    return Unauthorized("No user context");

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user == null)
                    return Unauthorized("User not found");

                var supplier = await _context.Suppliers
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (supplier == null)
                    return NotFound("Supplier profile not found");

                // Get all drugs for this supplier
                var drugs = await _context.Drugs
                    .Where(d => d.SupplierId == supplier.Id)
                    .ToListAsync();

                return Ok(new
                {
                    supplier = new
                    {
                        id = supplier.Id,
                        email = supplier.ContactEmail,
                        username = supplier.User != null ? supplier.User.Username : null
                    },
                    drugsCount = drugs.Count,
                    totalInventoryValue = drugs.Sum(d => d.Price * d.Quantity)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // GET: api/suppliers
        [HttpGet("all")]
        public async Task<ActionResult<IEnumerable<Supplier>>> GetSuppliers()
        {
            return await _context.Suppliers.ToListAsync();
        }

        // GET: api/suppliers/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Supplier>> GetSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null)
                return NotFound();

            return supplier;
        }

        // POST: api/suppliers
        // [HttpPost]
        // public async Task<ActionResult<Supplier>> CreateSupplier(Supplier supplier)
        // {
        //     _context.Suppliers.Add(supplier);
        //     await _context.SaveChangesAsync();
        //     return CreatedAtAction(nameof(GetSupplier), new { id = supplier.Id }, supplier);
        // }

        // PUT: api/suppliers/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplier(int id, Supplier supplier)
        {
            if (id != supplier.Id)
                return BadRequest();

            _context.Entry(supplier).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/suppliers/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null)
                return NotFound();

            // Delete all drugs for this supplier
            var drugs = _context.Drugs.Where(d => d.SupplierId == supplier.Id);
            _context.Drugs.RemoveRange(drugs);

            // Optionally: Delete related orders, medicine requests, etc. if needed
            // Example:
            // var orders = _context.Orders.Where(o => o.SupplierId == supplier.Id);
            // _context.Orders.RemoveRange(orders);

            // Delete the supplier
            _context.Suppliers.Remove(supplier);

            // Delete the user account for this supplier
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == supplier.UserId);
            if (user != null)
            {
                _context.Users.Remove(user);
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/suppliers/me
        [HttpGet("me")]
        [Authorize(Roles = "Supplier")]
        public async Task<ActionResult<object>> GetCurrentSupplier()
        {
            try
            {
                var username = User.Identity?.Name;
                if (string.IsNullOrEmpty(username))
                    return Unauthorized("No user context");

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user == null)
                    return Unauthorized("User not found");

                var supplier = await _context.Suppliers
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (supplier == null)
                    return NotFound("Supplier profile not found");

                // Get all drugs for this supplier
                var drugs = await _context.Drugs
                    .Where(d => d.SupplierId == supplier.Id)
                    .ToListAsync();

                return Ok(new
                {
                    supplier = new
                    {
                        id = supplier.Id,
                        contactEmail = supplier.ContactEmail,
                        username = supplier.User != null ? supplier.User.Username : null
                    },
                    drugsCount = drugs.Count,
                    totalInventoryValue = drugs.Sum(d => d.Price * d.Quantity)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // GET: api/suppliers/sold-drugs
        [HttpGet("sold-drugs")]
        [Authorize(Roles = "Supplier")]
        public async Task<IActionResult> GetSoldDrugs()
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("No user context");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return Unauthorized("User not found");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return NotFound("Supplier profile not found");

            // Get all order details for drugs supplied by this supplier, including partial sales
            var soldDrugs = await _context.OrderDetails
                .Include(od => od.Order)
                .ThenInclude(o => o.Doctor)
                .ThenInclude(d => d.User)
                .Where(od => od.Manufacturer != null && supplier.User != null && od.Manufacturer == supplier.User.Username && od.Quantity > 0)
                .Select(od => new {
                    DrugName = string.IsNullOrEmpty(od.Name) ? "[Deleted Drug]" : od.Name,
                    Quantity = od.Quantity,
                    TotalPrice = od.TotalPrice,
                    DoctorName = od.Order != null && od.Order.Doctor != null && od.Order.Doctor.User != null ? od.Order.Doctor.User.Username : "Unknown",
                    OrderDate = od.Order != null ? od.Order.OrderDate : (DateTime?)null,
                    CostPrice = od.Price,
                    Profit = od.TotalPrice - (od.Price * od.Quantity)
                })
                .OrderByDescending(od => od.OrderDate)
                .ToListAsync();

            return Ok(soldDrugs);
        }

        // GET: api/suppliers/debug-orderdetails
        [HttpGet("debug-orderdetails")]
        [Authorize(Roles = "Supplier")]
        public async Task<IActionResult> DebugOrderDetails()
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Unauthorized("No user context");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return Unauthorized("User not found");

            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier == null)
                return NotFound("Supplier profile not found");

            var orderDetails = await _context.OrderDetails
                .Include(od => od.Drug)
                .Include(od => od.Order)
                .Where(od => od.Drug.SupplierId == supplier.Id)
                .Select(od => new {
                    od.Id,
                    DrugName = od.Drug.Name,
                    od.Quantity,
                    od.TotalPrice,
                    OrderId = od.OrderId,
                    OrderDate = od.Order.OrderDate
                })
                .ToListAsync();

            return Ok(orderDetails);
        }
    }
}