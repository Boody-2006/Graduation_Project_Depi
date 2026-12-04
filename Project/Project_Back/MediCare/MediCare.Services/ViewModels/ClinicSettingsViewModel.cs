using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    /// <summary>
    /// View model for editing global clinic settings in the Admin panel.
    /// </summary>
    public class ClinicSettingsViewModel
    {
        [Required(ErrorMessage = "Clinic name is required.")]
        [StringLength(150, ErrorMessage = "Clinic name cannot exceed 150 characters.")]
        [Display(Name = "Clinic Name")]
        public string ClinicName { get; set; } = "MediCare Clinic";

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(30, ErrorMessage = "Phone number cannot exceed 30 characters.")]
        [Display(Name = "Clinic Phone")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Clinic address is required.")]
        [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
        [Display(Name = "Clinic Address")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Default slot duration is required.")]
        [Range(10, 120, ErrorMessage = "Default slot duration must be between 10 and 120 minutes.")]
        [Display(Name = "Default Slot Minutes")]
        public int DefaultSlotMinutes { get; set; } = 30;

        [Required(ErrorMessage = "Cancellation window is required.")]
        [Range(1, 168, ErrorMessage = "Cancellation window must be between 1 and 168 hours.")]
        [Display(Name = "Cancellation Window (Hours)")]
        public int CancellationWindowHours { get; set; } = 24;
    }
}
