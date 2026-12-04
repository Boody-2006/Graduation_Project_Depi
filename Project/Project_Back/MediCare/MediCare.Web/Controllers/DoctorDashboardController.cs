using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Doctor")]
    public class DoctorDashboardController : Controller
    {
        private readonly IDoctorDashboardService _dashboardService;
        private readonly IAppointmentService _appointmentService;
        private readonly ICurrentUserService _currentUserService;

        public DoctorDashboardController(
            IDoctorDashboardService dashboardService,
            IAppointmentService appointmentService,
            ICurrentUserService currentUserService)
        {
            _dashboardService = dashboardService;
            _appointmentService = appointmentService;
            _currentUserService = currentUserService;
        }

        // ==========================================
        // Doctor Dashboard
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            var model = new DoctorDashboardVM
            {
                TodayAppointments = await _appointmentService
                    .GetTodayAppointmentsAsync(doctorId),

                PendingRequests = await _appointmentService
                    .GetPendingRequestsAsync(doctorId),

                UpcomingAppointments = await _dashboardService
                    .GetUpcomingAppointmentsAsync(doctorId)
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Calendar(
    DateTime? date,
    string mode = "week")
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            var selectedDate = date?.Date ?? DateTime.Today;

            mode = string.Equals(
                mode,
                "day",
                StringComparison.OrdinalIgnoreCase)
                    ? "day"
                    : "week";

            var startDate = mode == "day"
                ? selectedDate
                : selectedDate.AddDays(
                    -(((int)selectedDate.DayOfWeek + 6) % 7));

            var endDate = mode == "day"
                ? startDate
                : startDate.AddDays(6);

            var appointments = await _dashboardService
                .GetCalendarAppointmentsAsync(
                    doctorId,
                    startDate,
                    endDate);

            var model = new DoctorCalendarVM
            {
                SelectedDate = selectedDate,
                StartDate = startDate,
                EndDate = endDate,
                ViewMode = mode,
                Appointments = appointments
            };

            return View(model);
        }

        // ==========================================
        // Doctor Schedules
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Schedules()
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            var schedules = await _dashboardService
                .GetSchedulesAsync(doctorId);

            return View(schedules);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSchedule(DoctorScheduleVM model)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid schedule information.";

                return RedirectToAction(nameof(Schedules));
            }

            var result = await _dashboardService
                .AddScheduleAsync(doctorId, model);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Schedule added successfully."
                    : "Unable to add schedule. Check the working hours and overlapping schedules.";

            return RedirectToAction(nameof(Schedules));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSchedule(DoctorScheduleVM model)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (!ModelState.IsValid || model.Id <= 0)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid schedule information.";

                return RedirectToAction(nameof(Schedules));
            }

            var result = await _dashboardService
                .UpdateScheduleAsync(doctorId, model);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Schedule updated successfully."
                    : "Unable to update schedule.";

            return RedirectToAction(nameof(Schedules));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (id <= 0)
                return BadRequest();

            var result = await _dashboardService
                .DeleteScheduleAsync(id, doctorId);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Schedule deleted successfully."
                    : "Unable to delete schedule.";

            return RedirectToAction(nameof(Schedules));
        }

        // ==========================================
        // Doctor Vacations
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Vacations()
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            var vacations = await _dashboardService
                .GetVacationsAsync(doctorId);

            return View(vacations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVacation(DoctorVacationVM model)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid vacation information.";

                return RedirectToAction(nameof(Vacations));
            }

            var result = await _dashboardService
                .AddVacationAsync(doctorId, model);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Vacation added successfully."
                    : "Unable to add vacation. Check the dates and overlapping vacations.";

            return RedirectToAction(nameof(Vacations));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateVacation(DoctorVacationVM model)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (!ModelState.IsValid || model.Id <= 0)
            {
                TempData["ErrorMessage"] =
                    "Please enter valid vacation information.";

                return RedirectToAction(nameof(Vacations));
            }

            var result = await _dashboardService
                .UpdateVacationAsync(doctorId, model);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Vacation updated successfully."
                    : "Unable to update vacation.";

            return RedirectToAction(nameof(Vacations));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVacation(int id)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (id <= 0)
                return BadRequest();

            var result = await _dashboardService
                .DeleteVacationAsync(id, doctorId);

            TempData[result ? "SuccessMessage" : "ErrorMessage"] =
                result
                    ? "Vacation deleted successfully."
                    : "Unable to delete vacation.";

            return RedirectToAction(nameof(Vacations));
        }

        // ==========================================
        // Accept Appointment
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptAppointment(int appointmentId)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (appointmentId <= 0)
                return BadRequest();

            var result = await _appointmentService.AcceptAsync(
                appointmentId,
                doctorId
            );

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Appointment accepted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(" ", result.Errors);
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // Reject Appointment
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAppointment(
            int appointmentId,
            string reason)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (appointmentId <= 0)
                return BadRequest();

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] =
                    "Please provide a rejection reason.";

                return RedirectToAction(nameof(Index));
            }

            reason = reason.Trim();

            if (reason.Length > 500)
            {
                TempData["ErrorMessage"] =
                    "Rejection reason must not exceed 500 characters.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _appointmentService.RejectAsync(
                appointmentId,
                doctorId,
                reason
            );

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Appointment rejected successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(" ", result.Errors);
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // Complete Appointment
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteAppointment(int appointmentId)
        {
            var doctorId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(doctorId))
                return Challenge();

            if (appointmentId <= 0)
                return BadRequest();

            var result = await _appointmentService.CompleteAsync(
                appointmentId,
                doctorId
            );

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Appointment completed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(" ", result.Errors);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}