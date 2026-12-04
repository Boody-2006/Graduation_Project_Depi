namespace MediCare.Data.Entities;

public class DoctorReview
{
    public int Id { get; set; }

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;
}