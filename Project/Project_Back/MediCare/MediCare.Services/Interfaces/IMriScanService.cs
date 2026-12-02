using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>A scan image on disk, returned only to the doctor who owns the scan.</summary>
    public record MriImageFile(string PhysicalPath, string ContentType);

    public interface IMriScanService
    {
        Task<IReadOnlyList<MriScanListItemVM>> GetMyScansAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MriRecordOptionVM>> GetMyRecordOptionsAsync(CancellationToken cancellationToken = default);

        Task<MriScanDetailsVM?> GetDetailsAsync(int scanId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates (size, extension AND real file content), saves the image OUTSIDE wwwroot,
        /// runs the analysis, and returns the new scan Id.
        /// </summary>
        Task<int> UploadAsync(
            int medicalRecordId,
            Stream content,
            string originalFileName,
            long length,
            string storageRootPath,
            CancellationToken cancellationToken = default);

        /// <summary>The scan image, or null if it does not exist or belongs to another doctor.</summary>
        Task<MriImageFile?> GetImageAsync(int scanId, string storageRootPath, CancellationToken cancellationToken = default);

        Task VerifyAsync(MriVerifyVM model, CancellationToken cancellationToken = default);
    }
}