
namespace MediCare.Services.ViewModels
{
    public class PatientMedicalDocumentsVM
    {
        public int MedicalRecordId { get; set; }

        public int AppointmentId { get; set; }

        public DateTime AppointmentDate { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string? Symptoms { get; set; }

        public string? Diagnosis { get; set; }

        public string? TreatmentNotes { get; set; }

        public List<PrescriptionItemViewModel> Medicines { get; set; } = new();

        public List<MedicalDocumentViewModel> Documents { get; set; } = new();
    }
}
