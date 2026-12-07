using MediCare.Data.Entities;

namespace MediCare.Data.Repositories.Interfaces
{
    public interface IDoctorRepository : IGenericRepository<Doctor>
    {
        Task<IReadOnlyList<Doctor>> GetApprovedAsync(CancellationToken cancellationToken = default);

        /// <summary>Returns all doctors with user and specialization details for administrator tools.</summary>
        Task<IReadOnlyList<Doctor>> GetAllForAdminAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Doctor>> SearchAsync(
            string? name = null,
            int? specializationId = null,
            string? city = null,
            bool? isAvailable = null,
            DayOfWeek? availableDay = null,
            TimeSpan? availableAt = null,
            CancellationToken cancellationToken = default);
    }
}
