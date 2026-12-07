using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class MedicalDocumentConfig : IEntityTypeConfiguration<MedicalDocument>
    {
        public void Configure(EntityTypeBuilder<MedicalDocument> builder)
        {
            builder.HasKey(d => d.Id);

            builder.Property(d => d.OriginalFileName)
                .IsRequired()
                .HasMaxLength(260);

            builder.Property(d => d.StoredFileName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.ContentType)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.FilePath)
                .IsRequired()
                .HasMaxLength(260);

            builder.HasOne(d => d.MedicalRecord)
                .WithMany(m => m.MedicalDocuments)
                .HasForeignKey(d => d.MedicalRecordId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}