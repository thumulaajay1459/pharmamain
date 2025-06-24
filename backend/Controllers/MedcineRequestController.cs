using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using PharmacyManagement.Models;
using PharmacyManagement.Data;
using PharmacyManagement.DTOs;


[ApiController]
[Route("api/[controller]")]
public class MedicineRequestController : ControllerBase
{
    private readonly DataContext _context;

    public MedicineRequestController(DataContext context)
    {
        _context = context;
        Console.WriteLine("[DEBUG] MedicineRequestController instantiated");
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> CreateRequest(MedicineRequestDto dto)
    {
        // Log all claims for debugging
        var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
        Console.WriteLine("[DEBUG] User Claims:");
        foreach (var claim in claims)
        {
            Console.WriteLine($"Type: {claim.Type}, Value: {claim.Value}");
        }
        var username = User.Identity?.Name;
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || user.Role.ToLower() != "doctor")
            return Unauthorized($"Not a valid doctor. User.Role={user?.Role}, Username={username}");

        var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
        if (doctor == null)
            return BadRequest("Doctor profile not found");

        // Check if drug exists in inventory
        var drug = await _context.Drugs.FirstOrDefaultAsync(d => d.Name == dto.MedicineName);
        if (drug != null && drug.StockQuantity >= dto.Quantity)
        {
            return Ok(new { message = "Drug is available in inventory." });
        }

        var request = new MedicineRequest
        {
            DoctorId = doctor.Id,
            MedicineName = dto.MedicineName,
            Quantity = dto.Quantity,
            Status = "Pending"
        };

        _context.MedicineRequests.Add(request);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Medicine request submitted successfully." });
    }

    // GET: api/medicinerequest/doctor-requests
    [HttpGet("doctor-requests")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> GetDoctorRequests()
    {
        var username = User.Identity?.Name;
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || user.Role != "Doctor")
            return Unauthorized("Not a valid doctor");

        var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
        if (doctor == null)
            return BadRequest("Doctor profile not found");

        var requests = await _context.MedicineRequests.Where(r => r.DoctorId == doctor.Id)
            .Include(r => r.Doctor)
            .ToListAsync();

        return Ok(requests);
    }

    // GET: api/medicinerequest/all-requests
    [HttpGet("all-requests")]
    [Authorize(Roles = "Admin,Supplier")]
    public async Task<IActionResult> GetAllRequestsWithDoctor()
    {
        var requests = await _context.MedicineRequests.Include(r => r.Doctor).ToListAsync();

        return Ok(requests);
    }

    // PUT: api/medicinerequest/{id}/status
    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin,Supplier")]
    public async Task<IActionResult> UpdateRequestStatus(int id, [FromBody] string status)
    {
        var request = await _context.MedicineRequests.FindAsync(id);
        if (request == null) return NotFound();
        request.Status = status;
        await _context.SaveChangesAsync();
        return Ok(new { message = $"Request status updated to {status}." });
    }

    [HttpPut("{id}/resolve")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarkAsResolved(int id)
    {
        var request = await _context.MedicineRequests.FindAsync(id);
        if (request == null)
            return NotFound("Request not found");

        request.IsResolved = true;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Request marked as resolved." });
    }

    [HttpGet("supplier")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> GetRequestsForSupplier()
    {
        var requests = await _context.MedicineRequests
            .Include(r => r.Doctor)
            .ThenInclude(d => d.User)
            .Where(r => !r.IsResolved)
            .ToListAsync();

        var result = requests.Select(r => new {
            r.Id,
            r.MedicineName,
            r.Quantity,
            r.Status,
            r.RequestedAt,
            r.IsResolved,
            r.Price,
            doctor = new {
                id = r.Doctor?.Id,
                email = r.Doctor?.Email,
                username = r.Doctor?.User?.Username
            }
        });
        return Ok(result);
    }

    [HttpPut("{id}/supply")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> MarkAsSupplied(int id, [FromBody] SupplyRequestDto dto)
    {
        var price = dto?.Price;
        var request = await _context.MedicineRequests.FindAsync(id);
        if (request == null) return NotFound();
        request.IsResolved = true;
        request.Status = "Accepted";
        if (price.HasValue)
            request.Price = price.Value;

        // Get supplier info from JWT
        var username = User.Identity?.Name;
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == "Supplier");
        if (user == null)
            return Unauthorized("Supplier user not found.");
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.UserId == user.Id);
        if (supplier == null)
            return Unauthorized("Supplier profile not found.");

        // Find or create the drug for this supplier
        var drug = await _context.Drugs.FirstOrDefaultAsync(d => d.Name == request.MedicineName && d.SupplierId == supplier.Id);
        if (drug == null)
        {
            // Add drug to supplier's inventory
            drug = new Drug
            {
                Name = request.MedicineName,
                Manufacturer = supplier.User != null ? supplier.User.Username : "Unknown",
                Quantity = request.Quantity, // Initial quantity is the request
                Price = price ?? 0,
                SupplierId = supplier.Id,
                ExpiryDate = DateTime.UtcNow.AddYears(1), // Default expiry 1 year from now
                StockQuantity = request.Quantity
            };
            _context.Drugs.Add(drug);
            await _context.SaveChangesAsync();
        }
        else
        {
            // Optionally, increase stock if you want to reflect the supply
            drug.Quantity += request.Quantity;
            drug.StockQuantity += request.Quantity;
            if (price.HasValue) drug.Price = price.Value;
            _context.Drugs.Update(drug);
            await _context.SaveChangesAsync();
        }

       

        return Ok(new { message = "Request accepted and drug added to supplier inventory." });
    }

    // GET: api/medicinerequest/status?medicineName=Paracetamol
    [HttpGet("status")]
    [Authorize]
    public async Task<IActionResult> GetStatusByMedicineName([FromQuery] string medicineName)
    {
        if (string.IsNullOrWhiteSpace(medicineName))
            return BadRequest("Medicine name is required.");

        // Optionally, filter by doctor if the user is a doctor
        var username = User.Identity?.Name;
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        IQueryable<MedicineRequest> query = _context.MedicineRequests.Where(r => r.MedicineName == medicineName);

        if (user != null && user.Role == "Doctor")
        {
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor == null)
                return BadRequest("Doctor profile not found");
            query = query.Where(r => r.DoctorId == doctor.Id);
        }

        var requests = await query.ToListAsync();
        if (!requests.Any())
            return NotFound("No medicine requests found for the given name.");

        // Return status for each matching request
        var result = requests.Select(r => new {
            r.Id,
            r.MedicineName,
            r.Status,
            r.RequestedAt,
            r.Quantity,
            r.IsResolved
        });
        return Ok(result);
    }

    // PUT: api/medicinerequest/supply?medicineName=Paracetamol
    [HttpPut("supply")]
    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> MarkAsSuppliedByName([FromQuery] string medicineName)
    {
        if (string.IsNullOrWhiteSpace(medicineName))
            return BadRequest("Medicine name is required.");

        var requests = await _context.MedicineRequests
            .Where(r => r.MedicineName == medicineName && !r.IsResolved)
            .ToListAsync();

        if (!requests.Any())
            return NotFound("No unresolved medicine requests found for the given name.");

        foreach (var request in requests)
        {
            request.IsResolved = true;
            request.Status = "Supplied";
        }
        await _context.SaveChangesAsync();

        return Ok(new { message = $"All unresolved requests for '{medicineName}' marked as supplied." });
    }
}
