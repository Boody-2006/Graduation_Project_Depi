using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Implementations;

namespace MediCare.Tests
{
    /// <summary>Repository integration tests on an in-memory database.</summary>
    public class RepositoryIntegrationTests
    {
        [Fact]
        public async Task MedicalDocuments_AreFilteredByMedicalRecord()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            var repository = new GenericRepository<MedicalDocument>(context);

            await repository.AddAsync(NewDocument(visit.Record.Id, "xray.png"));
            await repository.AddAsync(NewDocument(visit.Record.Id, "lab.pdf"));
            await repository.AddAsync(NewDocument(9999, "other.pdf"));
            await context.SaveChangesAsync();

            var documents = await repository.FindAsync(d => d.MedicalRecordId == visit.Record.Id);

            Assert.Equal(2, documents.Count);
            Assert.DoesNotContain(documents, d => d.OriginalFileName == "other.pdf");
        }

        [Fact]
        public async Task DoctorReview_IsSavedAndLinkedToItsAppointment()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            var repository = new GenericRepository<DoctorReview>(context);

            await repository.AddAsync(new DoctorReview
            {
                AppointmentId = visit.Appointment.Id,
                Rating = 5,
                Comment = "Great doctor"
            });
            await context.SaveChangesAsync();

            var reviews = await repository.FindAsync(r => r.Appointment.DoctorId == visit.DoctorId);

            Assert.Equal(5, Assert.Single(reviews).Rating);
        }

        [Fact]
        public async Task ClinicSettings_HasTheDefaultSeedRow()
        {
            using var context = TestDbFactory.CreateContext();
            var repository = new GenericRepository<ClinicSettings>(context);

            var settings = Assert.Single(await repository.GetAllAsync());

            Assert.Equal(30, settings.DefaultSlotMinutes);
            Assert.Equal(24, settings.CancellationWindowHours);
        }

        [Fact]
        public async Task Prescription_IsLoadedWithItems()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            await AddPrescriptionAsync(context, visit.Record.Id);

            var prescription = await new PrescriptionRepository(context)
                .GetByMedicalRecordIdWithItemsAsync(visit.Record.Id);

            Assert.NotNull(prescription);
            Assert.Equal(2, prescription!.PrescriptionItems.Count);
        }

        [Fact]
        public async Task Prescription_ForPrint_IncludesDoctorAndPatientNames()
        {
            using var context = TestDbFactory.CreateContext();
            var visit = await TestDbFactory.AddVisitAsync(context);
            await AddPrescriptionAsync(context, visit.Record.Id);

            var prescription = await new PrescriptionRepository(context)
                .GetForPrintAsync(visit.Record.Id);

            Assert.NotNull(prescription);
            var appointment = prescription!.MedicalRecord.Appointment;
            Assert.Equal("Ahmed", appointment.Doctor.User.FirstName);
            Assert.Equal("Sara", appointment.Patient.User.FirstName);
            Assert.Equal("Neurology", appointment.Doctor.Specialization.Name);
        }

        [Fact]
        public async Task Prescription_ForPrint_ReturnsNullWhenMissing()
        {
            using var context = TestDbFactory.CreateContext();

            Assert.Null(await new PrescriptionRepository(context).GetForPrintAsync(12345));
        }

        private static MedicalDocument NewDocument(int medicalRecordId, string fileName) => new()
        {
            OriginalFileName = fileName,
            StoredFileName = Guid.NewGuid().ToString("N") + Path.GetExtension(fileName),
            ContentType = "application/octet-stream",
            FilePath = "stored",
            FileSize = 100,
            MedicalRecordId = medicalRecordId
        };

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
                    },
                    new PrescriptionItem
                    {
                        MedicationName = "Vitamin C", Dosage = "1000 mg",
                        Frequency = "Once a day", Duration = "10 days"
                    }
                }
            });

            await context.SaveChangesAsync();
        }
    }
}