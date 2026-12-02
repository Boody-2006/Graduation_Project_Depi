using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    /// <summary>The doctor's review of the AI result (Verify or Correct).</summary>
    public class MriVerifyVM
    {
        public int ScanId { get; set; }

        [Required(ErrorMessage = "Please choose the final class.")]
        public string FinalClass { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? DoctorNotes { get; set; }
    }
}