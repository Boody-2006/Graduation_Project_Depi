using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Manages Admin CRUD operations for medical specializations, preventing deletion when doctors are assigned.
    /// </summary>
    public class AdminSpecializationService : IAdminSpecializationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AdminSpecializationService> _logger;

        /// <summary>Initializes a new instance of <see cref="AdminSpecializationService"/>.</summary>
        public AdminSpecializationService(IUnitOfWork unitOfWork, ILogger<AdminSpecializationService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<AdminSpecializationsViewModel> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var specs = await _unitOfWork.Specializations.GetAllAsync(cancellationToken);
            var doctors = await _unitOfWork.Doctors.GetAllAsync(cancellationToken);
            var counts = doctors.GroupBy(d => d.SpecializationId).ToDictionary(g => g.Key, g => g.Count());

            var items = specs
                .OrderBy(s => s.Name)
                .Select(s => new SpecializationItemViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    NameAr = s.NameAr,
                    Description = s.Description,
                    ImageUrl = s.ImageUrl,
                    DoctorCount = counts.TryGetValue(s.Id, out var c) ? c : 0
                })
                .ToList();

            return new AdminSpecializationsViewModel
            {
                Specializations = items
            };
        }

        /// <inheritdoc />
        public async Task<SpecializationFormViewModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var spec = await _unitOfWork.Specializations.GetByIdAsync(id, cancellationToken);
            if (spec == null)
                return null;

            return new SpecializationFormViewModel
            {
                Id = spec.Id,
                Name = spec.Name,
                NameAr = spec.NameAr,
                Description = spec.Description,
                ImageUrl = spec.ImageUrl
            };
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> CreateAsync(SpecializationFormViewModel model, CancellationToken cancellationToken = default)
        {
            var normalizedName = model.Name.Trim();
            var existing = await _unitOfWork.Specializations.GetAllAsync(cancellationToken);
            if (existing.Any(s => string.Equals(s.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
                return (false, $"A specialization named '{normalizedName}' already exists.");

            var entity = new Specialization
            {
                Name = normalizedName,
                NameAr = model.NameAr.Trim(),
                Description = model.Description.Trim(),
                ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? "/img/spec-0.jpg" : model.ImageUrl.Trim()
            };

            await _unitOfWork.Specializations.AddAsync(entity, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Admin created specialization '{Name}' (Id: {Id}).", entity.Name, entity.Id);
            return (true, $"Specialization '{entity.Name}' created successfully.");
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> UpdateAsync(SpecializationFormViewModel model, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.Specializations.GetByIdAsync(model.Id, cancellationToken);
            if (entity == null)
                return (false, "Specialization not found.");

            var normalizedName = model.Name.Trim();
            var allSpecs = await _unitOfWork.Specializations.GetAllAsync(cancellationToken);
            if (allSpecs.Any(s => s.Id != model.Id && string.Equals(s.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Another specialization named '{normalizedName}' already exists.");

            entity.Name = normalizedName;
            entity.NameAr = model.NameAr.Trim();
            entity.Description = model.Description.Trim();
            entity.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? "/img/spec-0.jpg" : model.ImageUrl.Trim();

            await _unitOfWork.Specializations.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Admin updated specialization '{Name}' (Id: {Id}).", entity.Name, entity.Id);
            return (true, $"Specialization '{entity.Name}' updated successfully.");
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.Specializations.GetByIdAsync(id, cancellationToken);
            if (entity == null)
                return (false, "Specialization not found.");

            var assignedDoctors = await _unitOfWork.Doctors.FindAsync(d => d.SpecializationId == id, cancellationToken);
            if (assignedDoctors.Any())
            {
                _logger.LogWarning(
                    "Admin blocked from deleting specialization '{Name}' (Id: {Id}) because {Count} doctor(s) use it.",
                    entity.Name, id, assignedDoctors.Count);
                return (false, $"Cannot delete '{entity.Name}' because {assignedDoctors.Count} doctor(s) are currently assigned to it.");
            }

            await _unitOfWork.Specializations.DeleteAsync(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Admin deleted specialization '{Name}' (Id: {Id}).", entity.Name, id);
            return (true, $"Specialization '{entity.Name}' deleted.");
        }
    }
}
