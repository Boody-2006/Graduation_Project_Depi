using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using Xunit;

namespace MediCare.Tests
{
    /// <summary>Only the doctor and the patient of a visit can read its prescription.</summary>
    public class PrescriptionServiceTests
    {
        [Fact]
        public async Task Patient_AndDoctor_OfTheVisit_CanRead()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            await AddPrescriptionAsync(context, visit.Record.Id);

            var forPatient = await CreateService(context, visit.PatientId).GetPrintModelAsync(visit.Record.Id);
            var forDoctor = await CreateService(context, visit.DoctorId).GetPrintModelAsync(visit.Record.Id);

            Assert.Equal("Sara Patient", forPatient!.PatientName);
            Assert.Equal("Ahmed Doctor", forDoctor!.DoctorName);
        }

        [Fact]
        public async Task AnotherUser_CannotRead()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            await AddPrescriptionAsync(context, visit.Record.Id);

            var stranger = CreateService(context, "some-other-patient");

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => stranger.GetPrintModelAsync(visit.Record.Id));
        }

        [Fact]
        public async Task AnonymousUser_CannotRead()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            await AddPrescriptionAsync(context, visit.Record.Id);

            var anonymous = CreateService(context, null);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => anonymous.GetPrintModelAsync(visit.Record.Id));
        }

        private static PrescriptionService CreateService(ApplicationDbContext context, string? userId) =>
            new(TestDbFactory.CreateUnitOfWork(context), new FakeCurrentUser(userId));

        private static async Task AddPrescriptionAsync(ApplicationDbContext context, int medicalRecordId)
        {
            context.Prescriptions.Add(new Prescription
            {
                MedicalRecordId = medicalRecordId,
                PrescriptionItems =
                {
                    new PrescriptionItem
                    {
                        MedicationName = "Paracetamol", Dosage = "500 mg",
                        Frequency = "Twice a day", Duration = "5 days"
                    }
                }
            });

            await context.SaveChangesAsync();
        }

        private sealed class FakeCurrentUser : ICurrentUserService
        {
            public FakeCurrentUser(string? userId) => UserId = userId;

            public string? UserId { get; }
            public string? Email => null;
            public bool IsAuthenticated => UserId != null;
            public bool IsInRole(string role) => false;
        }
    }
}