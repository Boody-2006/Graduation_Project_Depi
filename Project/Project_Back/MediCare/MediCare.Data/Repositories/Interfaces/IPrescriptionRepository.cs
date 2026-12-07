using MediCare.Data.Entities;

namespace MediCare.Data.Repositories.Interfaces
{
    public interface IPrescriptionRepository : IGenericRepository<Prescription>
    {
        Task<Prescription?> GetByMedicalRecordIdWithItemsAsync(int medicalRecordId);
        Task<Prescription?> GetForPrintAsync(int medicalRecordId);
    }
}