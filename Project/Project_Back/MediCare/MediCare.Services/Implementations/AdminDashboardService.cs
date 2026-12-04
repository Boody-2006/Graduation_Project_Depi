using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Aggregates dashboard counters, lightweight clinic analytics, and pending approvals for the Admin Home view.
    /// </summary>
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IClinicSettingsService _clinicSettingsService;
        private readonly ILogger<AdminDashboardService> _logger;

        /// <summary>Initializes a new instance of <see cref="AdminDashboardService"/>.</summary>
        public AdminDashboardService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            IClinicSettingsService clinicSettingsService,
            ILogger<AdminDashboardService> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _clinicSettingsService = clinicSettingsService;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<AdminDashboardViewModel> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
        {
            var patients = await _unitOfWork.Patients.GetAllAsync(cancellationToken);
            var doctors = await _unitOfWork.Doctors.GetAllAsync(cancellationToken);
            var specializations = await _unitOfWork.Specializations.GetAllAsync(cancellationToken);
            var appointments = await _unitOfWork.Appointments.GetAllAsync(cancellationToken);

            var specMap = specializations.ToDictionary(s => s.Id, s => s.Name);
            var doctorFeeMap = doctors.ToDictionary(d => d.Id, d => d.ConsultationFee);
            var today = DateTime.Today;

            int activePatients = 0;
            int blockedPatients = 0;
            foreach (var patient in patients)
            {
                var user = await _userManager.FindByIdAsync(patient.Id);
                if (user == null || user.IsActive)
                    activePatients++;
                else
                    blockedPatients++;
            }

            int inactiveDoctors = 0;
            var pendingList = new List<DoctorApprovalItemViewModel>();
            foreach (var doc in doctors)
            {
                var user = await _userManager.FindByIdAsync(doc.Id);
                if (user != null && !user.IsActive)
                    inactiveDoctors++;

                if (string.Equals(doc.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    pendingList.Add(new DoctorApprovalItemViewModel
                    {
                        DoctorId = doc.Id,
                        FullName = user != null ? $"Dr. {user.FirstName} {user.LastName}".Trim() : "Unknown Doctor",
                        Email = user?.Email ?? string.Empty,
                        PhoneNumber = user?.PhoneNumber,
                        SpecializationName = specMap.TryGetValue(doc.SpecializationId, out var specName) ? specName : "General",
                        City = doc.City,
                        ConsultationFee = doc.ConsultationFee,
                        ApprovalStatus = doc.ApprovalStatus,
                        CreatedAt = user?.CreatedAt ?? DateTime.UtcNow
                    });
                }
            }

            var todaysAppointments = appointments.Count(a =>
                a.AppointmentDate.Date == today &&
                !string.Equals(a.Status, AppointmentStatus.Cancelled, StringComparison.OrdinalIgnoreCase));

            var pendingAppointments = appointments.Count(a => string.Equals(a.Status, AppointmentStatus.Pending, StringComparison.OrdinalIgnoreCase));
            var confirmedAppointments = appointments.Count(a => string.Equals(a.Status, AppointmentStatus.Confirmed, StringComparison.OrdinalIgnoreCase));
            var completedAppointments = appointments.Count(a => string.Equals(a.Status, AppointmentStatus.Done, StringComparison.OrdinalIgnoreCase));
            var cancelledAppointments = appointments.Count(a => string.Equals(a.Status, AppointmentStatus.Cancelled, StringComparison.OrdinalIgnoreCase));

            var estimatedRevenue = appointments
                .Where(a => string.Equals(a.Status, AppointmentStatus.Done, StringComparison.OrdinalIgnoreCase))
                .Sum(a => doctorFeeMap.TryGetValue(a.DoctorId, out var fee) ? fee : 0m);

            var doctorCountsBySpec = doctors
                .GroupBy(d => d.SpecializationId)
                .ToDictionary(g => g.Key, g => g.Count());

            var totalDocs = doctors.Count;
            var specBreakdown = specializations
                .Select(s =>
                {
                    var count = doctorCountsBySpec.TryGetValue(s.Id, out var c) ? c : 0;
                    return new SpecializationBreakdownItem
                    {
                        Name = s.Name,
                        DoctorCount = count,
                        Percentage = totalDocs > 0 ? (int)Math.Round(count * 100.0 / totalDocs) : 0
                    };
                })
                .OrderByDescending(x => x.DoctorCount)
                .ThenBy(x => x.Name)
                .Take(6)
                .ToList();

            var settings = await _clinicSettingsService.GetSettingsAsync(cancellationToken);

            _logger.LogDebug("Admin dashboard summary loaded: {Patients} patients, {Doctors} doctors, {Today} today's appointments.",
                patients.Count, doctors.Count, todaysAppointments);

            return new AdminDashboardViewModel
            {
                TotalPatients = patients.Count,
                ActivePatients = activePatients,
                BlockedPatients = blockedPatients,
                TotalDoctors = doctors.Count,
                ApprovedDoctors = doctors.Count(d => string.Equals(d.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)),
                PendingDoctors = pendingList.Count,
                InactiveDoctors = inactiveDoctors,
                TodaysAppointments = todaysAppointments,
                TotalSpecializations = specializations.Count,
                TotalAppointments = appointments.Count,
                PendingAppointments = pendingAppointments,
                ConfirmedAppointments = confirmedAppointments,
                CompletedAppointments = completedAppointments,
                CancelledAppointments = cancelledAppointments,
                EstimatedRevenue = estimatedRevenue,
                SpecializationBreakdown = specBreakdown,
                RecentPendingDoctors = pendingList.OrderByDescending(d => d.CreatedAt).Take(5).ToList(),
                ClinicName = settings.ClinicName,
                DefaultSlotMinutes = settings.DefaultSlotMinutes,
                CancellationWindowHours = settings.CancellationWindowHours
            };
        }
    }
}
