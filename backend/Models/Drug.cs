using System.ComponentModel.DataAnnotations;
namespace PharmacyManagement.Models
{
public class Drug
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Manufacturer { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }

        public int SupplierId { get; set; } // Foreign key for Supplier
        public Supplier? Supplier { get; set; } // Nullable to avoid initialization issues
        public int StockQuantity { get; set; }  
        public DateTime ExpiryDate { get; set; }
       } 
}

