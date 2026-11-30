namespace MediCare.Services.ViewModels
{
    public class DoctorDashboardVM
    {
        public List<AppointmentVM> TodayAppointments { get; set; } = new();

        public List<AppointmentVM> PendingRequests { get; set; } = new();

        public List<AppointmentVM> UpcomingAppointments { get; set; } = new();

        public int TodayAppointmentsCount => TodayAppointments.Count;

        public int PendingRequestsCount => PendingRequests.Count;

        public int UpcomingAppointmentsCount => UpcomingAppointments.Count;
    }
}