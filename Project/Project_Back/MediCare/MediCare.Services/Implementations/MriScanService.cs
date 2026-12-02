using System.Text.Json;
using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;

namespace MediCare.Services.Implementations
{
    public class MriScanService : IMriScanService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };

        // MRI images are stored OUTSIDE wwwroot (so they are never public) and served by MriController.Image.
        private static readonly string StorageFolder = Path.Combine("App_Data", "mri");

        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IMriAnalysisService _analysisService;

        public MriScanService(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IMriAnalysisService analysisService)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _analysisService = analysisService;
        }

        /// <summary>The logged-in doctor's Id (throws if nobody is logged in).</summary>
        private string RequireDoctorId()
        {
            var id = _currentUser.UserId;
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException("Doctor is not authenticated.");
            }
            return id;
        }

        public async Task<IReadOnlyList<MriScanListItemVM>> GetMyScansAsync(CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();
            var scans = await _unitOfWork.MriScans.GetByDoctorIdAsync(doctorId, cancellationToken);

            return scans.Select(s =>
            {
                var latest = s.Analyses.OrderByDescending(a => a.AnalyzedAt).FirstOrDefault();
                return new MriScanListItemVM
                {
                    ScanId = s.Id,
                    MedicalRecordId = s.MedicalRecordId,
                    PatientName = s.Patient.User.FirstName + " " + s.Patient.User.LastName,
                    OriginalFileName = s.OriginalFileName,
                    UploadedAt = s.UploadedAt,
                    PredictedClass = latest?.PredictedClass,
                    Confidence = latest?.Confidence,
                    ReviewStatus = latest?.ReviewStatus
                };
            }).ToList();
        }

        public async Task<IReadOnlyList<MriRecordOptionVM>> GetMyRecordOptionsAsync(CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();
            var records = await _unitOfWork.MedicalRecords.GetByDoctorIdAsync(doctorId);

            return records.Select(m => new MriRecordOptionVM
            {
                MedicalRecordId = m.Id,
                Label = $"Record #{m.Id} - "
                        + $"{m.Appointment.Patient.User.FirstName} {m.Appointment.Patient.User.LastName}"
                        + $" - {m.CreatedAt:yyyy-MM-dd}"
            }).ToList();
        }

        public async Task<MriScanDetailsVM?> GetDetailsAsync(int scanId, CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();
            var scan = await _unitOfWork.MriScans.GetWithDetailsAsync(scanId, cancellationToken);

            // Ownership check: a doctor can only open his own scans.
            if (scan == null || scan.DoctorId != doctorId)
            {
                return null;
            }

            var latest = scan.Analyses.OrderByDescending(a => a.AnalyzedAt).FirstOrDefault();

            var vm = new MriScanDetailsVM
            {
                ScanId = scan.Id,
                MedicalRecordId = scan.MedicalRecordId,
                PatientName = scan.Patient.User.FirstName + " " + scan.Patient.User.LastName,
                OriginalFileName = scan.OriginalFileName,
                ImagePath = scan.ImagePath,
                UploadedAt = scan.UploadedAt
            };

            if (latest != null)
            {
                vm.PredictedClass = latest.PredictedClass;
                vm.Confidence = latest.Confidence;
                vm.ModelVersion = latest.ModelVersion;
                vm.IsMock = latest.ModelVersion?.StartsWith("mock", StringComparison.OrdinalIgnoreCase) == true;
                vm.ReviewStatus = latest.ReviewStatus;
                vm.DoctorNotes = latest.DoctorNotes;
                vm.ReviewedAt = latest.ReviewedAt;

                if (!string.IsNullOrWhiteSpace(latest.ClassScores))
                {
                    try
                    {
                        vm.ClassScores = JsonSerializer.Deserialize<Dictionary<string, double>>(latest.ClassScores)
                                         ?? new Dictionary<string, double>();
                    }
                    catch (JsonException)
                    {
                        // Bad JSON in the database: just show no per-class scores.
                    }
                }
            }

            return vm;
        }

        public async Task<int> UploadAsync(
            int medicalRecordId,
            Stream content,
            string originalFileName,
            long length,
            string storageRootPath,
            CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();

            // 1) Validate the file.
            if (length <= 0)
            {
                throw new InvalidOperationException("Please choose an image file.");
            }
            if (length > MaxFileSizeBytes)
            {
                throw new InvalidOperationException("The image must be 5 MB or smaller.");
            }
            var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("Only JPG, JPEG or PNG images are allowed.");
            }

            // 2) Check the REAL content, not just the name: read the first bytes (the "file signature")
            //    and make sure it is a JPG or PNG that matches the extension.
            var header = new byte[8];
            var headerLength = 0;
            while (headerLength < header.Length)
            {
                var read = await content.ReadAsync(header.AsMemory(headerLength), cancellationToken);
                if (read == 0)
                {
                    break;
                }
                headerLength += read;
            }
            var detectedExtension = DetectImageExtension(header.AsSpan(0, headerLength));
            var expectedExtension = extension == ".png" ? ".png" : ".jpg";
            if (detectedExtension == null || detectedExtension != expectedExtension)
            {
                throw new InvalidOperationException("The file is not a valid JPG or PNG image.");
            }

            // 3) The medical record must exist and belong to this doctor's appointment.
            var record = await _unitOfWork.MedicalRecords.GetByIdAsync(medicalRecordId, cancellationToken);
            if (record == null)
            {
                throw new InvalidOperationException("Medical record not found.");
            }
            var appointment = await _unitOfWork.Appointments.GetByIdAsync(record.AppointmentId, cancellationToken);
            if (appointment == null || appointment.DoctorId != doctorId)
            {
                throw new InvalidOperationException("You are not authorized to add a scan to this medical record.");
            }

            // 4) Choose a random file name with an extension taken from the real content
            //    (never from the user's file name). The folder is outside wwwroot.
            var folder = Path.Combine(storageRootPath, StorageFolder);
            Directory.CreateDirectory(folder);
            var storedName = $"{Guid.NewGuid():N}{detectedExtension}";
            var physicalPath = Path.Combine(folder, storedName);

            try
            {
                // 5) Save the image. The first bytes were already read for the check, so write them first.
                await using (var fileStream = new FileStream(physicalPath, FileMode.CreateNew))
                {
                    await fileStream.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
                    await content.CopyToAsync(fileStream, cancellationToken);
                }

                // 6) Run the analysis (mock for now) and save scan + analysis together.
                var result = await _analysisService.AnalyzeAsync(physicalPath, cancellationToken);

                var scan = new MriScan
                {
                    ImagePath = storedName, // only the file name; the folder is fixed (StorageFolder)
                    OriginalFileName = Path.GetFileName(originalFileName),
                    UploadedAt = DateTime.UtcNow,
                    MedicalRecordId = record.Id,
                    PatientId = appointment.PatientId,
                    DoctorId = doctorId
                };

                scan.Analyses.Add(new MriAnalysis
                {
                    PredictedClass = result.PredictedClass,
                    Confidence = result.Confidence,
                    ClassScores = result.ClassScoresJson,
                    ModelVersion = result.ModelVersion,
                    AnalyzedAt = DateTime.UtcNow,
                    ReviewStatus = MriReviewStatus.Pending
                });

                await _unitOfWork.MriScans.AddAsync(scan, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return scan.Id;
            }
            catch
            {
                // Do not leave an orphan image on disk if saving failed.
                if (File.Exists(physicalPath))
                {
                    File.Delete(physicalPath);
                }
                throw;
            }
        }

        public async Task<MriImageFile?> GetImageAsync(
            int scanId, string storageRootPath, CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();
            var scan = await _unitOfWork.MriScans.GetWithDetailsAsync(scanId, cancellationToken);

            // Ownership check: only the doctor who uploaded the scan gets the image.
            if (scan == null || scan.DoctorId != doctorId)
            {
                return null;
            }

            // Use only the file name, so a bad value in the database can never point outside the MRI folder.
            var fileName = Path.GetFileName(scan.ImagePath);
            var physicalPath = Path.Combine(storageRootPath, StorageFolder, fileName);
            if (!File.Exists(physicalPath))
            {
                return null;
            }

            var contentType = Path.GetExtension(fileName).Equals(".png", StringComparison.OrdinalIgnoreCase)
                ? "image/png"
                : "image/jpeg";
            return new MriImageFile(physicalPath, contentType);
        }

        /// <summary>Returns ".png" or ".jpg" from the first bytes of a file, or null if it is neither.</summary>
        private static string? DetectImageExtension(ReadOnlySpan<byte> h)
        {
            // PNG always starts with: 89 50 4E 47 0D 0A 1A 0A
            if (h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            {
                return ".png";
            }

            // JPEG always starts with: FF D8 FF
            if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
            {
                return ".jpg";
            }

            return null;
        }

        public async Task VerifyAsync(MriVerifyVM model, CancellationToken cancellationToken = default)
        {
            var doctorId = RequireDoctorId();

            if (!MriClasses.All.Contains(model.FinalClass))
            {
                throw new InvalidOperationException("Invalid class.");
            }

            var scan = await _unitOfWork.MriScans.GetWithDetailsAsync(model.ScanId, cancellationToken);
            if (scan == null || scan.DoctorId != doctorId)
            {
                throw new InvalidOperationException("Scan not found.");
            }

            var analysis = scan.Analyses.OrderByDescending(a => a.AnalyzedAt).FirstOrDefault()
                           ?? throw new InvalidOperationException("This scan has no analysis yet.");

            var sameAsAi = string.Equals(analysis.PredictedClass, model.FinalClass, StringComparison.OrdinalIgnoreCase);
            var notes = model.DoctorNotes?.Trim();

            analysis.ReviewStatus = sameAsAi ? MriReviewStatus.Verified : MriReviewStatus.Corrected;
            analysis.ReviewedAt = DateTime.UtcNow;
            analysis.ReviewedByDoctorId = doctorId;

            // The table has no "FinalClass" column, so a correction is written at the start of the notes.
            analysis.DoctorNotes = sameAsAi
                ? notes
                : $"Doctor's final class: {model.FinalClass}. {notes}".Trim();

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}