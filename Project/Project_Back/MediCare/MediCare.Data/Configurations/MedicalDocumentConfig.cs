using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediCare.Data.Entities;

namespace MediCare.Data.Configurations
{
    /// <summary>Rules for MedicalDocument (uploaded X-rays and test results).</summary>
    public class MedicalDocumentConfig : IEntityTypeConfiguration<MedicalDocument>
    {
        public void Configure(EntityTypeBuilder<MedicalDocument> builder)
        {
            builder.HasKey(d => d.Id);
            builder.Property(d => d.OriginalFileName).IsRequired().HasMaxLength(260);
            builder.Property(d => d.StoredFileName).IsRequired().HasMaxLength(100);
            builder.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
            builder.Property(d => d.FilePath).IsRequired().HasMaxLength(260);
        }
    }
}