
namespace MediCare.Services.ViewModels
{
    /// <summary>One row in the doctor's MRI scans list.</summary>
    public class MriScanListItemVM
    {
        public int ScanId { get; set; }
        public int MedicalRecordId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public string? PredictedClass { get; set; }
        public double? Confidence { get; set; }
        public string? ReviewStatus { get; set; }
    }
}
