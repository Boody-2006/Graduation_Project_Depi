using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class NotificationPreferenceConfig : IEntityTypeConfiguration<NotificationPreference>
    {
        public void Configure(EntityTypeBuilder<NotificationPreference> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.NotificationType)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(p => new { p.UserId, p.NotificationType })
                .IsUnique();

            builder.HasOne(p => p.User)
                .WithMany(u => u.NotificationPreferences)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}