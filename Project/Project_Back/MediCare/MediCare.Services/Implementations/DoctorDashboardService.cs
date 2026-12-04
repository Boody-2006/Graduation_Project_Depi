
using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;

namespace MediCare.Services.Implementations
{
    public class DoctorDashboardService : IDoctorDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DoctorDashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ==========================================
        // Upcoming Confirmed Appointments
        // ==========================================

        public async Task<List<AppointmentVM>> GetUpcomingAppointmentsAsync(
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return new List<AppointmentVM>();

            var appointments = await _unitOfWork.Appointments
                .GetByDoctorAsync(doctorId);

            var now = DateTime.Now;
            var currentTime = TimeOnly.FromDateTime(now);

            return appointments
                .Where(a =>
                    string.Equals(
                        a.Status,
                        "Confirmed",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    (
                        a.AppointmentDate.Date > now.Date
                        ||
                        (
                            a.AppointmentDate.Date == now.Date
                            && a.StartTime >= currentTime
                        )
                    )
                )
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new AppointmentVM
                {
                    Id = a.Id,
                    DoctorId = a.DoctorId,
                    PatientId = a.PatientId,

                    PatientName = a.Patient?.User != null
                        ? $"{a.Patient.User.FirstName} {a.Patient.User.LastName}"
                        : "Unknown Patient",

                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    Status = a.Status,
                    Type = a.Type,
                    Fee = a.Fee
                })
                .ToList();
        }

        // ==========================================
        // Doctor Calendar
        // ==========================================

        public async Task<List<DoctorCalendarAppointmentVM>> GetCalendarAppointmentsAsync(
            string doctorId,
            DateTime startDate,
            DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(doctorId) || startDate.Date > endDate.Date)
                return new List<DoctorCalendarAppointmentVM>();

            var appointments = await _unitOfWork.Appointments
                .GetByDoctorAsync(doctorId);

