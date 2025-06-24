using Microsoft.AspNetCore.Mvc;
using PharmacyManagement.Data;
using Microsoft.EntityFrameworkCore;


[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly DataContext _context;

    public AuthController(IAuthService authService, DataContext context)
    {
        _authService = authService;
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        try
        {
            var token = await _authService.Register(dto);
            return Ok(new { token });
        }
        catch (Exception ex)
        {
            // Return error as JSON
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        try
        {
            var token = await _authService.Login(dto);
            string role;
            if (dto.Username == "admin")
            {
                role = "admin";
            }
            else
            {
                var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Username == dto.Username);
                role = user?.Role?.ToLower() ?? "unknown";
            }
            return Ok(new { token, role });
        }
        catch (Exception ex)
        {
            // Return error as JSON
            return Unauthorized(new { message = ex.Message });
        }
    }
}
