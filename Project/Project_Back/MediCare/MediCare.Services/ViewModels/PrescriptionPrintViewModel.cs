namespace MediCare.Services.ViewModels
{
    /// <summary>Everything the print page and the PDF need for one prescription.</summary>
    public class PrescriptionPrintViewModel
    {
        public int PrescriptionId { get; set; }
        public int MedicalRecordId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string? DoctorSpecialization { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int PatientAge { get; set; }
        public string? Diagnosis { get; set; }
        public List<PrescriptionPrintItem> Items { get; set; } = new();
    }

    /// <summary>One medicine line in a printed prescription.</summary>
    public class PrescriptionPrintItem
    {
        public string MedicationName { get; set; } = string.Empty;
        public string Dosage { get; set; } = string.Empty;
        public string Frequency { get; set; } = string.Empty;
        public string Duration { get; set; } = string.Empty;
        public string? Instructions { get; set; }
    }
}