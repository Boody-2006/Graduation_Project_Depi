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
        private readonly IReportExportService _reportExportService;
        private readonly IAppointmentService _appointmentService;

        /// <summary>Creates the admin controller with doctor, report, and appointment business services.</summary>
        public AdminController(IAdminDoctorService adminDoctorService, IReportsService reportsService, IReportExportService reportExportService, IAppointmentService appointmentService)
        {
            _adminDoctorService = adminDoctorService;
            _reportsService = reportsService;
            _reportExportService = reportExportService;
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

        /// <summary>Exports the selected, filtered analytics data to a PDF file.</summary>
        [HttpGet]
        public async Task<IActionResult> ExportReportsPdf(DateTime? from, DateTime? through, CancellationToken cancellationToken)
        {
            var model = await _reportsService.GetReportsAsync(from, through, cancellationToken);
            var bytes = _reportExportService.ExportToPdf(CreateReportTable(model));
            return File(bytes, ReportContentTypes.Pdf, CreateReportFileName("pdf"));
        }

        /// <summary>Exports the selected, filtered analytics data to an Excel workbook.</summary>
        [HttpGet]
        public async Task<IActionResult> ExportReportsExcel(DateTime? from, DateTime? through, CancellationToken cancellationToken)
        {
            var model = await _reportsService.GetReportsAsync(from, through, cancellationToken);
            var bytes = _reportExportService.ExportToExcel(CreateReportTable(model));
            return File(bytes, ReportContentTypes.Excel, CreateReportFileName("xlsx"));
        }

        private static ReportTable CreateReportTable(ReportsViewModel model)
        {
            var range = model.From.HasValue || model.Through.HasValue
                ? $"{model.From?.ToString("yyyy-MM-dd") ?? "Beginning"} to {model.Through?.ToString("yyyy-MM-dd") ?? "No end date"}"
                : "All dates";
            var table = new ReportTable
            {
                Title = "MediCare Analytics Report",
                Subtitle = $"Date range: {range}",
                Columns = ["Report section", "Item", "Appointments", "Revenue (EGP)"]
            };

            table.Rows.Add(["Summary", "All appointments", model.TotalAppointments, model.TotalRevenue]);
            foreach (var month in model.Months.Select((label, index) => (label, index)))
            {
                foreach (var status in model.MonthlyStatus)
                {
                    var count = month.index < status.Value.Count ? status.Value[month.index] : 0;
                    table.Rows.Add(["Monthly appointments", $"{month.label} / {status.Key}", count, null]);
                }
            }
            foreach (var item in model.PopularDoctors)
                table.Rows.Add(["Popular doctors", item.Label, item.Count, null]);
            foreach (var item in model.PopularSpecializations)
                table.Rows.Add(["Popular specializations", item.Label, item.Count, null]);
            foreach (var item in model.AgeGroups)
                table.Rows.Add(["Patient age groups", item.Label, item.Count, null]);
            foreach (var item in model.Genders)
                table.Rows.Add(["Patient gender", item.Label, item.Count, null]);
            foreach (var item in model.RevenueByMonth)
                table.Rows.Add(["Revenue by month (Done only)", item.Label, null, item.Amount]);
            foreach (var item in model.RevenueByDoctor)
                table.Rows.Add(["Revenue by doctor (Done only)", item.Label, null, item.Amount]);

            return table;
        }

        private static string CreateReportFileName(string extension) => $"medicare-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{extension}";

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
