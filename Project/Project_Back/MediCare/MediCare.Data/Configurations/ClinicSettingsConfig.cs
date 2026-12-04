using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediCare.Data.Entities;

namespace MediCare.Data.Configurations
{
    /// <summary>Rules for ClinicSettings. The table always has one row (Id = 1).</summary>
    public class ClinicSettingsConfig : IEntityTypeConfiguration<ClinicSettings>
    {
        public void Configure(EntityTypeBuilder<ClinicSettings> builder)
        {
            builder.HasKey(c => c.Id);
            builder.Property(c => c.ClinicName).IsRequired().HasMaxLength(150);
            builder.Property(c => c.PhoneNumber).HasMaxLength(30);
            builder.Property(c => c.Address).HasMaxLength(300);

            builder.HasData(new ClinicSettings
            {
                Id = 1,
                ClinicName = "MediCare Clinic",
                PhoneNumber = "",
                Address = "",
                DefaultSlotMinutes = 30,
                CancellationWindowHours = 24
            });
        }
    }
}