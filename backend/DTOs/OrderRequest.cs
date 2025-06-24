namespace PharmacyManagement.DTOs
{
    public class OrderRequest
    {
        public int DoctorId { get; set; }
        public List<OrderItem>? Items { get; set; }  
    }
}