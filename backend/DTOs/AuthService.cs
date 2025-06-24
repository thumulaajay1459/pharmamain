using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Models;
using System.Text;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using PharmacyManagement.Data; 
using BCrypt.Net;
using FluentValidation;




public class AuthService : IAuthService
{
    private readonly DataContext _context;
    private readonly IConfiguration _config;
    private readonly IValidator<RegisterDto> _registerValidator;

    public AuthService(DataContext context, IConfiguration config, IValidator<RegisterDto> registerValidator)
    {
        _context = context;
        _config = config;
        _registerValidator = registerValidator;
    }

    // Helper method to normalize role casing
    private string NormalizeRole(string role) => role.ToLower() switch
    {
        "supplier" => "Supplier",
        "doctor" => "Doctor",
        "admin" => "Admin",
        _ => role
    };

    public async Task<string> Register(RegisterDto dto)
    {
        var validationResult = await _registerValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
            throw new Exception(string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)));

        var exists = await _context.Users.AnyAsync(x => x.Username == dto.Username);
        if (exists) throw new Exception("User already exists");

        // Normalize role to proper casing
        dto.Role = dto.Role.ToLower() switch
        {
            "supplier" => "Supplier",
            "doctor" => "Doctor",
            _ => throw new Exception("Invalid role. Must be 'Supplier' or 'Doctor'")
        };

        var user = new User
        {
            Username = dto.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role,
            IsApproved = false // Require admin approval
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Create profile based on role
        if (dto.Role == "Supplier")
        {
            var supplier = new Supplier
            {
                UserId = user.Id,
                ContactEmail = dto.Email ?? string.Empty,
                User = user
            };
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
        }
        else if (dto.Role == "Doctor")
        {
            var doctor = new Doctor
            {
                UserId = user.Id,
                Email = dto.Email ?? string.Empty,
                User = user
            };
            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
        }

        return await GenerateJwtTokenAsync(user);
    }

    public async Task<string> Login(LoginDto dto)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(x => x.Username == dto.Username);

        if (user == null)
            throw new Exception("User not found");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new Exception("Invalid password");

        // Allow admin to login without approval, require approval for others
        if (user.Username.ToLower() != "admin" && !user.IsApproved)
            throw new Exception("Your registration is pending admin approval.");

        // Ensure proper role casing
        user.Role = NormalizeRole(user.Role);

        return await GenerateJwtTokenAsync(user);
    }

    private async Task<string> GenerateJwtTokenAsync(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Username", user.Username), // Add explicit Username claim
            new Claim("Role", user.Role) // Add explicit Role claim
        };

        if (user.Role == "Supplier")
        {
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (supplier != null)
            {
                claims.Add(new Claim("SupplierId", supplier.Id.ToString()));
            }
        }
        else if (user.Role == "Doctor")
        {
            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor != null)
            {
                claims.Add(new Claim("DoctorId", doctor.Id.ToString()));
            }
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured.")));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.Now.AddDays(10);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Seed admin users if not exist
    public async Task SeedAdminUserAsync()
    {
        // List of admin users to seed. Add more admins here as needed.
        var adminUsers = new List<(string Username, string Password)>
        {
            ("admin", "admin123"),
            ("superadmin", "superadmin123"),
           
            
        };

        foreach (var (username, password) in adminUsers)
        {
            var existingAdmin = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (existingAdmin == null)
            {
                var admin = new User
                {
                    Username = username,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Role = "Admin",
                    IsApproved = true // Admin user is auto-approved
                };
                _context.Users.Add(admin);
                await _context.SaveChangesAsync();
            }
            else
            {
                // Always update the admin password and role to ensure login works
                existingAdmin.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                existingAdmin.Role = "Admin";
                existingAdmin.IsApproved = true;
                _context.Users.Update(existingAdmin);
                await _context.SaveChangesAsync();
                Console.WriteLine($"Admin user '{username}' already exists. Password and role updated.");
            }
        }
    }
}

