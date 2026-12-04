using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IMedicalDocumentService
    {
        Task<IEnumerable<MedicalDocumentViewModel>>
        GetByMedicalRecordIdAsync(int medicalRecordId);

        Task<MedicalDocumentViewModel> UploadAsync(
            int medicalRecordId,
            string originalFileName,
            string contentType,
            Stream fileStream,
            long fileSize);

        Task<(byte[] Content, string ContentType, string FileName)?>
            DownloadAsync(int documentId);
    }

}