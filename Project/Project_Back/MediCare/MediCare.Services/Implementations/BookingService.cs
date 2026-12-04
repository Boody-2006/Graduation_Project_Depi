using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Adapts the patient booking screen to the shared appointment engine and its business rules.
    /// </summary>
    public class BookingService : IBookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;
        private readonly IAppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingService(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUserService,
            IAppointmentService appointmentService,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        public async Task<BookingPageViewModel> GetBookingPageAsync(string? preselectedDoctorId, CancellationToken cancellationToken = default)
        {
            var approvedDoctors = await _unitOfWork.Doctors.GetApprovedAsync(cancellationToken);

            var doctorOptions = approvedDoctors
                .Select(d => new BookingDoctorOptionViewModel
                {
                    DoctorId = d.Id,
                    FullName = d.User != null ? $"Dr. {d.User.FirstName} {d.User.LastName}".Trim() : "Doctor",
                    SpecializationName = d.Specialization?.Name ?? "General",
                    City = d.City,
                    ConsultationFee = d.ConsultationFee
                })
                .OrderBy(d => d.FullName)
                .ToList();

            var selectedId = !string.IsNullOrWhiteSpace(preselectedDoctorId) && doctorOptions.Any(d => d.DoctorId == preselectedDoctorId)
                ? preselectedDoctorId
                : doctorOptions.FirstOrDefault()?.DoctorId;

            return new BookingPageViewModel
            {
                SelectedDoctorId = selectedId,
                Doctors = doctorOptions,
                BookingForm = new BookAppointmentViewModel
                {
                    DoctorId = selectedId ?? string.Empty,
                    AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
                }
            };
        }

        public async Task<List<CalendarSlotEventViewModel>> GetAvailableSlotsAsync(
            string doctorId,
            DateOnly startDate,
            DateOnly endDate,
            CancellationToken cancellationToken = default)
        {
            var result = new List<CalendarSlotEventViewModel>();
            if (string.IsNullOrWhiteSpace(doctorId))
                return result;

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var slots = await _appointmentService.GetAvailableSlotsAsync(
                    doctorId,
                    date.ToDateTime(TimeOnly.MinValue));
                foreach (var slot in slots)
                {
                    var slotStart = slot.Start;
                    var slotEnd = slot.End;
                    result.Add(new CalendarSlotEventViewModel
                    {
                        Id = $"{date:yyyy-MM-dd}_{slotStart:HH:mm}",
                        Title = $"{slotStart:HH:mm} Available",
                        Start = slotStart.ToString("yyyy-MM-ddTHH:mm:ss"),
                        End = slotEnd.ToString("yyyy-MM-ddTHH:mm:ss"),
                        IsAvailable = true,
                        BackgroundColor = "#e5eff6",
                        BorderColor = "#1d5f8a",
                        TextColor = "#14283c"
                    });
                }
            }

            return result;
        }

        public async Task<(bool Success, string Message)> BookAppointmentAsync(
            BookAppointmentViewModel model,
            CancellationToken cancellationToken = default)
        {
            var patientId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(patientId))
                return (false, "You must be logged in as a patient to book an appointment.");

            var result = await _appointmentService.BookAppointmentAsync(patientId, new BookAppointmentVM
            {
                DoctorId = model.DoctorId,
                AppointmentDate = model.AppointmentDate.ToDateTime(TimeOnly.MinValue),
                StartTime = model.StartTime,
                Type = model.Type,
                Notes = model.Notes
            });

            return result.Succeeded
                ? (true, $"Appointment requested for {model.AppointmentDate:dd MMM yyyy} at {model.StartTime:HH:mm}.")
                : (false, string.Join(" ", result.Errors));
        }

        public async Task<List<PatientAppointmentItemViewModel>> GetMyAppointmentsAsync(CancellationToken cancellationToken = default)
        {
            var patientId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(patientId))
                return new List<PatientAppointmentItemViewModel>();

            // Ownership filter: only return appointments belonging to the logged-in patient.
            var appointments = await _unitOfWork.Appointments.FindAsync(a => a.PatientId == patientId, cancellationToken);
            var doctors = (await _unitOfWork.Doctors.GetAllAsync(cancellationToken)).ToDictionary(d => d.Id);
            var specs = (await _unitOfWork.Specializations.GetAllAsync(cancellationToken)).ToDictionary(s => s.Id, s => s.Name);

            var doctorNames = new Dictionary<string, string>();
            foreach (var docId in appointments.Select(a => a.DoctorId).Distinct())
            {
                var user = await _userManager.FindByIdAsync(docId);
                doctorNames[docId] = user != null ? $"Dr. {user.FirstName} {user.LastName}".Trim() : "Doctor";
            }

            return appointments
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a =>
                {
                    doctors.TryGetValue(a.DoctorId, out var doc);
                    var specName = doc != null && specs.TryGetValue(doc.SpecializationId, out var sName) ? sName : "General";

                    return new PatientAppointmentItemViewModel
                    {
                        Id = a.Id,
                        DoctorId = a.DoctorId,
                        DoctorName = doctorNames.TryGetValue(a.DoctorId, out var dName) ? dName : "Doctor",
                        SpecializationName = specName,
                        AppointmentDate = a.AppointmentDate,
                        StartTime = a.StartTime,
                        Type = a.Type,
                        Status = a.Status.ToLowerInvariant(),
                        Fee = a.Fee,
                        PaymentStatus = a.PaymentStatus,
                        Notes = a.Notes,
                        CancelReason = a.CancelReason,
                        CancelledBy = a.CancelledBy
                    };
                }).ToList();
        }

        public async Task<(bool Success, string Message)> CancelAppointmentAsync(
            int appointmentId,
            string? reason,
            CancellationToken cancellationToken = default)
        {
            var patientId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(patientId))
                return (false, "Unauthorized.");

            var result = await _appointmentService.CancelAsync(appointmentId, patientId, reason);
            return result.Succeeded
                ? (true, "Appointment cancelled successfully.")
                : (false, string.Join(" ", result.Errors));
        }

        public async Task<(bool Success, string Message)> RescheduleAppointmentAsync(
            int appointmentId,
            DateOnly newDate,
            TimeOnly newTime,
            CancellationToken cancellationToken = default)
        {
            var patientId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(patientId))
                return (false, "Unauthorized.");

            var result = await _appointmentService.RescheduleAsync(
                appointmentId,
                patientId,
                newDate.ToDateTime(TimeOnly.MinValue),
                newTime);
            return result.Succeeded
                ? (true, $"Appointment rescheduled to {newDate:dd MMM yyyy} at {newTime:HH:mm}.")
                : (false, string.Join(" ", result.Errors));
        }
    }
}
