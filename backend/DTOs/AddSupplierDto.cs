namespace PharmacyManagement.DTOs
{
    public class AddSupplierDto
    {
        public string? Username { get; set; } // Only username, no company name
        public string? Password { get; set; }
        public string? ContactEmail { get; set; }
    }
}
