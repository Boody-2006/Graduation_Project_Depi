
using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IPatientProfileService
    {
        Task<PatientProfileVM?> GetProfileAsync(string userId);

        Task<(bool Succeeded, string ErrorMessage)> UpdateProfileAsync(
            string userId,
            PatientProfileVM model);
    }
}
