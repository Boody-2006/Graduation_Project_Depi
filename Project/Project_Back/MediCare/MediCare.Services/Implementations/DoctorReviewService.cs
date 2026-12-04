
using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class DoctorReviewService : IDoctorReviewService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DoctorReviewService> _logger;

        public DoctorReviewService(
            ApplicationDbContext context,
            ILogger<DoctorReviewService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<(bool Succeeded, string ErrorMessage)> AddReviewAsync(
            string patientId,
            AddDoctorReviewVM model)
        {
            if (string.IsNullOrWhiteSpace(patientId))
                return (false, "You must be logged in.");

            if (model == null || model.AppointmentId <= 0)
                return (false, "Invalid appointment.");

            if (model.Rating < 1 || model.Rating > 5)
                return (false, "Rating must be between 1 and 5.");

            var comment = model.Comment?.Trim();

            if (comment?.Length > 1000)
                return (false, "Comment cannot exceed 1000 characters.");

            var appointment = await _context.Appointments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == model.AppointmentId);

            if (appointment == null ||
                appointment.PatientId != patientId)
            {
                return (false, "Appointment not found.");
            }

            if (!string.Equals(
                    appointment.Status,
                    "Done",
                    StringComparison.OrdinalIgnoreCase))
            {
                return (false,
                    "You can only review completed appointments.");
            }

            var alreadyReviewed = await _context.DoctorReviews
                .AsNoTracking()
                .AnyAsync(r => r.AppointmentId == appointment.Id);

            if (alreadyReviewed)
                return (false, "This appointment has already been reviewed.");

            var strategy = _context.Database.CreateExecutionStrategy();

            try
            {
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction =
                        await _context.Database.BeginTransactionAsync();

                    var reviewExists = await _context.DoctorReviews
                        .AnyAsync(r => r.AppointmentId == appointment.Id);

                    if (reviewExists)
                        return (false, "This appointment has already been reviewed.");

                    var review = new DoctorReview
                    {
                        AppointmentId = appointment.Id,
                        Rating = model.Rating,
                        Comment = string.IsNullOrWhiteSpace(comment)
                            ? null
                            : comment,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.DoctorReviews.Add(review);

                    await _context.SaveChangesAsync();

                    var ratings = await _context.DoctorReviews
                        .AsNoTracking()
                        .Where(r => r.Appointment.DoctorId == appointment.DoctorId)
                        .Select(r => (double)r.Rating)
                        .ToListAsync();

                    var doctor = await _context.Doctors
                        .FirstOrDefaultAsync(d => d.Id == appointment.DoctorId);

                    if (doctor != null)
                    {
                        doctor.AverageRating = ratings.Count == 0
                            ? null
                            : ratings.Average();

                        await _context.SaveChangesAsync();
                    }

                    await transaction.CommitAsync();

                    return (true, string.Empty);
                });
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Unable to save review for appointment {AppointmentId}.",
                    model.AppointmentId);

                return (false,
                    "The review could not be saved. It may already exist.");
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Error adding review for appointment {AppointmentId}.",
                    model.AppointmentId);

                return (false,
                    "An error occurred while saving your review.");
            }
        }

        public async Task<List<DoctorReviewVM>> GetDoctorReviewsAsync(
            string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return new List<DoctorReviewVM>();

            return await _context.DoctorReviews
                .AsNoTracking()
                .Where(r => r.Appointment.DoctorId == doctorId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new DoctorReviewVM
                {
                    Id = r.Id,
                    AppointmentId = r.AppointmentId,
                    PatientName =
                        r.Appointment.Patient.User.FirstName + " " +
                        r.Appointment.Patient.User.LastName,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<DoctorRatingSummaryVM> GetDoctorRatingSummaryAsync(
            string doctorId)
        {
            var summary = new DoctorRatingSummaryVM
            {
                DoctorId = doctorId ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(doctorId))
                return summary;

            var ratings = await _context.DoctorReviews
                .AsNoTracking()
                .Where(r => r.Appointment.DoctorId == doctorId)
                .Select(r => r.Rating)
                .ToListAsync();

            summary.ReviewsCount = ratings.Count;

            summary.AverageRating = ratings.Count == 0
                ? 0
                : ratings.Average();

            return summary;
        }

        public async Task<bool> CanPatientReviewAsync(
            string patientId,
            int appointmentId)
        {
            if (string.IsNullOrWhiteSpace(patientId) ||
                appointmentId <= 0)
            {
                return false;
            }

            var appointment = await _context.Appointments
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == appointmentId &&
                    a.PatientId == patientId);

            if (appointment == null ||
                !string.Equals(
                    appointment.Status,
                    "Done",
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return !await _context.DoctorReviews
                .AsNoTracking()
                .AnyAsync(r => r.AppointmentId == appointmentId);
        }
    }
}
