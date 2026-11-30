using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IMriScanService
    {
        Task<IReadOnlyList<MriScanListItemVM>> GetMyScansAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MriRecordOptionVM>> GetMyRecordOptionsAsync(CancellationToken cancellationToken = default);

        Task<MriScanDetailsVM?> GetDetailsAsync(int scanId, CancellationToken cancellationToken = default);

        Task<int> UploadAsync(
            int medicalRecordId,
            Stream content,
            string originalFileName,
            long length,
            string webRootPath,
            CancellationToken cancellationToken = default);

        Task VerifyAsync(MriVerifyVM model, CancellationToken cancellationToken = default);
    }
}