
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MediCare.Data.Entities;

namespace MediCare.Data.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Patient> Patients { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }

        public DbSet<DoctorVacation> DoctorVacations { get; set; }

        public DbSet<MedicalRecord> MedicalRecords { get; set; }

        public DbSet<Specialization> Specializations { get; set; }

        public DbSet<Doctor> Doctors { get; set; }

        public DbSet<Assistant> Assistants { get; set; }

        public DbSet<HomeAddress> HomeAddresses { get; set; }

        public DbSet<Prescription> Prescriptions { get; set; }

        public DbSet<PrescriptionItem> PrescriptionItems { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<MriScan> MriScans { get; set; }

        public DbSet<MriAnalysis> MriAnalyses { get; set; }

        public DbSet<DoctorReview> DoctorReviews { get; set; }

        public DbSet<MedicalDocument> MedicalDocuments { get; set; }

        public DbSet<NotificationPreference> NotificationPreferences { get; set; }

        public DbSet<ClinicSettings> ClinicSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }
}
