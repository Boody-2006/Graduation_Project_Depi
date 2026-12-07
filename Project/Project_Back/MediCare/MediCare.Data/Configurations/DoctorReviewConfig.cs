using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class DoctorReviewConfig : IEntityTypeConfiguration<DoctorReview>
    {
        public void Configure(EntityTypeBuilder<DoctorReview> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Comment)
                .HasMaxLength(1000);

            builder.HasIndex(r => r.AppointmentId)
                .IsUnique();

            builder.ToTable(t => t.HasCheckConstraint(
                "CK_DoctorReviews_Rating",
                "[Rating] >= 1 AND [Rating] <= 5"));

            builder.HasOne(r => r.Appointment)
                .WithMany()
                .HasForeignKey(r => r.AppointmentId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}