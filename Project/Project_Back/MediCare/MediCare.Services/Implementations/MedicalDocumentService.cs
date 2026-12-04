using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace MediCare.Services.Implementations
{
    public class MedicalDocumentService : IMedicalDocumentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _environment;
        private readonly ICurrentUserService _currentUserService;
        private readonly IConfiguration _configuration;

        private const long MaxFileSize = 10 * 1024 * 1024;

        public MedicalDocumentService(
            IUnitOfWork unitOfWork,
            IWebHostEnvironment environment,
            ICurrentUserService currentUserService,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _environment = environment;
            _currentUserService = currentUserService;
            _configuration = configuration;
        }

        /// <summary>Private folder for the files. Set "Documents:StoragePath" so files survive a redeploy.</summary>
        private string GetStorageFolder()
        {
            var configured = _configuration["Documents:StoragePath"];

            return string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(_environment.ContentRootPath, "PrivateMedicalDocuments")
                : configured;
        }

        public async Task<IEnumerable<MedicalDocumentViewModel>>
            GetByMedicalRecordIdAsync(int medicalRecordId)
        {
            await GetAuthorizedAppointmentAsync(medicalRecordId);

            var documents = await _unitOfWork.MedicalDocuments
                .FindAsync(d => d.MedicalRecordId == medicalRecordId);

            return documents.Select(MapToViewModel).ToList();
        }

        public async Task<MedicalDocumentViewModel> UploadAsync(
            int medicalRecordId,
            string originalFileName,
            string contentType,
            Stream fileStream,
            long fileSize)
        {
            if (medicalRecordId <= 0)
                throw new ArgumentException("Invalid medical record ID.");

            var appointment =
                await GetAuthorizedAppointmentAsync(medicalRecordId);

            if (appointment.DoctorId != _currentUserService.UserId)
            {
                throw new UnauthorizedAccessException(
                    "Only the assigned doctor can upload medical documents.");
            }

            if (fileStream == null || !fileStream.CanRead)
                throw new ArgumentException("Invalid file stream.");

            if (fileSize <= 0 || fileSize > MaxFileSize)
                throw new ArgumentException(
                    "File size must be between 1 byte and 10 MB.");

            string extension = Path.GetExtension(originalFileName)
                .ToLowerInvariant();

            string expectedContentType = extension switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => throw new ArgumentException(
                    "Only PDF, JPG and PNG files are allowed.")
            };

            if (!string.Equals(
                contentType,
                expectedContentType,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid file content type.");
            }

            using var memoryStream = new MemoryStream();

            var buffer = new byte[81920];
            long totalBytes = 0;
            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(buffer)) > 0)
            {
                totalBytes += bytesRead;

                if (totalBytes > MaxFileSize)
                    throw new ArgumentException("File exceeds 10 MB.");

                await memoryStream.WriteAsync(
                    buffer.AsMemory(0, bytesRead));
            }

            if (totalBytes != fileSize)
                throw new ArgumentException("File size mismatch.");

            byte[] signature = memoryStream.ToArray();

            bool validSignature = extension switch
            {
                ".pdf" => signature.Length >= 5 &&
                    signature.AsSpan(0, 5).SequenceEqual(
                        new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }),

                ".jpg" or ".jpeg" => signature.Length >= 3 &&
                    signature[0] == 0xFF &&
                    signature[1] == 0xD8 &&
                    signature[2] == 0xFF,

                ".png" => signature.Length >= 8 &&
                    signature.AsSpan(0, 8).SequenceEqual(
                        new byte[]
                        {
                        0x89, 0x50, 0x4E, 0x47,
                        0x0D, 0x0A, 0x1A, 0x0A
                        }),

                _ => false
            };

            if (!validSignature)
                throw new ArgumentException("Invalid file content.");

            string folder = GetStorageFolder();

            Directory.CreateDirectory(folder);

            string storedFileName =
                $"{Guid.NewGuid():N}{extension}";

            string fullPath = Path.Combine(folder, storedFileName);

            bool fileCreated = false;

            try
            {
                await File.WriteAllBytesAsync(fullPath, signature);

                fileCreated = true;

                var document = new MedicalDocument
                {
                    OriginalFileName = Path.GetFileName(originalFileName),
                    StoredFileName = storedFileName,
                    ContentType = expectedContentType,
                    FilePath = storedFileName,
                    FileSize = totalBytes,
                    UploadedAt = DateTime.UtcNow,
                    MedicalRecordId = medicalRecordId
                };

                await _unitOfWork.MedicalDocuments.AddAsync(document);

                await _unitOfWork.SaveChangesAsync();

                return MapToViewModel(document);
            }
            catch
            {
                if (fileCreated && File.Exists(fullPath))
                    File.Delete(fullPath);

                throw;
            }
        }

        public async Task<(byte[] Content, string ContentType, string FileName)?>
            DownloadAsync(int documentId)
        {
            if (documentId <= 0)
                throw new ArgumentException("Invalid document ID.");

            var documents = await _unitOfWork.MedicalDocuments
                .FindAsync(d => d.Id == documentId);

            var document = documents.FirstOrDefault();

            if (document == null)
                return null;

            await GetAuthorizedAppointmentAsync(
                document.MedicalRecordId);

            string folder = GetStorageFolder();

            string safeFileName = Path.GetFileName(
                document.StoredFileName);

            string fullPath = Path.Combine(folder, safeFileName);

            if (!File.Exists(fullPath))
                return null;

            byte[] content = await File.ReadAllBytesAsync(fullPath);

            return (
                content,
                document.ContentType,
                document.OriginalFileName
            );
        }

        private MedicalDocumentViewModel MapToViewModel(
            MedicalDocument document)
        {
            return new MedicalDocumentViewModel
            {
                Id = document.Id,
                OriginalFileName = document.OriginalFileName,
                ContentType = document.ContentType,
                FileSize = document.FileSize,
                UploadedAt = document.UploadedAt,
                MedicalRecordId = document.MedicalRecordId
            };
        }

        private async Task<Appointment> GetAuthorizedAppointmentAsync(
            int medicalRecordId)
        {
            var records = await _unitOfWork.MedicalRecords
                .FindAsync(m => m.Id == medicalRecordId);

            var record = records.FirstOrDefault();

            if (record == null)
                throw new InvalidOperationException(
                    "Medical record not found.");

            var appointment = await _unitOfWork.Appointments
                .GetByIdAsync(record.AppointmentId);

            if (appointment == null)
                throw new InvalidOperationException(
                    "Appointment not found.");

            var userId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(userId) ||
                (appointment.DoctorId != userId &&
                 appointment.PatientId != userId))
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to access this medical record.");
            }

            return appointment;
        }
    }

}