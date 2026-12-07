using MediCare.Data.Entities;
using MediCare.Data.Data;
using MediCare.Data.Repositories.Implementations;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Factories;
using MediCare.Services.Implementations;
using MediCare.Services.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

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
        var existingAppointment = await AddScheduleAndAppointment(context, visit.DoctorId, visit.PatientId, date, new TimeOnly(10, 0));
        existingAppointment.Status = "pending";
        await context.SaveChangesAsync();
        var service = CreateService(context);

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
        var service = CreateService(context);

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
        var service = CreateService(context);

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
        var service = CreateService(context);

        var result = await service.CompleteAsync(appointment.Id, visit.DoctorId);

        Assert.False(result.Succeeded);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
    }

    private static async Task<Appointment> AddScheduleAndAppointment(ApplicationDbContext context, string doctorId, string patientId, DateTime date, TimeOnly time)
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

    private static AppointmentService CreateService(ApplicationDbContext context)
    {
        var unitOfWork = DispatchProxy.Create<IUnitOfWork, TestUnitOfWorkProxy>();
        ((TestUnitOfWorkProxy)(object)unitOfWork).Configure(context);
        return new AppointmentService(unitOfWork, new AppointmentFactory());
    }

    private static class TestDbFactory
    {
        public static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        public static async Task<TestVisit> AddVisitAsync(ApplicationDbContext context)
        {
            var specialization = new Specialization { Name = "Neurology", NameAr = "Neurology", Description = "Test", ImageUrl = "test.jpg" };
            var doctorUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), UserName = "doctor@test.invalid", Email = "doctor@test.invalid", FirstName = "Test", LastName = "Doctor" };
            var patientUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), UserName = "patient@test.invalid", Email = "patient@test.invalid", FirstName = "Test", LastName = "Patient" };
            context.Users.AddRange(doctorUser, patientUser);
            context.Specializations.Add(specialization);
            await context.SaveChangesAsync();
            context.Doctors.Add(new Doctor { Id = doctorUser.Id, User = doctorUser, ConsultationFee = 300m, City = "Cairo", ApprovalStatus = "Approved", SpecializationId = specialization.Id, Specialization = specialization });
            context.Patients.Add(new Patient { Id = patientUser.Id, User = patientUser, DateOfBirth = new DateOnly(1995, 5, 20) });
            await context.SaveChangesAsync();
            return new TestVisit(doctorUser.Id, patientUser.Id);
        }
    }

    private sealed record TestVisit(string DoctorId, string PatientId);

    /// <summary>Provides repository instances through IUnitOfWork without coupling to optional teammate repositories.</summary>
    public class TestUnitOfWorkProxy : DispatchProxy
    {
        private readonly Dictionary<string, object> _repositories = new(StringComparer.Ordinal);
        private ApplicationDbContext? _context;

        /// <summary>Configures the proxy with real EF repositories using the test database context.</summary>
        public void Configure(ApplicationDbContext context)
        {
            _context = context;
            _repositories[nameof(IUnitOfWork.Doctors)] = new DoctorRepository(context);
            _repositories[nameof(IUnitOfWork.Patients)] = new PatientRepository(context);
            _repositories[nameof(IUnitOfWork.Appointments)] = new AppointmentRepository(context);
            _repositories[nameof(IUnitOfWork.Specializations)] = new SpecializationRepository(context);
            _repositories[nameof(IUnitOfWork.DoctorSchedules)] = new GenericRepository<DoctorSchedule>(context);
            _repositories[nameof(IUnitOfWork.DoctorVacations)] = new GenericRepository<DoctorVacation>(context);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IUnitOfWork.SaveChangesAsync)) return _context!.SaveChangesAsync((CancellationToken)(args?[0] ?? default(CancellationToken)));
            if (targetMethod?.Name.StartsWith("get_", StringComparison.Ordinal) == true)
                return _repositories.GetValueOrDefault(targetMethod.Name[4..]);
            throw new NotSupportedException($"The test did not configure {targetMethod?.Name}.");
        }
    }
}
