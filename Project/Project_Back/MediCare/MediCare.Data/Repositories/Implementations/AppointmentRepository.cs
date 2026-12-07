using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementations
{
    public class AppointmentRepository
        : GenericRepository<Appointment>, IAppointmentRepository
    {
        public AppointmentRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public async Task<IReadOnlyList<Appointment>> GetActiveByDoctorAndDateAsync(
            string doctorId,
            DateTime date,
            CancellationToken cancellationToken = default)
        {
            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);
            var activeStatuses = AppointmentStatus.Active
                .Select(status => status.ToLowerInvariant())
                .ToArray();

            return await _context.Set<Appointment>()
                .AsNoTracking()
                .Where(appointment =>
                    appointment.DoctorId == doctorId &&
                    appointment.AppointmentDate >= dayStart &&
                    appointment.AppointmentDate < dayEnd &&
                    activeStatuses.Contains(appointment.Status.ToLower()))
                .ToListAsync(cancellationToken);
        }

        public async Task<Appointment?> GetByIdWithDetailsAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            return await GetWithDetailsQuery()
                .FirstOrDefaultAsync(
                    appointment => appointment.Id == id,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Appointment>> GetByPatientAsync(
            string patientId,
            CancellationToken cancellationToken = default)
        {
            return await GetWithDetailsQuery()
                .Where(appointment => appointment.PatientId == patientId)
                .OrderByDescending(appointment => appointment.AppointmentDate)
                .ThenByDescending(appointment => appointment.StartTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Appointment>> GetByDoctorAsync(
            string doctorId,
            IReadOnlyList<string>? statuses = null,
            DateTime? date = null,
            CancellationToken cancellationToken = default)
        {
            var query = GetWithDetailsQuery()
                .Where(appointment => appointment.DoctorId == doctorId);

            if (statuses != null && statuses.Count > 0)
            {
                var normalizedStatuses = statuses.Select(status => status.ToLowerInvariant()).ToArray();
                query = query.Where(appointment => normalizedStatuses.Contains(appointment.Status.ToLower()));
            }

            if (date.HasValue)
            {
                var dayStart = date.Value.Date;
                var dayEnd = dayStart.AddDays(1);

                query = query.Where(appointment =>
                    appointment.AppointmentDate >= dayStart &&
                    appointment.AppointmentDate < dayEnd);
            }

            return await query
                .OrderBy(appointment => appointment.AppointmentDate)
                .ThenBy(appointment => appointment.StartTime)
                .ToListAsync(cancellationToken);
        }

        /// <summary>Returns filtered appointments with related data for reporting and admin management.</summary>
        public async Task<IReadOnlyList<Appointment>> GetForAdminAsync(string? doctorId, string? status, DateTime? from, DateTime? through, CancellationToken cancellationToken = default)
        {
            var query = GetWithDetailsQuery();
            if (!string.IsNullOrWhiteSpace(doctorId)) query = query.Where(a => a.DoctorId == doctorId);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(a => a.Status.ToLower() == status.ToLower());
            if (from.HasValue) query = query.Where(a => a.AppointmentDate >= from.Value.Date);
            if (through.HasValue) { var end = through.Value.Date.AddDays(1); query = query.Where(a => a.AppointmentDate < end); }
            return await query.OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime).ToListAsync(cancellationToken);
        }

        /// <summary>Returns only scalar fields needed for report aggregation.</summary>
        public async Task<IReadOnlyList<AppointmentReportRow>> GetReportRowsAsync(DateTime? from, DateTime? through, CancellationToken cancellationToken = default)
        {
            var query = _context.Set<Appointment>().AsNoTracking().AsQueryable();
            if (from.HasValue) query = query.Where(a => a.AppointmentDate >= from.Value.Date);
            if (through.HasValue) { var end = through.Value.Date.AddDays(1); query = query.Where(a => a.AppointmentDate < end); }
            return await query.Select(a => new AppointmentReportRow(
                a.AppointmentDate.Year, a.AppointmentDate.Month, a.Status, a.DoctorId,
                $"Dr. {a.Doctor.User.FirstName} {a.Doctor.User.LastName}".Trim(), a.Doctor.Specialization.Name,
                a.PatientId, a.Patient.DateOfBirth, a.Patient.User.Gender, a.Doctor.ConsultationFee))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Appointment>>
            GetConfirmedWithoutReminderAsync(
                DateTime fromDate,
                DateTime toDate,
                CancellationToken cancellationToken = default)
        {
            if (fromDate.Date > toDate.Date)
            {
                return Array.Empty<Appointment>();
            }

            var startDate = fromDate.Date;
            var endDateExclusive = toDate.Date.AddDays(1);

            return await _context.Set<Appointment>()
                .Include(appointment => appointment.Doctor)
                    .ThenInclude(doctor => doctor.User)
                .Include(appointment => appointment.Patient)
                    .ThenInclude(patient => patient.User)
                .Where(appointment =>
                    appointment.Status == AppointmentStatus.Confirmed &&
                    appointment.ReminderSentAt == null &&
                    appointment.AppointmentDate >= startDate &&
                    appointment.AppointmentDate < endDateExclusive)
                .OrderBy(appointment => appointment.AppointmentDate)
                .ThenBy(appointment => appointment.StartTime)
                .ToListAsync(cancellationToken);
        }

        private IQueryable<Appointment> GetWithDetailsQuery()
        {
            return _context.Set<Appointment>()
                .AsNoTracking()
                .Include(appointment => appointment.Doctor)
                    .ThenInclude(doctor => doctor.User)
                .Include(appointment => appointment.Doctor)
                    .ThenInclude(doctor => doctor.Specialization)
                .Include(appointment => appointment.Patient)
                    .ThenInclude(patient => patient.User);
        }
    }
}
