
namespace MediCare.Services.ViewModels
{
    /// <summary>Everything shown on the scan details page.</summary>
    public class MriScanDetailsVM
    {
        public int ScanId { get; set; }
        public int MedicalRecordId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Web path of the image, e.g. /uploads/mri/abc.png</summary>
        public string ImagePath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }

        public string PredictedClass { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public Dictionary<string, double> ClassScores { get; set; } = new();
        public string? ModelVersion { get; set; }

        /// <summary>True when the result comes from the demo mock (not a real diagnosis).</summary>
        public bool IsMock { get; set; }

        public string ReviewStatus { get; set; } = "Pending";
        public string? DoctorNotes { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}
