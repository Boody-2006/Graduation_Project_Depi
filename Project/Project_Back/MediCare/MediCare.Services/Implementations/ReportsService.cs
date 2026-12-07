using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;

namespace MediCare.Services.Implementations;

/// <summary>Builds admin analytics and appointment management data using repositories.</summary>
public sealed class ReportsService : IReportsService
{
    private readonly IAppointmentRepository _appointments;
    private readonly IDoctorRepository _doctors;

    /// <summary>Creates the reports service with appointment and doctor repositories.</summary>
    public ReportsService(IAppointmentRepository appointments, IDoctorRepository doctors)
    { _appointments = appointments; _doctors = doctors; }

    /// <inheritdoc />
    public async Task<ReportsViewModel> GetReportsAsync(DateTime? from, DateTime? through, CancellationToken cancellationToken = default)
    {
        var rows = await _appointments.GetReportRowsAsync(from, through, cancellationToken);
        var model = new ReportsViewModel { From = from, Through = through, TotalAppointments = rows.Count };
        var statuses = rows.Select(a => a.Status).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s).ToList();
        var monthly = rows.GroupBy(a => new DateTime(a.Year, a.Month, 1)).OrderBy(g => g.Key).ToList();
        model.Months = monthly.Select(g => g.Key.ToString("yyyy-MM")).ToList();
        foreach (var status in statuses)
            model.MonthlyStatus[status] = monthly.Select(g => g.Count(a => string.Equals(a.Status, status, StringComparison.OrdinalIgnoreCase))).ToList();

        model.PopularDoctors = rows.GroupBy(a => new { a.DoctorId, a.DoctorName })
            .OrderByDescending(g => g.Count()).Take(10).Select(g => new ReportCountItem(g.Key.DoctorName, g.Count())).ToList();
        model.PopularSpecializations = rows.GroupBy(a => a.SpecializationName)
            .OrderByDescending(g => g.Count()).Take(10).Select(g => new ReportCountItem(g.Key, g.Count())).ToList();
        var patients = rows.DistinctBy(a => a.PatientId).ToList();
        var today = DateOnly.FromDateTime(DateTime.Today);
        int AgeOf(DateOnly dob) { var age = today.Year - dob.Year; return dob > today.AddYears(-age) ? age - 1 : age; }
        model.AgeGroups = patients.GroupBy(p => AgeOf(p.DateOfBirth) < 18 ? "Under 18" : AgeOf(p.DateOfBirth) < 30 ? "18-29" : AgeOf(p.DateOfBirth) < 45 ? "30-44" : AgeOf(p.DateOfBirth) < 60 ? "45-59" : "60+")
            .OrderBy(g => g.Key).Select(g => new ReportCountItem(g.Key, g.Count())).ToList();
        model.Genders = patients.GroupBy(p => string.IsNullOrWhiteSpace(p.Gender) ? "Not specified" : p.Gender!)
            .OrderBy(g => g.Key).Select(g => new ReportCountItem(g.Key, g.Count())).ToList();

        var done = rows.Where(a => string.Equals(a.Status, AppointmentStatus.Done, StringComparison.OrdinalIgnoreCase)).ToList();
        model.RevenueByMonth = done.GroupBy(a => new DateTime(a.Year, a.Month, 1)).OrderBy(g => g.Key)
            .Select(g => new ReportAmountItem(g.Key.ToString("yyyy-MM"), g.Sum(a => a.ConsultationFee))).ToList();
        model.RevenueByDoctor = done.GroupBy(a => new { a.DoctorId, a.DoctorName })
            .OrderByDescending(g => g.Sum(a => a.ConsultationFee))
            .Select(g => new ReportAmountItem(g.Key.DoctorName, g.Sum(a => a.ConsultationFee))).ToList();
        model.TotalRevenue = done.Sum(a => a.ConsultationFee);
        return model;
    }

    /// <inheritdoc />
    public async Task<AdminAppointmentsViewModel> GetAppointmentsAsync(string? doctorId, string? status, DateTime? from, DateTime? through, CancellationToken cancellationToken = default)
    {
        var rows = await _appointments.GetForAdminAsync(doctorId, status, from, through, cancellationToken);
        var doctors = await _doctors.GetAllForAdminAsync(cancellationToken);
        return new AdminAppointmentsViewModel
        {
            DoctorId = doctorId, Status = status, From = from, Through = through,
            Doctors = doctors.Select(d => new DoctorOptionVM(d.Id, $"Dr. {d.User.FirstName} {d.User.LastName}".Trim())).ToList(),
            Appointments = rows.Select(a => new AppointmentVM
            {
                Id = a.Id, DoctorId = a.DoctorId, DoctorName = $"Dr. {a.Doctor.User.FirstName} {a.Doctor.User.LastName}".Trim(),
                SpecializationName = a.Doctor.Specialization.Name, PatientId = a.PatientId,
                PatientName = $"{a.Patient.User.FirstName} {a.Patient.User.LastName}".Trim(), AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime, Type = a.Type, Status = a.Status, Notes = a.Notes, CancelReason = a.CancelReason,
                CancelledBy = a.CancelledBy, Fee = a.Fee, PaymentStatus = a.PaymentStatus, RescheduledFromId = a.RescheduledFromId
            }).ToList()
        };
    }
}
