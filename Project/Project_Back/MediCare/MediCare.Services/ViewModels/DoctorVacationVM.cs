using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.ViewModels
{
    public class DoctorVacationVM : IValidatableObject
    {
        public int Id { get; set; }

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (StartDate == default)
            {
                yield return new ValidationResult(
                    "Start date is required.",
                    new[] { nameof(StartDate) });
            }

            if (EndDate == default)
            {
                yield return new ValidationResult(
                    "End date is required.",
                    new[] { nameof(EndDate) });
            }

            if (StartDate != default &&
                EndDate != default &&
                StartDate > EndDate)
            {
                yield return new ValidationResult(
                    "End date must be on or after start date.",
                    new[] { nameof(EndDate) });
            }
        }
    }
}