using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;

namespace MediCare.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IDoctorRepository Doctors { get; }

        IPatientRepository Patients { get; }

        IAppointmentRepository Appointments { get; }

        ISpecializationRepository Specializations { get; }

        /// <summary>Doctor working hours (used to generate free slots).</summary>
        IGenericRepository<DoctorSchedule> DoctorSchedules { get; }

        /// <summary>Doctor vacations (no slots are offered during a vacation).</summary>
        IGenericRepository<DoctorVacation> DoctorVacations { get; }

        IMedicalRecordRepository MedicalRecords { get; }

        IGenericRepository<MedicalDocument> MedicalDocuments { get; }

        IPrescriptionRepository Prescriptions { get; }

        INotificationRepository Notifications { get; }

        /// <summary>MRI scans and their AI analyses.</summary>
        IMriScanRepository MriScans { get; }

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}