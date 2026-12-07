using MediCare.Data.Entities;
using MediCare.Data.Repositories.Implementations;
using MediCare.Services.Implementations;

namespace MediCare.Tests;

/// <summary>Verifies report aggregation against an isolated database.</summary>
public sealed class ReportsServiceTests
{
    /// <summary>Uses the doctor's current consultation fee, not the appointment's stored fee snapshot, for Done revenue.</summary>
    [Fact]
    public async Task GetReportsAsync_UsesDoctorConsultationFeeForDoneRevenue()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var doctor = context.Doctors.Single(item => item.Id == visit.DoctorId);
        doctor.ConsultationFee = 450m;
        visit.Appointment.Fee = 175m;
        var pendingAppointment = new Appointment
        {
            DoctorId = visit.DoctorId,
            PatientId = visit.PatientId,
            AppointmentDate = DateTime.Today,
            StartTime = new TimeOnly(11, 0),
            Type = "Consultation",
            Status = "pending",
            PaymentStatus = "Unpaid",
            Fee = 300m
        };
        context.Appointments.Add(pendingAppointment);
        await context.SaveChangesAsync();
        var service = new ReportsService(new AppointmentRepository(context), new DoctorRepository(context));

        var model = await service.GetReportsAsync(DateTime.Today.AddDays(-2), DateTime.Today);

        Assert.Equal(450m, doctor.ConsultationFee);
        Assert.Equal(175m, visit.Appointment.Fee);
        Assert.Equal(2, model.TotalAppointments);
        Assert.Equal(450m, model.TotalRevenue);
        Assert.Single(model.RevenueByDoctor);
        Assert.Equal(450m, model.RevenueByDoctor[0].Amount);
        Assert.Contains(model.MonthlyStatus, status =>
            status.Key.Equals("pending", StringComparison.OrdinalIgnoreCase) && status.Value.SequenceEqual(new[] { 1 }));
        Assert.Contains(model.MonthlyStatus, status =>
            status.Key.Equals("Done", StringComparison.OrdinalIgnoreCase) && status.Value.SequenceEqual(new[] { 1 }));
    }

    /// <summary>Applies the selected doctor, status, and inclusive date filters together.</summary>
    [Fact]
    public async Task GetAppointmentsAsync_AppliesFiltersAndMatchesStatusCaseInsensitively()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var service = new ReportsService(new AppointmentRepository(context), new DoctorRepository(context));

        var model = await service.GetAppointmentsAsync(
            visit.DoctorId,
            "done",
            DateTime.Today.AddDays(-1),
            DateTime.Today.AddDays(-1));

        var appointment = Assert.Single(model.Appointments);
        Assert.Equal(visit.Appointment.Id, appointment.Id);
        Assert.Equal(visit.DoctorId, appointment.DoctorId);
    }
}
