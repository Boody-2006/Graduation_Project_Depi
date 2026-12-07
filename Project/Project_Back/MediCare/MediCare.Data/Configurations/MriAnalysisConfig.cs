using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class MriAnalysisConfig : IEntityTypeConfiguration<MriAnalysis>
    {
        public void Configure(EntityTypeBuilder<MriAnalysis> builder)
        {
            builder.HasKey(a => a.Id);

            builder.HasOne(a => a.MriScan)
                .WithMany(m => m.Analyses)
                .HasForeignKey(a => a.MriScanId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(a => a.ReviewedByDoctor)
                .WithMany()
                .HasForeignKey(a => a.ReviewedByDoctorId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}