            return appointments
                .Where(a =>
                    a.AppointmentDate.Date >= startDate.Date &&
                    a.AppointmentDate.Date <= endDate.Date)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new DoctorCalendarAppointmentVM
                {
                    Id = a.Id,
                    PatientName = a.Patient?.User != null
                        ? $"{a.Patient.User.FirstName} {a.Patient.User.LastName}".Trim()
                        : "Unknown Patient",
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    Type = a.Type,
                    Status = a.Status
                })
                .ToList();
        }

        // ==========================================
        // Appointment Protection
        // ==========================================

        private async Task<bool> HasUpcomingAppointmentsAsync(
            string doctorId,
            DateOnly? startDate = null,
            DateOnly? endDate = null,
            DayOfWeek? dayOfWeek = null)
        {
            var activeStatuses = new List<string>
            {
                "Pending",
                "Confirmed"
            };

            var appointments = await _unitOfWork.Appointments
                .GetByDoctorAsync(doctorId);

            var today = DateOnly.FromDateTime(DateTime.Today);

            return appointments.Any(appointment =>
            {
                if (!activeStatuses.Contains(
                    appointment.Status,
                    StringComparer.OrdinalIgnoreCase))
                {
                    return false;
                }

                var appointmentDate =
                    DateOnly.FromDateTime(appointment.AppointmentDate);

                if (appointmentDate < today)
                    return false;

                if (startDate.HasValue &&
                    appointmentDate < startDate.Value)
                    return false;

                if (endDate.HasValue &&
                    appointmentDate > endDate.Value)
                    return false;

                if (dayOfWeek.HasValue &&
                    appointmentDate.DayOfWeek != dayOfWeek.Value)
                    return false;

                return true;
            });
        }

        // ==========================================
        // Doctor Schedules
        // ==========================================

        public async Task<List<DoctorScheduleVM>> GetSchedulesAsync(
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return new List<DoctorScheduleVM>();

            var schedules = await _unitOfWork.DoctorSchedules
                .FindAsync(s => s.DoctorId == doctorId);

            return schedules
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .Select(s => new DoctorScheduleVM
                {
                    Id = s.Id,
                    DayOfWeek = s.DayOfWeek,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    SlotMinutes = s.SlotMinutes,
                    IsActive = s.IsActive
                })
                .ToList();
        }

        public async Task<DoctorScheduleVM?> GetScheduleByIdAsync(
            int scheduleId,
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return null;

            var schedule = await _unitOfWork.DoctorSchedules
                .GetByIdAsync(scheduleId);

            if (schedule == null || schedule.DoctorId != doctorId)
                return null;

            return new DoctorScheduleVM
            {
                Id = schedule.Id,
                DayOfWeek = schedule.DayOfWeek,
                StartTime = schedule.StartTime,
                EndTime = schedule.EndTime,
                SlotMinutes = schedule.SlotMinutes,
                IsActive = schedule.IsActive
            };
        }

        public async Task<bool> AddScheduleAsync(
            string doctorId,
            DoctorScheduleVM model)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            if (!Enum.IsDefined(model.DayOfWeek))
                return false;

            if (model.StartTime >= model.EndTime)
                return false;

            if (model.SlotMinutes <= 0 || model.SlotMinutes > 120)
                return false;

            var existingSchedules = await _unitOfWork.DoctorSchedules
                .FindAsync(s =>
                    s.DoctorId == doctorId &&
                    s.DayOfWeek == model.DayOfWeek);

            bool hasOverlap = existingSchedules.Any(s =>
                model.StartTime < s.EndTime &&
                model.EndTime > s.StartTime);

            if (hasOverlap)
                return false;

            var schedule = new DoctorSchedule
            {
                DoctorId = doctorId,
                DayOfWeek = model.DayOfWeek,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                SlotMinutes = model.SlotMinutes,
                IsActive = model.IsActive
            };

            await _unitOfWork.DoctorSchedules.AddAsync(schedule);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> UpdateScheduleAsync(
            string doctorId,
            DoctorScheduleVM model)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            if (!Enum.IsDefined(model.DayOfWeek))
                return false;

            if (model.StartTime >= model.EndTime)
                return false;

            if (model.SlotMinutes <= 0 || model.SlotMinutes > 120)
                return false;

            var schedule = await _unitOfWork.DoctorSchedules
                .GetByIdAsync(model.Id);

            if (schedule == null || schedule.DoctorId != doctorId)
                return false;

            var existingSchedules = await _unitOfWork.DoctorSchedules
                .FindAsync(s =>
                    s.DoctorId == doctorId &&
                    s.DayOfWeek == model.DayOfWeek &&
                    s.Id != model.Id);

            bool hasOverlap = existingSchedules.Any(s =>
                model.StartTime < s.EndTime &&
                model.EndTime > s.StartTime);

            if (hasOverlap)
                return false;

            bool scheduleChanged =
                schedule.DayOfWeek != model.DayOfWeek ||
                schedule.StartTime != model.StartTime ||
                schedule.EndTime != model.EndTime ||
                schedule.SlotMinutes != model.SlotMinutes ||
                schedule.IsActive != model.IsActive;

            if (scheduleChanged)
            {
                bool hasOldDayAppointments =
                    await HasUpcomingAppointmentsAsync(
                        doctorId,
                        dayOfWeek: schedule.DayOfWeek);

                if (hasOldDayAppointments)
                    return false;

                if (schedule.DayOfWeek != model.DayOfWeek)
                {
                    bool hasNewDayAppointments =
                        await HasUpcomingAppointmentsAsync(
                            doctorId,
                            dayOfWeek: model.DayOfWeek);

                    if (hasNewDayAppointments)
                        return false;
                }
            }

            schedule.DayOfWeek = model.DayOfWeek;
            schedule.StartTime = model.StartTime;
            schedule.EndTime = model.EndTime;
            schedule.SlotMinutes = model.SlotMinutes;
            schedule.IsActive = model.IsActive;

            await _unitOfWork.DoctorSchedules.UpdateAsync(schedule);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteScheduleAsync(
            int scheduleId,
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            var schedule = await _unitOfWork.DoctorSchedules
                .GetByIdAsync(scheduleId);

            if (schedule == null || schedule.DoctorId != doctorId)
                return false;

            bool hasAppointments = await HasUpcomingAppointmentsAsync(
                doctorId,
                dayOfWeek: schedule.DayOfWeek);

            if (hasAppointments)
                return false;

            await _unitOfWork.DoctorSchedules.DeleteAsync(schedule);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        // ==========================================
        // Doctor Vacations
        // ==========================================

        public async Task<List<DoctorVacationVM>> GetVacationsAsync(
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return new List<DoctorVacationVM>();

            var vacations = await _unitOfWork.DoctorVacations
                .FindAsync(v => v.DoctorId == doctorId);

            return vacations
                .OrderBy(v => v.StartDate)
                .Select(v => new DoctorVacationVM
                {
                    Id = v.Id,
                    StartDate = v.StartDate,
                    EndDate = v.EndDate,
                    Reason = v.Reason
                })
                .ToList();
        }

        public async Task<DoctorVacationVM?> GetVacationByIdAsync(
            int vacationId,
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return null;

            var vacation = await _unitOfWork.DoctorVacations
                .GetByIdAsync(vacationId);

            if (vacation == null || vacation.DoctorId != doctorId)
                return null;

            return new DoctorVacationVM
            {
                Id = vacation.Id,
                StartDate = vacation.StartDate,
                EndDate = vacation.EndDate,
                Reason = vacation.Reason
            };
        }

        public async Task<bool> AddVacationAsync(
            string doctorId,
            DoctorVacationVM model)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            if (model.StartDate == default || model.EndDate == default)
                return false;

            if (model.StartDate > model.EndDate)
                return false;

            if (model.StartDate < DateOnly.FromDateTime(DateTime.Today))
                return false;

            var existingVacations = await _unitOfWork.DoctorVacations
                .FindAsync(v => v.DoctorId == doctorId);

            bool hasOverlap = existingVacations.Any(v =>
                model.StartDate <= v.EndDate &&
                model.EndDate >= v.StartDate);

            if (hasOverlap)
                return false;

            bool hasAppointments = await HasUpcomingAppointmentsAsync(
                doctorId,
                model.StartDate,
                model.EndDate);

            if (hasAppointments)
                return false;

            var vacation = new DoctorVacation
            {
                DoctorId = doctorId,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                Reason = model.Reason
            };

            await _unitOfWork.DoctorVacations.AddAsync(vacation);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> UpdateVacationAsync(
            string doctorId,
            DoctorVacationVM model)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            if (model.StartDate == default || model.EndDate == default)
                return false;

            if (model.StartDate > model.EndDate)
                return false;

            if (model.StartDate < DateOnly.FromDateTime(DateTime.Today))
                return false;

            var vacation = await _unitOfWork.DoctorVacations
                .GetByIdAsync(model.Id);

            if (vacation == null || vacation.DoctorId != doctorId)
                return false;

            var existingVacations = await _unitOfWork.DoctorVacations
                .FindAsync(v =>
                    v.DoctorId == doctorId &&
                    v.Id != model.Id);

            bool hasOverlap = existingVacations.Any(v =>
                model.StartDate <= v.EndDate &&
                model.EndDate >= v.StartDate);

            if (hasOverlap)
                return false;

            bool hasAppointments = await HasUpcomingAppointmentsAsync(
                doctorId,
                model.StartDate,
                model.EndDate);

            if (hasAppointments)
                return false;

            vacation.StartDate = model.StartDate;
            vacation.EndDate = model.EndDate;
            vacation.Reason = model.Reason;

            await _unitOfWork.DoctorVacations.UpdateAsync(vacation);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteVacationAsync(
            int vacationId,
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return false;

            var vacation = await _unitOfWork.DoctorVacations
                .GetByIdAsync(vacationId);

            if (vacation == null || vacation.DoctorId != doctorId)
                return false;

            await _unitOfWork.DoctorVacations.DeleteAsync(vacation);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
