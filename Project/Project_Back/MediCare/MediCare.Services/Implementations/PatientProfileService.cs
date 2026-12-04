
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class PatientProfileService : IPatientProfileService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PatientProfileService> _logger;

        public PatientProfileService(
            IUnitOfWork unitOfWork,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<PatientProfileService> logger)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<PatientProfileVM?> GetProfileAsync(
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var patient = await _unitOfWork.Patients
                .GetByIdAsync(userId);

            if (patient == null)
                return null;

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
                return null;

            return new PatientProfileVM
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                DateOfBirth = patient.DateOfBirth,
                BloodType = patient.BloodType,
                MedicalHistory = patient.MedicalHistory,
                Allergies = patient.Allergies
            };
        }

        public async Task<(bool Succeeded, string ErrorMessage)>
            UpdateProfileAsync(
                string userId,
                PatientProfileVM model)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User is not authenticated.");

            if (model == null)
                return (false, "Invalid profile information.");

            model.FirstName = model.FirstName?.Trim() ?? string.Empty;
            model.LastName = model.LastName?.Trim() ?? string.Empty;
            model.PhoneNumber = model.PhoneNumber?.Trim();
            model.Gender = model.Gender?.Trim();
            model.BloodType = model.BloodType?.Trim();
            model.MedicalHistory = model.MedicalHistory?.Trim();
            model.Allergies = model.Allergies?.Trim();

            var validationResults = new List<ValidationResult>();

            var validationContext = new ValidationContext(model);

            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true);

            if (!isValid)
            {
                var errors = validationResults
                    .Select(result => result.ErrorMessage)
                    .Where(message => !string.IsNullOrWhiteSpace(message));

                return (false, string.Join(" ", errors));
            }

            if (string.IsNullOrWhiteSpace(model.FirstName) ||
                string.IsNullOrWhiteSpace(model.LastName))
            {
                return (false, "First name and last name are required.");
            }

            if (model.Gender?.Length > 30)
            {
                return (false, "Gender must not exceed 30 characters.");
            }

            if (!string.IsNullOrWhiteSpace(model.Gender) &&
                model.Gender != "Male" &&
                model.Gender != "Female")
            {
                return (false, "Please select a valid gender.");
            }

            var allowedBloodTypes = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
            {
                "A+", "A-",
                "B+", "B-",
                "AB+", "AB-",
                "O+", "O-"
            };

            if (!string.IsNullOrWhiteSpace(model.BloodType) &&
                !allowedBloodTypes.Contains(model.BloodType))
            {
                return (false, "Please select a valid blood type.");
            }

            var today = DateOnly.FromDateTime(DateTime.Today);

            if (model.DateOfBirth == default ||
                model.DateOfBirth > today ||
                model.DateOfBirth < today.AddYears(-120))
            {
                return (false, "Please enter a valid date of birth.");
            }

            try
            {
                var strategy = _context.Database.CreateExecutionStrategy();

                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction =
                        await _context.Database.BeginTransactionAsync();

                    var patient = await _unitOfWork.Patients
                        .GetByIdAsync(userId);

                    if (patient == null)
                    {
                        return (
                            Succeeded: false,
                            ErrorMessage: "Patient profile not found."
                        );
                    }

                    var user = await _userManager.FindByIdAsync(userId);

                    if (user == null)
                    {
                        return (
                            Succeeded: false,
                            ErrorMessage: "User account not found."
                        );
                    }

                    user.FirstName = model.FirstName;
                    user.LastName = model.LastName;
                    user.PhoneNumber =
                        string.IsNullOrWhiteSpace(model.PhoneNumber)
                            ? null
                            : model.PhoneNumber;
                    user.Gender =
                        string.IsNullOrWhiteSpace(model.Gender)
                            ? null
                            : model.Gender;

                    patient.DateOfBirth = model.DateOfBirth;

                    patient.BloodType =
                        string.IsNullOrWhiteSpace(model.BloodType)
                            ? null
                            : model.BloodType;

                    patient.MedicalHistory =
                        string.IsNullOrWhiteSpace(model.MedicalHistory)
                            ? null
                            : model.MedicalHistory;

                    patient.Allergies =
                        string.IsNullOrWhiteSpace(model.Allergies)
                            ? null
                            : model.Allergies;

                    var updateResult = await _userManager
                        .UpdateAsync(user);

                    if (!updateResult.Succeeded)
                    {
                        var errors = string.Join(
                            " ",
                            updateResult.Errors.Select(
                                error => error.Description));

                        return (
                            Succeeded: false,
                            ErrorMessage: errors
                        );
                    }

                    await _unitOfWork.Patients.UpdateAsync(patient);

                    await _unitOfWork.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return (
                        Succeeded: true,
                        ErrorMessage: string.Empty
                    );
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to update patient profile for user {UserId}.",
                    userId);

                return (
                    false,
                    "An error occurred while saving your profile. Please try again."
                );
            }
        }
    }
}
