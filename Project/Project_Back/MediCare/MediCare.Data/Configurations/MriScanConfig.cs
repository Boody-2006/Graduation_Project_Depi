using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class MriScanConfig : IEntityTypeConfiguration<MriScan>
    {
        public void Configure(EntityTypeBuilder<MriScan> builder)
        {
            builder.HasKey(m => m.Id);

            builder.HasOne(m => m.MedicalRecord)
                .WithMany()
                .HasForeignKey(m => m.MedicalRecordId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(m => m.Patient)
                .WithMany()
                .HasForeignKey(m => m.PatientId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(m => m.Doctor)
                .WithMany()
                .HasForeignKey(m => m.DoctorId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}