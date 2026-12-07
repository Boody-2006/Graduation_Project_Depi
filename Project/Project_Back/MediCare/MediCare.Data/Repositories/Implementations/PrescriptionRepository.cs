using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementations
{
    public class PrescriptionRepository
        : GenericRepository<Prescription>, IPrescriptionRepository
    {
        public PrescriptionRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public async Task<Prescription?>
            GetByMedicalRecordIdWithItemsAsync(int medicalRecordId)
        {
            return await _dbSet
                .Include(p => p.PrescriptionItems)
                .FirstOrDefaultAsync(p => p.MedicalRecordId == medicalRecordId);
        }
        public async Task<Prescription?> GetForPrintAsync(int medicalRecordId)
        {
            return await _dbSet
                .AsNoTracking()
                .Include(p => p.PrescriptionItems)
                .Include(p => p.MedicalRecord)
                    .ThenInclude(m => m.Appointment)
                        .ThenInclude(a => a.Doctor)
                            .ThenInclude(d => d.User)
                .Include(p => p.MedicalRecord)
                    .ThenInclude(m => m.Appointment)
                        .ThenInclude(a => a.Doctor)
                            .ThenInclude(d => d.Specialization)
                .Include(p => p.MedicalRecord)
                    .ThenInclude(m => m.Appointment)
                        .ThenInclude(a => a.Patient)
                            .ThenInclude(pt => pt.User)
                .FirstOrDefaultAsync(p => p.MedicalRecordId == medicalRecordId);
        }
    }
}