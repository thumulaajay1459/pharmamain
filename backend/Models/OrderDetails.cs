namespace PharmacyManagement.Models
{
    public class OrderDetails
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; }

        public int? DrugId { get; set; } // Make nullable for safe delete
        public Drug? Drug { get; set; } // Nullable navigation property

        public int Quantity { get; set; }
        public decimal TotalPrice { get; set; }

        // Backup fields for order history
        public string Name { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime ExpiryDate { get; set; }
    }
}
