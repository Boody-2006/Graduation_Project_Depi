using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementations
{
    public class MriScanRepository : GenericRepository<MriScan>, IMriScanRepository
    {
        public MriScanRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public async Task<IReadOnlyList<MriScan>> GetByDoctorIdAsync(
            string doctorId,
            CancellationToken cancellationToken = default)
        {
            return await _context.MriScans
                .AsNoTracking()
                .Include(s => s.Patient)
                    .ThenInclude(p => p.User)
                .Include(s => s.Analyses)
                .Where(s => s.DoctorId == doctorId)
                .OrderByDescending(s => s.UploadedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<MriScan?> GetWithDetailsAsync(
            int scanId,
            CancellationToken cancellationToken = default)
        {
            return await _context.MriScans
                .Include(s => s.Patient)
                    .ThenInclude(p => p.User)
                .Include(s => s.Analyses)
                .FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken);
        }
    }
}
