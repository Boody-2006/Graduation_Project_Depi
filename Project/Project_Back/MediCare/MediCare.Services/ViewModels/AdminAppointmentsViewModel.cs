using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels;

/// <summary>Admin appointment list, filters, and available doctor options.</summary>
public sealed class AdminAppointmentsViewModel
{
    /// <summary>Optional doctor filter.</summary>
    public string? DoctorId { get; set; }
    /// <summary>Optional appointment status filter.</summary>
    public string? Status { get; set; }
    /// <summary>Optional inclusive start date.</summary>
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    /// <summary>Optional inclusive end date.</summary>
    [DataType(DataType.Date)] public DateTime? Through { get; set; }
    /// <summary>Filtered appointments.</summary>
    public List<AppointmentVM> Appointments { get; set; } = [];
    /// <summary>Doctors available in the doctor filter.</summary>
    public List<DoctorOptionVM> Doctors { get; set; } = [];
}

/// <summary>Doctor option used by admin appointment filters.</summary>
public sealed record DoctorOptionVM(string Id, string Name);
