using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;
using System.Linq;
namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Doctor")]
    [Route("api/[controller]")]
    [ApiController]
    public class DoctorController : ControllerBase
    {
        private readonly DataContext _context;

        public DoctorController(DataContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> GetDoctorDashboard()
        {
            var username = User.Identity?.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return Unauthorized("User not found");
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor == null) return Unauthorized("Doctor not found");

            // All drugs grouped by supplier (include supplier name)
            var drugs = await _context.Drugs.Include(d => d.Supplier).ToListAsync();
            var drugsBySupplier = drugs.GroupBy(d => d.Supplier != null && d.Supplier.User != null ? d.Supplier.User.Username : "Unknown").Select(g => new {
                Supplier = g.Key,
                Drugs = g.Select(d => new {
                    d.Id,
                    d.Name,
                    d.Quantity,
                    d.StockQuantity,
                    d.ExpiryDate,
                    d.Price,
                    SupplierName = d.Supplier != null && d.Supplier.User != null ? d.Supplier.User.Username : "Unknown"
                })
            });

            // Doctor's orders (include doctor name)
            var orders = await _context.Orders.Where(o => o.DoctorId == doctor.Id).ToListAsync();
            var orderDetails = await _context.OrderDetails.Include(od => od.Order).Include(od => od.Drug).ThenInclude(drug => drug.Supplier).Where(od => od.Order != null && od.Order.DoctorId == doctor.Id).ToListAsync();
            var ordersWithAmount = orders.Select(o => new {
                o.Id,
                o.OrderDate,
                o.Status,
                DoctorName = doctor.User != null ? doctor.User.Username : "Unknown",
                TotalAmount = orderDetails.Where(od => od.OrderId == o.Id).Sum(od => od.TotalPrice),
                Drugs = orderDetails.Where(od => od.OrderId == o.Id).Select(od => new {
                    od.DrugId,
                    DrugName = od.Drug != null ? od.Drug.Name : "Unknown",
                    od.Quantity,
                    od.TotalPrice,
                    SupplierName = od.Drug != null && od.Drug.Supplier != null && od.Drug.Supplier.User != null ? od.Drug.Supplier.User.Username : "Unknown"
                })
            });

            // Total spent per month
            var spentPerMonth = orderDetails.GroupBy(od => new { Year = od.Order?.OrderDate.Year ?? 0, Month = od.Order?.OrderDate.Month ?? 0 })
                .Select(g => new {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalSpent = g.Sum(od => od.TotalPrice)
                });

            // Doctor's requested drugs
            var requestedDrugs = await _context.MedicineRequests.Where(r => r.DoctorId == doctor.Id).ToListAsync();

            return Ok(new {
                DrugsBySupplier = drugsBySupplier,
                Orders = ordersWithAmount,
                RequestedDrugs = requestedDrugs,
                SpentPerMonth = spentPerMonth
            });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null) return NotFound();

            // Delete related medicine requests
            var requests = _context.MedicineRequests.Where(r => r.DoctorId == doctor.Id);
            _context.MedicineRequests.RemoveRange(requests);

            // Find all orders for this doctor
            var orders = _context.Orders.Where(o => o.DoctorId == doctor.Id).ToList();
            var orderIds = orders.Select(o => o.Id).ToList();

            // Delete related order details
            var orderDetails = _context.OrderDetails.Where(od => orderIds.Contains(od.OrderId));
            _context.OrderDetails.RemoveRange(orderDetails);

            // Delete related orders
            _context.Orders.RemoveRange(orders);

            // Delete the doctor
            _context.Doctors.Remove(doctor);

            // Delete the user account for this doctor
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == doctor.UserId);
            if (user != null)
            {
                _context.Users.Remove(user);
            }
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}