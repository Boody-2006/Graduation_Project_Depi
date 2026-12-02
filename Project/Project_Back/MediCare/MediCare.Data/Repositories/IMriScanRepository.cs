
using MediCare.Data.Entities;

namespace MediCare.Data.Repositories
{
    public interface IMriScanRepository : IGenericRepository<MriScan>
    {
        Task<IReadOnlyList<MriScan>> GetByDoctorIdAsync(
            string doctorId,
            CancellationToken cancellationToken = default);

        Task<MriScan?> GetWithDetailsAsync(
            int scanId,
            CancellationToken cancellationToken = default);
    }
}
