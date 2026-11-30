using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    public class DoctorScheduleVM : IValidatableObject
    {
        public int Id { get; set; }

        [EnumDataType(typeof(DayOfWeek))]
        public DayOfWeek DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        [Range(1, 120)]
        public int SlotMinutes { get; set; } = 30;

        public bool IsActive { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (StartTime < TimeSpan.Zero ||
                StartTime >= TimeSpan.FromDays(1))
            {
                yield return new ValidationResult(
                    "Please enter a valid start time.",
                    new[] { nameof(StartTime) });
            }

            if (EndTime <= TimeSpan.Zero ||
                EndTime > TimeSpan.FromDays(1))
            {
                yield return new ValidationResult(
                    "Please enter a valid end time.",
                    new[] { nameof(EndTime) });
            }

            if (StartTime >= EndTime)
            {
                yield return new ValidationResult(
                    "End time must be after start time.",
                    new[] { nameof(EndTime) });
            }
        }
    }
}