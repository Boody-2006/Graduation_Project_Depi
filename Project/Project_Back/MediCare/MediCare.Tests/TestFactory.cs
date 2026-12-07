using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Implementations;
using MediCare.Data.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests
{
    /// <summary>Creates a fresh in-memory database and ready-made test data.</summary>
    public static class TestDbFactory
    {
        public static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        public static IUnitOfWork CreateUnitOfWork(ApplicationDbContext context)
        {
            return new MediCare.Data.UnitOfWork.UnitOfWork(
                context,
                new DoctorRepository(context),
                new PatientRepository(context),
                new AppointmentRepository(context),
                new SpecializationRepository(context),
                new GenericRepository<DoctorSchedule>(context),
                new GenericRepository<DoctorVacation>(context),
                new MedicalRecordRepository(context),
                new GenericRepository<MedicalDocument>(context),
                new PrescriptionRepository(context),
                new NotificationRepository(context),
                new MriScanRepository(context));
        }

        /// <summary>One doctor, one patient, one Done appointment and its medical record.</summary>
        public static async Task<TestVisit> AddVisitAsync(ApplicationDbContext context)
        {
            var specialization = new Specialization
            {
                Name = "Neurology",
                NameAr = "Neurology",
                Description = "Test",
                ImageUrl = "x.jpg"
            };

            var doctorUser = new ApplicationUser
            {
                Id = "doctor-1",
                UserName = "doctor1@test.com",
                Email = "doctor1@test.com",
                FirstName = "Ahmed",
                LastName = "Doctor"
            };

            var patientUser = new ApplicationUser
            {
                Id = "patient-1",
                UserName = "patient1@test.com",
                Email = "patient1@test.com",
                FirstName = "Sara",
                LastName = "Patient"
            };

            context.Users.AddRange(doctorUser, patientUser);
            context.Specializations.Add(specialization);
            await context.SaveChangesAsync();

            context.Doctors.Add(new Doctor
            {
                Id = doctorUser.Id,
                ConsultationFee = 300m,
                City = "Cairo",
                ApprovalStatus = "Approved",
                SpecializationId = specialization.Id
            });

            context.Patients.Add(new Patient
            {
                Id = patientUser.Id,
                DateOfBirth = new DateOnly(1995, 5, 20)
            });

            await context.SaveChangesAsync();

            var appointment = new Appointment
            {
                DoctorId = doctorUser.Id,
                PatientId = patientUser.Id,
                AppointmentDate = DateTime.Today.AddDays(-1),
                StartTime = new TimeOnly(10, 0),
                Type = "Consultation",
                Status = AppointmentStatus.Done,
                PaymentStatus = "Paid",
                Fee = 300m
            };

            context.Appointments.Add(appointment);
            await context.SaveChangesAsync();

            var record = new MedicalRecord
            {
                AppointmentId = appointment.Id,
                Symptoms = "Headache",
                Diagnosis = "Migraine",
                CreatedAt = DateTime.UtcNow
            };

            context.MedicalRecords.Add(record);
            await context.SaveChangesAsync();

            return new TestVisit(doctorUser.Id, patientUser.Id, appointment, record);
        }
    }

    public record TestVisit(string DoctorId, string PatientId, Appointment Appointment, MedicalRecord Record);
}
