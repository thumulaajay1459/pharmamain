using System.ComponentModel.DataAnnotations;

public class RegisterDto
{
    [Required]
    public string Username { get; set; } = string.Empty;
    
    [Required]
    public string Password { get; set; } = string.Empty;
    
    [Required]
    public string Role { get; set; } = string.Empty; // Doctor or Supplier

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
