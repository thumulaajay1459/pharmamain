namespace PharmacyManagement.Models
{
public class MedicineRequest
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; }

    public string MedicineName { get; set; }
   

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public bool IsResolved { get; set; } = false;
    public int Quantity { get; set; }
    public string Status { get; set; } = "Pending";
    public decimal? Price { get; set; } // Price set by supplier
}
}
