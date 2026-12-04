
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    public class AddDoctorReviewVM
    {
        [Required]
        public int AppointmentId { get; set; }

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Comment cannot exceed 1000 characters.")]
        public string? Comment { get; set; }
    }
}
