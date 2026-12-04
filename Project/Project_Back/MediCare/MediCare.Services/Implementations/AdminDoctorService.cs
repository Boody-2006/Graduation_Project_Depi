using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Manages Admin approval, rejection, profile editing, specialization changes, and activation of doctor accounts.
    /// </summary>
    public class AdminDoctorService : IAdminDoctorService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminDoctorService> _logger;

        /// <summary>Initializes a new instance of <see cref="AdminDoctorService"/>.</summary>
        public AdminDoctorService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            ILogger<AdminDoctorService> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<AdminDoctorsListViewModel> GetDoctorsForApprovalAsync(CancellationToken cancellationToken = default)
        {
            var doctors = await _unitOfWork.Doctors.GetAllAsync(cancellationToken);
            var specializations = await _unitOfWork.Specializations.GetAllAsync(cancellationToken);
            var specMap = specializations.ToDictionary(s => s.Id, s => s.Name);

            var items = new List<DoctorApprovalItemViewModel>();
            foreach (var doc in doctors)
            {
                var user = await _userManager.FindByIdAsync(doc.Id);
                items.Add(new DoctorApprovalItemViewModel
                {
                    DoctorId = doc.Id,
                    FullName = user != null ? $"Dr. {user.FirstName} {user.LastName}".Trim() : "Unknown Doctor",
                    Email = user?.Email ?? string.Empty,
                    PhoneNumber = user?.PhoneNumber,
                    SpecializationName = specMap.TryGetValue(doc.SpecializationId, out var specName) ? specName : "General",
                    City = doc.City,
                    ConsultationFee = doc.ConsultationFee,
                    ApprovalStatus = doc.ApprovalStatus,
                    RejectionReason = doc.RejectionReason,
                    CreatedAt = user?.CreatedAt ?? DateTime.UtcNow
                });
            }

            return new AdminDoctorsListViewModel
            {
                PendingDoctors = items.Where(d => d.ApprovalStatus == "Pending").OrderByDescending(d => d.CreatedAt).ToList(),
                ApprovedDoctors = items.Where(d => d.ApprovalStatus == "Approved").OrderBy(d => d.FullName).ToList(),
                RejectedDoctors = items.Where(d => d.ApprovalStatus == "Rejected").OrderByDescending(d => d.CreatedAt).ToList()
            };
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> ApproveDoctorAsync(string doctorId, CancellationToken cancellationToken = default)
        {
            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId, cancellationToken);
            if (doctor == null)
            {
                _logger.LogWarning("Admin doctor approval failed: DoctorId {DoctorId} not found.", doctorId);
                return (false, "Doctor account not found.");
            }

            doctor.ApprovalStatus = "Approved";
            doctor.RejectionReason = null;

            await _unitOfWork.Doctors.UpdateAsync(doctor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var user = await _userManager.FindByIdAsync(doctorId);
            var name = user != null ? $"Dr. {user.FirstName} {user.LastName}" : "Doctor";
            _logger.LogInformation("Admin approved doctor {DoctorName} (DoctorId: {DoctorId}).", name, doctorId);
            return (true, $"{name} has been approved and can now log in.");
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> RejectDoctorAsync(string doctorId, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Please provide a reason for rejecting this doctor.");

            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId, cancellationToken);
            if (doctor == null)
            {
                _logger.LogWarning("Admin doctor rejection failed: DoctorId {DoctorId} not found.", doctorId);
                return (false, "Doctor account not found.");
            }

            doctor.ApprovalStatus = "Rejected";
            doctor.RejectionReason = reason.Trim();

            await _unitOfWork.Doctors.UpdateAsync(doctor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var user = await _userManager.FindByIdAsync(doctorId);
            var name = user != null ? $"Dr. {user.FirstName} {user.LastName}" : "Doctor";
            _logger.LogInformation("Admin rejected doctor {DoctorName} (DoctorId: {DoctorId}). Reason: {Reason}", name, doctorId, doctor.RejectionReason);
            return (true, $"{name} has been rejected.");
        }

        /// <inheritdoc />
        public async Task<AdminManageDoctorsViewModel> GetAllDoctorsAsync(
            string? searchTerm = null,
            string statusFilter = "all",
            int? specializationId = null,
            CancellationToken cancellationToken = default)
        {
            var doctors = await _unitOfWork.Doctors.GetAllAsync(cancellationToken);
            var specializations = (await _unitOfWork.Specializations.GetAllAsync(cancellationToken))
                .OrderBy(s => s.Name)
                .ToList();
            var specMap = specializations.ToDictionary(s => s.Id, s => s.Name);

            var items = new List<AdminDoctorListItemViewModel>();
            foreach (var doc in doctors)
            {
                var user = await _userManager.FindByIdAsync(doc.Id);
                if (user == null)
                    continue;

                items.Add(new AdminDoctorListItemViewModel
                {
                    DoctorId = doc.Id,
                    FullName = $"Dr. {user.FirstName} {user.LastName}".Trim(),
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    SpecializationId = doc.SpecializationId,
                    SpecializationName = specMap.TryGetValue(doc.SpecializationId, out var specName) ? specName : "General",
                    City = doc.City,
                    ConsultationFee = doc.ConsultationFee,
                    ApprovalStatus = doc.ApprovalStatus,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }

            IEnumerable<AdminDoctorListItemViewModel> query = items;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(d =>
                    d.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    d.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    d.City.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (specializationId.HasValue && specializationId.Value > 0)
            {
                query = query.Where(d => d.SpecializationId == specializationId.Value);
            }

            query = statusFilter?.ToLowerInvariant() switch
            {
                "active" => query.Where(d => d.IsActive && d.ApprovalStatus == "Approved"),
                "inactive" => query.Where(d => !d.IsActive),
                "pending" => query.Where(d => d.ApprovalStatus == "Pending"),
                "rejected" => query.Where(d => d.ApprovalStatus == "Rejected"),
                _ => query
            };

            return new AdminManageDoctorsViewModel
            {
                Doctors = query.OrderBy(d => d.FullName).ToList(),
                Specializations = specializations,
                SearchTerm = searchTerm,
                StatusFilter = statusFilter ?? "all",
                SpecializationId = specializationId
            };
        }

        /// <inheritdoc />
        public async Task<AdminEditDoctorViewModel?> GetDoctorForEditAsync(string doctorId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return null;

            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId, cancellationToken);
            if (doctor == null)
                return null;

            var user = await _userManager.FindByIdAsync(doctorId);
            if (user == null)
                return null;

            var specializations = (await _unitOfWork.Specializations.GetAllAsync(cancellationToken))
                .OrderBy(s => s.Name)
                .ToList();

            return new AdminEditDoctorViewModel
            {
                DoctorId = doctor.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                SpecializationId = doctor.SpecializationId,
                City = doctor.City,
                Address = doctor.Address,
                ConsultationFee = doctor.ConsultationFee,
                ApprovalStatus = doctor.ApprovalStatus,
                IsActive = user.IsActive,
                Specializations = specializations
            };
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> UpdateDoctorAsync(AdminEditDoctorViewModel model, CancellationToken cancellationToken = default)
        {
            var doctor = await _unitOfWork.Doctors.GetByIdAsync(model.DoctorId, cancellationToken);
            var user = await _userManager.FindByIdAsync(model.DoctorId);
            if (doctor == null || user == null)
                return (false, "Doctor account not found.");

            var specialization = await _unitOfWork.Specializations.GetByIdAsync(model.SpecializationId, cancellationToken);
            if (specialization == null)
                return (false, "Selected specialization does not exist.");

            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();
            user.PhoneNumber = model.PhoneNumber?.Trim();

            var userResult = await _userManager.UpdateAsync(user);
            if (!userResult.Succeeded)
            {
                var errors = string.Join(", ", userResult.Errors.Select(e => e.Description));
                _logger.LogWarning("Admin failed to update doctor user {DoctorId}: {Errors}", model.DoctorId, errors);
                return (false, $"Failed to update doctor account: {errors}");
            }

            doctor.SpecializationId = model.SpecializationId;
            doctor.City = model.City.Trim();
            doctor.Address = model.Address?.Trim();
            doctor.ConsultationFee = model.ConsultationFee;

            await _unitOfWork.Doctors.UpdateAsync(doctor);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Admin updated doctor profile for Dr. {FirstName} {LastName} (DoctorId: {DoctorId}, SpecializationId: {SpecId}).",
                user.FirstName, user.LastName, doctor.Id, doctor.SpecializationId);

            return (true, $"Dr. {user.FirstName} {user.LastName}'s profile has been updated.");
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> ToggleDoctorActiveAsync(string doctorId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return (false, "Invalid doctor identifier.");

            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId, cancellationToken);
            var user = await _userManager.FindByIdAsync(doctorId);
            if (doctor == null || user == null)
                return (false, "Doctor account not found.");

            user.IsActive = !user.IsActive;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogError("Failed to toggle IsActive for DoctorId {DoctorId}: {Errors}", doctorId, errors);
                return (false, "Failed to update doctor account status.");
            }

            if (!user.IsActive)
            {
                // Invalidate active auth cookies so a deactivated doctor is signed out.
                await _userManager.UpdateSecurityStampAsync(user);
            }

            var statusLabel = user.IsActive ? "activated" : "deactivated";
            _logger.LogInformation("Admin {Status} doctor Dr. {FirstName} {LastName} (DoctorId: {DoctorId}).",
                statusLabel, user.FirstName, user.LastName, doctorId);

            return (true, $"Dr. {user.FirstName} {user.LastName} has been {statusLabel}.");
        }
    }
}
