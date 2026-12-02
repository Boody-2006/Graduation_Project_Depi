
namespace MediCare.Services.ViewModels
{
    /// <summary>One option in the "attach to medical record" dropdown on the upload page.</summary>
    public class MriRecordOptionVM
    {
        public int MedicalRecordId { get; set; }
        public string Label { get; set; } = string.Empty;
    }
}
