using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorReviewService
    {
        Task<(bool Succeeded, string ErrorMessage)> AddReviewAsync(
            string patientId,
            AddDoctorReviewVM model);

        Task<List<DoctorReviewVM>> GetDoctorReviewsAsync(
            string doctorId);

        Task<DoctorRatingSummaryVM> GetDoctorRatingSummaryAsync(
            string doctorId);

        Task<bool> CanPatientReviewAsync(
            string patientId,
            int appointmentId);
    }
}