using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace PharmacyManagement.Controllers
{
    [ApiController]
    [Route("api/admin/approvals")]
    public class AdminApprovalsController : ControllerBase
    {
        private readonly DataContext _context;
        public AdminApprovalsController(DataContext context)
        {
            _context = context;
        }

        [HttpGet("pending")] 
        public async Task<IActionResult> GetPendingApprovals()
        {
            var pending = await _context.Users
                .Where(u => !u.IsApproved )
                .Select(u => new {
                    u.Id,
                    u.Username,
                    u.Role
                })
                .ToListAsync();
            return Ok(pending);
        }

       
        [HttpPost("approve/{userId}")]
        public async Task<IActionResult> ApproveUser(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();
            user.IsApproved = true;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = $"User {user.Username} approved." });
        }
    }
}
