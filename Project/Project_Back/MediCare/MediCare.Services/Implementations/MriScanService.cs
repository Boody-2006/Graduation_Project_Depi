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
            string webRootPath,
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

            // 2) The medical record must exist and belong to this doctor's appointment.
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

            // 3) Save the image with a random name (never use the user's file name on disk).
            var folder = Path.Combine(webRootPath, "uploads", "mri");
            Directory.CreateDirectory(folder);
            var storedName = $"{Guid.NewGuid():N}{extension}";
            var physicalPath = Path.Combine(folder, storedName);

            await using (var fileStream = new FileStream(physicalPath, FileMode.Create))
            {
                await content.CopyToAsync(fileStream, cancellationToken);
            }

            try
            {
                // 4) Run the analysis (mock for now) and save scan + analysis together.
                var result = await _analysisService.AnalyzeAsync(physicalPath, cancellationToken);

                var scan = new MriScan
                {
                    ImagePath = "/uploads/mri/" + storedName,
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