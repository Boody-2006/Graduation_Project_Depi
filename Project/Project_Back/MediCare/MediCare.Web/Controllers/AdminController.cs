using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace MediCare.Web.Controllers
{
    /// <summary>
    /// Admin controller for dashboard overview, doctor management, patient access control,
    /// specialization CRUD, and clinic settings.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminDashboardService _dashboardService;
        private readonly IAdminDoctorService _adminDoctorService;
        private readonly IAdminPatientService _adminPatientService;
        private readonly IAdminSpecializationService _specializationService;
        private readonly IClinicSettingsService _clinicSettingsService;
        private readonly ILogger<AdminController> _logger;

        /// <summary>Initializes a new instance of <see cref="AdminController"/>.</summary>
        public AdminController(
            IAdminDashboardService dashboardService,
            IAdminDoctorService adminDoctorService,
            IAdminPatientService adminPatientService,
            IAdminSpecializationService specializationService,
            IClinicSettingsService clinicSettingsService,
            ILogger<AdminController> logger)
        {
            _dashboardService = dashboardService;
            _adminDoctorService = adminDoctorService;
            _adminPatientService = adminPatientService;
            _specializationService = specializationService;
            _clinicSettingsService = clinicSettingsService;
            _logger = logger;
        }

        /// <summary>Displays the Admin Home dashboard with clinic counters and quick navigation.</summary>
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var model = await _dashboardService.GetDashboardSummaryAsync(cancellationToken);
            return View(model);
        }

        /// <summary>Lists Pending, Approved, and Rejected doctor accounts.</summary>
        [HttpGet]
        public async Task<IActionResult> PendingDoctors(CancellationToken cancellationToken)
        {
            var model = await _adminDoctorService.GetDoctorsForApprovalAsync(cancellationToken);
            return View(model);
        }

        /// <summary>Approves a pending or previously rejected doctor account so they can sign in.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDoctor(string id, string? returnUrl, CancellationToken cancellationToken)
        {
            var result = await _adminDoctorService.ApproveDoctorAsync(id, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(nameof(PendingDoctors));
        }

        /// <summary>Rejects a pending doctor account with a mandatory reason.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDoctor(string id, string reason, CancellationToken cancellationToken)
        {
            var result = await _adminDoctorService.RejectDoctorAsync(id, reason, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(PendingDoctors));
        }

        /// <summary>Lists all doctors with search, status, and specialization filters.</summary>
        [HttpGet]
        public async Task<IActionResult> Doctors(
            string? searchTerm,
            string statusFilter = "all",
            int? specializationId = null,
            CancellationToken cancellationToken = default)
        {
            var model = await _adminDoctorService.GetAllDoctorsAsync(searchTerm, statusFilter, specializationId, cancellationToken);
            return View(model);
        }

        /// <summary>Displays the edit form for a doctor's profile and specialization.</summary>
        [HttpGet]
        public async Task<IActionResult> EditDoctor(string id, CancellationToken cancellationToken)
        {
            var model = await _adminDoctorService.GetDoctorForEditAsync(id, cancellationToken);
            if (model == null)
            {
                TempData["ErrorMessage"] = "Doctor account not found.";
                return RedirectToAction(nameof(Doctors));
            }
            return View(model);
        }

        /// <summary>Saves edits to a doctor's profile and specialization.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDoctor(AdminEditDoctorViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                var reloaded = await _adminDoctorService.GetDoctorForEditAsync(model.DoctorId, cancellationToken);
                model.Specializations = reloaded?.Specializations ?? new();
                model.Email = reloaded?.Email ?? model.Email;
                return View(model);
            }

            var result = await _adminDoctorService.UpdateDoctorAsync(model, cancellationToken);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                var reloaded = await _adminDoctorService.GetDoctorForEditAsync(model.DoctorId, cancellationToken);
                model.Specializations = reloaded?.Specializations ?? new();
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Doctors));
        }

        /// <summary>Activates or deactivates a doctor account via IsActive.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDoctorActive(string id, CancellationToken cancellationToken)
        {
            var result = await _adminDoctorService.ToggleDoctorActiveAsync(id, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Doctors));
        }

        /// <summary>Lists patients with optional search and active/blocked filter.</summary>
        [HttpGet]
        public async Task<IActionResult> Patients(
            string? searchTerm,
            string statusFilter = "all",
            CancellationToken cancellationToken = default)
        {
            var model = await _adminPatientService.GetPatientsAsync(searchTerm, statusFilter, cancellationToken);
            return View(model);
        }

        /// <summary>Blocks or unblocks a patient account via IsActive.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePatientActive(string id, CancellationToken cancellationToken)
        {
            var result = await _adminPatientService.TogglePatientActiveAsync(id, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Patients));
        }

        /// <summary>Lists all specializations and displays the add/edit form.</summary>
        [HttpGet]
        public async Task<IActionResult> Specializations(int? editId, CancellationToken cancellationToken)
        {
            var model = await _specializationService.GetAllAsync(cancellationToken);
            if (editId.HasValue && editId.Value > 0)
            {
                var form = await _specializationService.GetByIdAsync(editId.Value, cancellationToken);
                if (form != null)
                    model.Form = form;
            }
            return View(model);
        }

        /// <summary>Creates or updates a medical specialization.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSpecialization(
            [Bind(Prefix = "Form")] SpecializationFormViewModel form,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                var vm = await _specializationService.GetAllAsync(cancellationToken);
                vm.Form = form;
                return View("Specializations", vm);
            }

            var result = form.Id > 0
                ? await _specializationService.UpdateAsync(form, cancellationToken)
                : await _specializationService.CreateAsync(form, cancellationToken);

            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Specializations));
        }

        /// <summary>Deletes a specialization if no doctor is assigned to it.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSpecialization(int id, CancellationToken cancellationToken)
        {
            var result = await _specializationService.DeleteAsync(id, cancellationToken);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Specializations));
        }

        /// <summary>Displays the global Clinic Settings page.</summary>
        [HttpGet]
        public async Task<IActionResult> Settings(CancellationToken cancellationToken)
        {
            var model = await _clinicSettingsService.GetSettingsAsync(cancellationToken);
            return View(model);
        }

        /// <summary>Validates and saves global Clinic Settings.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(ClinicSettingsViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _clinicSettingsService.UpdateSettingsAsync(model, cancellationToken);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            _logger.LogInformation("Admin saved clinic settings.");
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Settings));
        }
    }
}
