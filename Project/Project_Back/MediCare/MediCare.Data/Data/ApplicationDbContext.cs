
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
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Patient>()
                .HasOne(p => p.User)
                .WithOne(u => u.Patient)
                .HasForeignKey<Patient>(p => p.Id)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithOne(u => u.Doctor)
                .HasForeignKey<Doctor>(d => d.Id)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Assistant>()
                .HasOne(a => a.User)
                .WithOne(u => u.Assistant)
                .HasForeignKey<Assistant>(a => a.Id)
                .OnDelete(DeleteBehavior.NoAction);


            modelBuilder.Entity<ApplicationUser>()
                .HasOne(u => u.HomeAddress)
                .WithMany()
                .HasForeignKey(u => u.AddressId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.IsActive)
                .HasDefaultValue(true);

            modelBuilder.Entity<MriScan>()
                .HasOne(m => m.MedicalRecord)
                .WithMany()
                .HasForeignKey(m => m.MedicalRecordId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MriScan>()
                .HasOne(m => m.Patient)
                .WithMany()
                .HasForeignKey(m => m.PatientId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MriScan>()
                .HasOne(m => m.Doctor)
                .WithMany()
                .HasForeignKey(m => m.DoctorId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MriAnalysis>()
                .HasOne(a => a.MriScan)
                .WithMany(m => m.Analyses)
                .HasForeignKey(a => a.MriScanId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MriAnalysis>()
                .HasOne(a => a.ReviewedByDoctor)
                .WithMany()
                .HasForeignKey(a => a.ReviewedByDoctorId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<DoctorReview>()
                .HasOne(r => r.Appointment)
                .WithMany()
                .HasForeignKey(r => r.AppointmentId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MedicalDocument>()
                .HasOne(d => d.MedicalRecord)
                .WithMany(m => m.MedicalDocuments)
                .HasForeignKey(d => d.MedicalRecordId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<NotificationPreference>()
                .HasOne(p => p.User)
                .WithMany(u => u.NotificationPreferences)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
