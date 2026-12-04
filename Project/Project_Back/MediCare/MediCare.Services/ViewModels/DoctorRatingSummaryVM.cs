namespace MediCare.Services.ViewModels
{
    public class DoctorRatingSummaryVM
    {
        public string DoctorId { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
    }
}