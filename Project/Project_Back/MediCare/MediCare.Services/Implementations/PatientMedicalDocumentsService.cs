
using MediCare.Data.Data;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations
{
    public class PatientMedicalDocumentsService
        : IPatientMedicalDocumentsService
    {
        private readonly ApplicationDbContext _context;

        public PatientMedicalDocumentsService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<PatientMedicalDocumentsVM>> GetMyDocumentsAsync(
            string patientId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(patientId))
                return new List<PatientMedicalDocumentsVM>();

            var records = await _context.MedicalRecords
                .AsNoTracking()
                .AsSplitQuery()
                .Include(r => r.Appointment)
                    .ThenInclude(a => a.Doctor)
                        .ThenInclude(d => d.User)
                .Include(r => r.MedicalDocuments)
                .Include(r => r.Prescription)
                    .ThenInclude(p => p!.PrescriptionItems)
                .Where(r => r.Appointment.PatientId == patientId)
                .OrderByDescending(r => r.Appointment.AppointmentDate)
                .ToListAsync(cancellationToken);

            return records.Select(record =>
                new PatientMedicalDocumentsVM
                {
                    MedicalRecordId = record.Id,
                    AppointmentId = record.AppointmentId,
                    AppointmentDate = record.Appointment.AppointmentDate,

                    DoctorName =
                        $"{record.Appointment.Doctor.User.FirstName} " +
                        $"{record.Appointment.Doctor.User.LastName}",

                    Symptoms = record.Symptoms,
                    Diagnosis = record.Diagnosis,
                    TreatmentNotes = record.TreatmentNotes,

                    Medicines = record.Prescription?.PrescriptionItems
                        .Select(m => new PrescriptionItemViewModel
                        {
                            MedicationName = m.MedicationName,
                            Dosage = m.Dosage,
                            Frequency = m.Frequency,
                            Duration = m.Duration,
                            Instructions = m.Instructions
                        })
                        .ToList()
                        ?? new List<PrescriptionItemViewModel>(),

                    Documents = record.MedicalDocuments
                        .OrderByDescending(d => d.UploadedAt)
                        .Select(d => new MedicalDocumentViewModel
                        {
                            Id = d.Id,
                            MedicalRecordId = d.MedicalRecordId,
                            OriginalFileName = d.OriginalFileName,
                            ContentType = d.ContentType,
                            FileSize = d.FileSize,
                            UploadedAt = d.UploadedAt
                        })
                        .ToList()
                })
                .ToList();
        }
    }
}
