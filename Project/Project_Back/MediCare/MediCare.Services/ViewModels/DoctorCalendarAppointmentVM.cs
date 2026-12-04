
namespace MediCare.Services.ViewModels
{
    public class DoctorCalendarAppointmentVM
    {
        public int Id { get; set; }

        public string PatientName { get; set; } = string.Empty;

        public DateTime AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public string Type { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;
    }
}
