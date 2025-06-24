using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;


namespace PharmacyManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Doctor,Supplier")]
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly DataContext _context;

        public ReportsController(DataContext context)
        {
            _context = context;
        }

        // GET: api/reports/sales
        [HttpGet("sales")]
        public async Task<IActionResult> GetSalesReport()
        {
            var orderDetails = await _context.OrderDetails
                .Include(od => od.Drug)
                .Include(od => od.Order)
                .ThenInclude(o => o.Doctor)
                .ToListAsync();

            var sales = orderDetails.Select(od => new
            {
                OrderID = od.OrderId,
                DrugName = od.Drug.Name,
                Quantity = od.Quantity,
                UnitPrice = od.Drug.Price,
                TotalPrice = od.TotalPrice,
                OrderedBy = od.Order?.Doctor != null ? od.Order.Doctor.Email : "Unknown",
                OrderDate = od.Order?.OrderDate
            }).ToList();

            var totalRevenue = sales.Sum(s => s.TotalPrice);
            var profit = totalRevenue * 0.10m;

            return Ok(new
            {
                TotalRevenue = totalRevenue,
                Profit = profit,
                Sales = sales
            });
        }
    }
}