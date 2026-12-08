
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    public class PatientProfileVM
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Gender")]
        public string? Gender { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateOnly DateOfBirth { get; set; }

        [Display(Name = "Age")]
        public int? Age
        {
            get
            {
                if (DateOfBirth == default)
                    return null;

                var today = DateOnly.FromDateTime(DateTime.Today);

                if (DateOfBirth > today)
                    return null;

                var age = today.Year - DateOfBirth.Year;

                if (DateOfBirth > today.AddYears(-age))
                    age--;

                return age;
            }
        }

        [StringLength(10)]
        [Display(Name = "Blood Type")]
        public string? BloodType { get; set; }

        [StringLength(2000)]
        [Display(Name = "Medical History")]
        public string? MedicalHistory { get; set; }

        [StringLength(2000)]
        [Display(Name = "Allergies")]
        public string? Allergies { get; set; }
    }
}
