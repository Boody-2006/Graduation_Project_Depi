
namespace MediCare.Services.ViewModels
{
    public class PatientMedicalDocumentsVM
    {
        public int MedicalRecordId { get; set; }

        public int AppointmentId { get; set; }

        public DateTime AppointmentDate { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public List<MedicalDocumentViewModel> Documents { get; set; }
            = new();
    }
}
