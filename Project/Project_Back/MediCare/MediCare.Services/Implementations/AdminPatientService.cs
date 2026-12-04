using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Manages patient listing, search, and account blocking/unblocking via <see cref="ApplicationUser.IsActive"/>.
    /// </summary>
    public class AdminPatientService : IAdminPatientService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminPatientService> _logger;

        /// <summary>Initializes a new instance of <see cref="AdminPatientService"/>.</summary>
        public AdminPatientService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            ILogger<AdminPatientService> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<AdminManagePatientsViewModel> GetPatientsAsync(
            string? searchTerm = null,
            string statusFilter = "all",
            CancellationToken cancellationToken = default)
        {
            var patients = await _unitOfWork.Patients.GetAllAsync(cancellationToken);
            var appointments = await _unitOfWork.Appointments.GetAllAsync(cancellationToken);
            var appointmentCounts = appointments
                .GroupBy(a => a.PatientId)
                .ToDictionary(g => g.Key, g => g.Count());

            var items = new List<AdminPatientListItemViewModel>();
            foreach (var patient in patients)
            {
                var user = await _userManager.FindByIdAsync(patient.Id);
                if (user == null)
                    continue;

                items.Add(new AdminPatientListItemViewModel
                {
                    PatientId = patient.Id,
                    FullName = $"{user.FirstName} {user.LastName}".Trim(),
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    Gender = user.Gender,
                    DateOfBirth = patient.DateOfBirth,
                    Age = patient.Age,
                    BloodType = patient.BloodType,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    TotalAppointments = appointmentCounts.TryGetValue(patient.Id, out var count) ? count : 0
                });
            }

            IEnumerable<AdminPatientListItemViewModel> query = items;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(p =>
                    p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (p.PhoneNumber != null && p.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            query = statusFilter?.ToLowerInvariant() switch
            {
                "active" => query.Where(p => p.IsActive),
                "blocked" => query.Where(p => !p.IsActive),
                _ => query
            };

            return new AdminManagePatientsViewModel
            {
                Patients = query.OrderByDescending(p => p.CreatedAt).ToList(),
                SearchTerm = searchTerm,
                StatusFilter = statusFilter ?? "all"
            };
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> TogglePatientActiveAsync(string patientId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(patientId))
                return (false, "Invalid patient identifier.");

            var patient = await _unitOfWork.Patients.GetByIdAsync(patientId, cancellationToken);
            var user = await _userManager.FindByIdAsync(patientId);
            if (patient == null || user == null)
                return (false, "Patient account not found.");

            user.IsActive = !user.IsActive;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogError("Failed to toggle IsActive for PatientId {PatientId}: {Errors}", patientId, errors);
                return (false, "Failed to update patient access status.");
            }

            if (!user.IsActive)
            {
                // Invalidate any active session cookies so the blocked patient is signed out immediately.
                await _userManager.UpdateSecurityStampAsync(user);
            }

            var action = user.IsActive ? "unblocked" : "blocked";
            _logger.LogInformation("Admin {Action} patient {FullName} ({Email}, PatientId: {PatientId}).",
                action, $"{user.FirstName} {user.LastName}".Trim(), user.Email, patientId);

            return (true, $"{user.FirstName} {user.LastName} has been {action}.");
        }
    }
}
