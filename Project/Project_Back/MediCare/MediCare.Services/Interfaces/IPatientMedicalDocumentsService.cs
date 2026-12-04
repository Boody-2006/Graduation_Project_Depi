
using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IPatientMedicalDocumentsService
    {
        Task<List<PatientMedicalDocumentsVM>> GetMyDocumentsAsync(
            string patientId,
            CancellationToken cancellationToken = default);
    }
}
