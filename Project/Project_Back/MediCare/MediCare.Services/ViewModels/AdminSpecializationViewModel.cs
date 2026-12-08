using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    /// <summary>
    /// Represents a medical specialization with its assigned doctor count.
    /// </summary>
    public class SpecializationItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public int DoctorCount { get; set; }
    }

    /// <summary>
    /// Form view model for creating or editing a medical specialization.
    /// </summary>
    public class SpecializationFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Specialization name (English) is required.")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
        [RegularExpression(
            @"^[A-Za-z][A-Za-z \-]*$",
            ErrorMessage = "Please use English letters only / يرجى استخدام الحروف الإنجليزية فقط.")]
        [Display(Name = "Name (English)")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization name (Arabic) is required.")]
        [StringLength(100, ErrorMessage = "Arabic name cannot exceed 100 characters.")]
        [RegularExpression(
            @"^[\u0621-\u064A\u0671-\u06D3][\u0621-\u064A\u0671-\u06D3\u064B-\u065F \-]*$",
            ErrorMessage = "Please use Arabic letters only / يرجى استخدام الحروف العربية فقط.")]
        [Display(Name = "Name (Arabic)")]
        public string NameAr { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
        public string Description { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Image URL cannot exceed 300 characters.")]
        [Display(Name = "Image Path / URL")]
        public string ImageUrl { get; set; } = "/img/spec-0.jpg";
    }

    /// <summary>
    /// View model for the Admin Manage Specializations page.
    /// </summary>
    public class AdminSpecializationsViewModel
    {
        public List<SpecializationItemViewModel> Specializations { get; set; } = new();
        public SpecializationFormViewModel Form { get; set; } = new();
    }
}
