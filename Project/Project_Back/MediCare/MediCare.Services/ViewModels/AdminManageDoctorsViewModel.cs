using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;

namespace MediCare.Services.ViewModels
{
    /// <summary>
    /// Represents a doctor row in the Admin Manage Doctors table.
    /// </summary>
    public class AdminDoctorListItemViewModel
    {
        public string DoctorId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public int SpecializationId { get; set; }
        public string SpecializationName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }
        public string ApprovalStatus { get; set; } = "Pending";
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// View model for the Admin Manage Doctors page with search and filter options.
    /// </summary>
    public class AdminManageDoctorsViewModel
    {
        public List<AdminDoctorListItemViewModel> Doctors { get; set; } = new();
        public List<Specialization> Specializations { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string StatusFilter { get; set; } = "all";
        public int? SpecializationId { get; set; }
    }

    /// <summary>
    /// Form view model for editing a doctor's profile and specialization from the Admin panel.
    /// </summary>
    public class AdminEditDoctorViewModel
    {
        [Required]
        public string DoctorId { get; set; } = string.Empty;

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(20)]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Please select a specialization.")]
        [Display(Name = "Specialization")]
        public int SpecializationId { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Consultation fee is required.")]
        [Range(0, 100000, ErrorMessage = "Consultation fee must be between 0 and 100,000.")]
        [Display(Name = "Consultation Fee (EGP)")]
        public decimal ConsultationFee { get; set; }

        public string ApprovalStatus { get; set; } = "Approved";
        public bool IsActive { get; set; } = true;

        public List<Specialization> Specializations { get; set; } = new();
    }
}
