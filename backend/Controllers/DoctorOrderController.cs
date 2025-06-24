using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Data;
using PharmacyManagement.DTOs;
using PharmacyManagement.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace PharmacyManagementSystemNew.Controllers
{
    [ApiController]
    [Route("api/doctor/orders")]
    [Authorize(Roles = "Doctor")]
    public class DoctorOrderController : ControllerBase
    {
        private readonly DataContext _context;
        public DoctorOrderController(DataContext context)
        {
            _context = context;
        }

        // POST: api/doctor/orders
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] OrderRequest request)
        {
            if (request == null || request.Items == null || !request.Items.Any())
                return BadRequest("Order must contain at least one item.");

            // Get doctor username from JWT token
            var username = User.FindFirstValue(ClaimTypes.Name);
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.User != null && d.User.Username == username);
            if (doctor == null)
                return NotFound("Doctor not found.");

            var order = new Order
            {
                DoctorId = doctor.Id,
                OrderDate = DateTime.UtcNow,
                Status = "Pending"
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            foreach (var item in request.Items)
            {
                var drug = await _context.Drugs.FindAsync(item.DrugId);
                if (drug == null)
                    return NotFound($"Drug with ID {item.DrugId} not found.");

                // Decrement the drug quantity (use Quantity or StockQuantity as needed)
                if (drug.Quantity < item.Quantity) {
                    return BadRequest(new {
                        message = $"Insufficient quantity for drug {drug.Name}. Requested: {item.Quantity}, Available: {drug.Quantity}",
                        maxQuantity = drug.Quantity
                    });
                }
                drug.Quantity -= item.Quantity;
                // Do NOT remove the drug from the database if quantity is zero

                var orderDetail = new OrderDetails
                {
                    OrderId = order.Id,
                    DrugId = item.DrugId,
                    Quantity = item.Quantity,
                    TotalPrice = drug.Price * item.Quantity,
                    Name = drug.Name,
                    Manufacturer = drug.Manufacturer,
                    Price = drug.Price,
                    ExpiryDate = drug.ExpiryDate
                };
                _context.OrderDetails.Add(orderDetail);
            }
            await _context.SaveChangesAsync();
            return Ok(new { order.Id, Message = "Order placed successfully." });
        }

        // GET: api/doctor/orders/{doctorId}
        [HttpGet("{doctorId}")]
        public async Task<IActionResult> GetDoctorOrders(int doctorId)
        {
            var orders = await _context.Orders
                .Where(o => o.DoctorId == doctorId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return Ok(orders);
        }

        // GET: api/doctor/orders/me
        [HttpGet("me")]
        public async Task<IActionResult> GetMyOrders()
        {
            var username = User.FindFirstValue(ClaimTypes.Name);
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.User != null && d.User.Username == username);
            if (doctor == null)
                return NotFound("Doctor not found.");

            var orders = await _context.Orders
                .Where(o => o.DoctorId == doctor.Id)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new {
                    id = o.Id,
                    date = o.OrderDate,
                    status = o.Status,
                    items = _context.OrderDetails
                        .Where(od => od.OrderId == o.Id)
                        .Select(od => new {
                            name = od.Name,
                            manufacturer = od.Manufacturer,
                            price = od.Price,
                            orderQuantity = od.Quantity,
                            expiryDate = od.ExpiryDate,
                            subtotal = od.TotalPrice
                        }).ToList(),
                    total = _context.OrderDetails.Where(od => od.OrderId == o.Id).Sum(od => od.TotalPrice)
                })
                .ToListAsync();
            return Ok(orders);
        }
    }
}
