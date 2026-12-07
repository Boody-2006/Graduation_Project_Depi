namespace MediCare.Data.Repositories.Implementations;

/// <summary>Minimal appointment projection used to build admin analytics without loading entity graphs.</summary>
public sealed record AppointmentReportRow(
    int Year, int Month, string Status, string DoctorId, string DoctorName,
    string SpecializationName, string PatientId, DateOnly DateOfBirth,
    string? Gender, decimal ConsultationFee);
