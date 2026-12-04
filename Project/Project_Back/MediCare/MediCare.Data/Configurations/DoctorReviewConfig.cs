using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediCare.Data.Entities;

namespace MediCare.Data.Configurations
{
    /// <summary>Rules for DoctorReview: rating 1 to 5, one review per appointment.</summary>
    public class DoctorReviewConfig : IEntityTypeConfiguration<DoctorReview>
    {
        public void Configure(EntityTypeBuilder<DoctorReview> builder)
        {
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Comment).HasMaxLength(1000);
            builder.HasIndex(r => r.AppointmentId).IsUnique();
            builder.ToTable(t => t.HasCheckConstraint(
                "CK_DoctorReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5"));
        }
    }
}