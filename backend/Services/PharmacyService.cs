using PharmacyManagement.Services;

namespace PharmacyManagement.Services  
{
    public class PharmacyService : IPharmacyService
    {
        public void PerformInventoryCheck()
        {
            // Implement inventory logic here
        }

        public string GetMedicineDetails(int medicineId)
        {
            return $"Medicine ID: {medicineId}, Name: Sample Medicine"; // Sample response
        }
    }
}