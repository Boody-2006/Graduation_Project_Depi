using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediCare.Data.Entities;

namespace MediCare.Data.Configurations
{
    /// <summary>Rules for NotificationPreference: one row per user and type.</summary>
    public class NotificationPreferenceConfig : IEntityTypeConfiguration<NotificationPreference>
    {
        public void Configure(EntityTypeBuilder<NotificationPreference> builder)
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.NotificationType).IsRequired().HasMaxLength(50);
            builder.HasIndex(p => new { p.UserId, p.NotificationType }).IsUnique();
        }
    }
}