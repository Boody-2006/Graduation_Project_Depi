using MediCare.Data.Entities;
using MediCare.Data.Repositories.Implementations;

namespace MediCare.Data.Repositories.Interfaces
{
    public interface IAppointmentRepository : IGenericRepository<Appointment>
    {
        /// <summary>
        /// Appointments of a doctor on one day that still occupy a slot
        /// (Pending / Confirmed / Done).
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetActiveByDoctorAndDateAsync(
            string doctorId,
            DateTime date,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// One appointment with doctor, specialization and patient names included (read-only).
        /// </summary>
        Task<Appointment?> GetByIdWithDetailsAsync(
            int id,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// All appointments of a patient, newest first, with details included.
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetByPatientAsync(
            string patientId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Appointments of a doctor, optionally filtered by statuses and/or one day, with details included.
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetByDoctorAsync(
            string doctorId,
            IReadOnlyList<string>? statuses = null,
            DateTime? date = null,
            CancellationToken cancellationToken = default);

        /// <summary>Returns filtered appointments with related doctor, patient, and specialization data for admin reports.</summary>
        Task<IReadOnlyList<Appointment>> GetForAdminAsync(string? doctorId, string? status, DateTime? from, DateTime? through, CancellationToken cancellationToken = default);

        /// <summary>Projects report fields for an optional date range without materializing appointment entity graphs.</summary>
        Task<IReadOnlyList<AppointmentReportRow>> GetReportRowsAsync(DateTime? from, DateTime? through, CancellationToken cancellationToken = default);
        /// <summary>
        /// Gets confirmed appointments in the supplied date range that have not been reminded.
        /// Returned appointments are tracked so ReminderSentAt can be updated.
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetConfirmedWithoutReminderAsync(
            DateTime fromDate,
            DateTime toDate,
            CancellationToken cancellationToken = default);
    }
}