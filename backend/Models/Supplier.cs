namespace PharmacyManagement.Models
{
public class Supplier
{
    public int Id { get; set; }
    public string? ContactEmail { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }
}
}