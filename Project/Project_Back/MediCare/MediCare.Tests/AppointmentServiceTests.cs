using MediCare.Data.Entities;
using MediCare.Services.Factories;
using MediCare.Services.Implementations;
using MediCare.Services.ViewModels;

namespace MediCare.Tests;

/// <summary>Exercises appointment conflict and status rules against an isolated in-memory database.</summary>
public sealed class AppointmentServiceTests
{
    /// <summary>Refuses a booking when the selected slot is already occupied.</summary>
    [Fact]
    public async Task BookAppointmentAsync_RefusesDoubleBooking()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var date = NextWeekday(DateTime.Today.AddDays(2));
        await AddScheduleAndAppointment(context, visit.DoctorId, visit.PatientId, date, new TimeOnly(10, 0));
        var service = new AppointmentService(TestDbFactory.CreateUnitOfWork(context), new AppointmentFactory());

        var result = await service.BookAppointmentAsync(visit.PatientId, new BookAppointmentVM
        {
            DoctorId = visit.DoctorId, AppointmentDate = date, StartTime = new TimeOnly(10, 0), Type = "Consultation"
        });

        Assert.False(result.Succeeded);
    }

    /// <summary>Refuses a booking when the requested appointment date is a doctor vacation.</summary>
    [Fact]
    public async Task BookAppointmentAsync_RefusesDoctorsVacation()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var date = NextWeekday(DateTime.Today.AddDays(2));
        context.DoctorSchedules.Add(Schedule(visit.DoctorId, date));
        context.DoctorVacations.Add(new DoctorVacation { DoctorId = visit.DoctorId, StartDate = DateOnly.FromDateTime(date), EndDate = DateOnly.FromDateTime(date), Reason = "Leave" });
        await context.SaveChangesAsync();
        var service = new AppointmentService(TestDbFactory.CreateUnitOfWork(context), new AppointmentFactory());

        var result = await service.BookAppointmentAsync(visit.PatientId, new BookAppointmentVM
        {
            DoctorId = visit.DoctorId, AppointmentDate = date, StartTime = new TimeOnly(10, 0), Type = "Consultation"
        });

        Assert.False(result.Succeeded);
    }

    /// <summary>Allows the existing Pending-to-Confirmed doctor transition.</summary>
    [Fact]
    public async Task AcceptAsync_ConfirmsPendingAppointment()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var appointment = await AddScheduleAndAppointment(context, visit.DoctorId, visit.PatientId, NextWeekday(DateTime.Today.AddDays(2)), new TimeOnly(10, 0));
        appointment.Status = AppointmentStatus.Pending;
        await context.SaveChangesAsync();
        var service = new AppointmentService(TestDbFactory.CreateUnitOfWork(context), new AppointmentFactory());

        var result = await service.AcceptAsync(appointment.Id, visit.DoctorId);

        Assert.True(result.Succeeded);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    /// <summary>Rejects the invalid Pending-to-Done transition.</summary>
    [Fact]
    public async Task CompleteAsync_RejectsPendingAppointment()
    {
        using var context = TestDbFactory.CreateContext();
        var visit = await TestDbFactory.AddVisitAsync(context);
        var appointment = await AddScheduleAndAppointment(context, visit.DoctorId, visit.PatientId, NextWeekday(DateTime.Today.AddDays(2)), new TimeOnly(10, 0));
        appointment.Status = AppointmentStatus.Pending;
        await context.SaveChangesAsync();
        var service = new AppointmentService(TestDbFactory.CreateUnitOfWork(context), new AppointmentFactory());

        var result = await service.CompleteAsync(appointment.Id, visit.DoctorId);

        Assert.False(result.Succeeded);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
    }

    private static async Task<Appointment> AddScheduleAndAppointment(MediCare.Data.Data.ApplicationDbContext context, string doctorId, string patientId, DateTime date, TimeOnly time)
    {
        context.DoctorSchedules.Add(Schedule(doctorId, date));
        var appointment = new Appointment { DoctorId = doctorId, PatientId = patientId, AppointmentDate = date, StartTime = time, Type = "Consultation", Status = AppointmentStatus.Pending, PaymentStatus = "Unpaid", Fee = 300m };
        context.Appointments.Add(appointment);
        await context.SaveChangesAsync();
        return appointment;
    }

    private static DoctorSchedule Schedule(string doctorId, DateTime date) => new()
    {
        DoctorId = doctorId, DayOfWeek = date.DayOfWeek, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(12), SlotMinutes = 30, IsActive = true
    };

    private static DateTime NextWeekday(DateTime date)
    {
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) date = date.AddDays(1);
        return date.Date;
    }
}
