using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    /// <summary>
    /// Admin controller for approving or rejecting pending doctor registrations.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminDoctorService _adminDoctorService;
        private readonly IReportsService _reportsService;
        private readonly IAppointmentService _appointmentService;

        /// <summary>Creates the admin controller with doctor, report, and appointment business services.</summary>
        public AdminController(IAdminDoctorService adminDoctorService, IReportsService reportsService, IAppointmentService appointmentService)
        {
            _adminDoctorService = adminDoctorService;
            _reportsService = reportsService;
            _appointmentService = appointmentService;
        }

        /// <summary>Displays database-backed admin analytics for the selected date range.</summary>
        [HttpGet]
        public async Task<IActionResult> Reports(DateTime? from, DateTime? through, CancellationToken cancellationToken)
        {
            if (from.HasValue && through.HasValue && from > through) ModelState.AddModelError(string.Empty, "Start date must be before end date.");
            var model = await _reportsService.GetReportsAsync(from, through, cancellationToken);
            return View(model);
        }

        /// <summary>Displays all appointments and applies the selected filters.</summary>
        [HttpGet]
        public async Task<IActionResult> Appointments(string? doctorId, string? status, DateTime? from, DateTime? through, CancellationToken cancellationToken)
        {
            if (from.HasValue && through.HasValue && from > through) ModelState.AddModelError(string.Empty, "Start date must be before end date.");
            var model = await _reportsService.GetAppointmentsAsync(doctorId, status, from, through, cancellationToken);
            return View(model);
        }

        /// <summary>Changes appointment status using AppointmentService's established business rules.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeAppointmentStatus(int id, string status, string? reason, string? doctorId, string? currentStatus, DateTime? from, DateTime? through)
        {
            var result = await _appointmentService.ChangeStatusByAdminAsync(id, status, reason);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "Appointment status updated." : string.Join(" ", result.Errors);
            return RedirectToAction(nameof(Appointments), new { doctorId, status = currentStatus, from, through });
        }

        /// <summary>
        /// Lists Pending, Approved, and Rejected doctor accounts.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> PendingDoctors(CancellationToken cancellationToken)
        {
            var model = await _adminDoctorService.GetDoctorsForApprovalAsync(cancellationToken);
            return View(model);
        }

        /// <summary>
        /// Approves a pending or previously rejected doctor account so they can sign in.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDoctor(string id, CancellationToken cancellationToken)
        {
            var result = await _adminDoctorService.ApproveDoctorAsync(id, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }

        /// <summary>
        /// Rejects a pending doctor account with a mandatory reason.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDoctor(string id, string reason, CancellationToken cancellationToken)
        {
            var result = await _adminDoctorService.RejectDoctorAsync(id, reason, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }
    }
}
