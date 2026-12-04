using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorDashboardService
    {
        // Doctor Schedules
        Task<List<DoctorScheduleVM>> GetSchedulesAsync(string doctorId);

        Task<DoctorScheduleVM?> GetScheduleByIdAsync(int scheduleId, string doctorId);

        Task<bool> AddScheduleAsync(string doctorId, DoctorScheduleVM model);

        Task<bool> UpdateScheduleAsync(string doctorId, DoctorScheduleVM model);

        Task<bool> DeleteScheduleAsync(int scheduleId, string doctorId);

        // Doctor Vacations
        Task<List<DoctorVacationVM>> GetVacationsAsync(string doctorId);

        Task<DoctorVacationVM?> GetVacationByIdAsync(int vacationId, string doctorId);

        Task<bool> AddVacationAsync(string doctorId, DoctorVacationVM model);

        Task<bool> UpdateVacationAsync(string doctorId, DoctorVacationVM model);

        Task<bool> DeleteVacationAsync(int vacationId, string doctorId);

        // Upcoming Confirmed Appointments
        Task<List<AppointmentVM>> GetUpcomingAppointmentsAsync(string doctorId);

        Task<List<DoctorCalendarAppointmentVM>> GetCalendarAppointmentsAsync(
            string doctorId,
            DateTime startDate,
            DateTime endDate);

    }
}