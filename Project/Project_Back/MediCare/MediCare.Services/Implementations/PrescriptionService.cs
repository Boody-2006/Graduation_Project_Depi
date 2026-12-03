using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;

namespace MediCare.Services.Implementations
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;

        public PrescriptionService(IUnitOfWork unitOfWork, ICurrentUserService currentUserService)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
        }

        public async Task<Prescription?> GetByMedicalRecordIdAsync(int medicalRecordId)
        {
            return await _unitOfWork.Prescriptions
                .GetByMedicalRecordIdWithItemsAsync(medicalRecordId);
        }

        public async Task<Prescription> CreateAsync(Prescription prescription)
        {
            await _unitOfWork.Prescriptions.AddAsync(prescription);
            await _unitOfWork.SaveChangesAsync();
            return prescription;
        }

        /// <inheritdoc />
        public async Task<PrescriptionPrintViewModel?> GetPrintModelAsync(int medicalRecordId)
        {
            var userId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(userId))
                throw new UnauthorizedAccessException("You must be logged in.");

            var prescription = await _unitOfWork.Prescriptions.GetForPrintAsync(medicalRecordId);

            if (prescription == null)
                return null;

            var appointment = prescription.MedicalRecord.Appointment;

            // Ownership check: only the doctor or the patient of this appointment.
            if (appointment.DoctorId != userId && appointment.PatientId != userId)
                throw new UnauthorizedAccessException("You are not authorized to view this prescription.");

            var doctorUser = appointment.Doctor.User;
            var patientUser = appointment.Patient.User;

            return new PrescriptionPrintViewModel
            {
                PrescriptionId = prescription.Id,
                MedicalRecordId = prescription.MedicalRecordId,
                CreatedAt = prescription.CreatedAt,
                DoctorName = $"{doctorUser.FirstName} {doctorUser.LastName}".Trim(),
                DoctorSpecialization = appointment.Doctor.Specialization?.Name,
                PatientName = $"{patientUser.FirstName} {patientUser.LastName}".Trim(),
                PatientAge = appointment.Patient.Age,
                Diagnosis = prescription.MedicalRecord.Diagnosis,
                Items = prescription.PrescriptionItems.Select(item => new PrescriptionPrintItem
                {
                    MedicationName = item.MedicationName,
                    Dosage = item.Dosage,
                    Frequency = item.Frequency,
                    Duration = item.Duration,
                    Instructions = item.Instructions
                }).ToList()
            };
        }
    }
}