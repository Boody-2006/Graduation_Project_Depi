
namespace MediCare.Services.ViewModels
{
    public class DoctorCalendarVM
    {
        public DateTime SelectedDate { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string ViewMode { get; set; } = "week";

        public List<DoctorCalendarAppointmentVM> Appointments { get; set; } = new();

        public int TotalAppointments => Appointments.Count;

        public DateTime PreviousDate =>
            ViewMode == "day"
                ? SelectedDate.AddDays(-1)
                : SelectedDate.AddDays(-7);

        public DateTime NextDate =>
            ViewMode == "day"
                ? SelectedDate.AddDays(1)
                : SelectedDate.AddDays(7);
    }
}
