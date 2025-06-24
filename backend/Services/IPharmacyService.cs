namespace PharmacyManagement.Services
{
    public interface IPharmacyService
    {
        void PerformInventoryCheck();
        string GetMedicineDetails(int medicineId);
    }
}