using Microsoft.EntityFrameworkCore;
using PharmacyManagement.Models;

namespace PharmacyManagement.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options) {}

        public DbSet<User> Users { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Drug> Drugs { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetails> OrderDetails { get; set; }
        public DbSet<MedicineRequest> MedicineRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure Order → Doctor (Restrict to avoid cascade path issues)
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Doctor)
                .WithMany()
                .HasForeignKey(o => o.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent cascade delete for OrderDetails → Order to avoid multiple cascade paths
            modelBuilder.Entity<OrderDetails>()
                .HasOne(od => od.Order)
                .WithMany()
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderDetails>()
                .HasOne(od => od.Drug)
                .WithMany()
                .HasForeignKey(od => od.DrugId)
                .OnDelete(DeleteBehavior.SetNull); // Changed from Restrict to SetNull

            // Set decimal precision for Drug.Price
            modelBuilder.Entity<Drug>()
                .Property(d => d.Price)
                .HasColumnType("decimal(18,2)");

            // Set decimal precision for OrderDetails.TotalPrice
            modelBuilder.Entity<OrderDetails>()
                .Property(od => od.TotalPrice)
                .HasColumnType("decimal(18,2)");

            // Set decimal precision for MedicineRequest.Price
            modelBuilder.Entity<MedicineRequest>()
                .Property(mr => mr.Price)
                .HasColumnType("decimal(18,2)");
        }
    }
}