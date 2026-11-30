
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    /// <summary>
    /// Doctor-only pages for brain MRI scans: list, upload, view the AI result, and verify/correct it.
    /// All data rules (ownership, file validation) live in MriScanService.
    /// </summary>
    [Authorize(Roles = "Doctor")]
    public class MriController : Controller
    {
        private readonly IMriScanService _mriScanService;
        private readonly IWebHostEnvironment _environment;

        public MriController(
            IMriScanService mriScanService,
            IWebHostEnvironment environment)
        {
            _mriScanService = mriScanService;
            _environment = environment;
        }

        /// <summary>List of the logged-in doctor's scans.</summary>
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var scans = await _mriScanService.GetMyScansAsync(cancellationToken);
            return View(scans);
        }

        /// <summary>Upload form. medicalRecordId (optional) preselects the record in the dropdown.</summary>
        [HttpGet]
        public async Task<IActionResult> Upload(
            int? medicalRecordId,
            CancellationToken cancellationToken)
        {
            await LoadRecordsAsync(medicalRecordId, cancellationToken);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(
            int medicalRecordId,
            IFormFile? file,
            CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Please choose an image file.");
                await LoadRecordsAsync(medicalRecordId, cancellationToken);
                return View();
            }

            try
            {
                using var stream = file.OpenReadStream();

                var scanId = await _mriScanService.UploadAsync(
                    medicalRecordId,
                    stream,
                    file.FileName,
                    file.Length,
                    _environment.WebRootPath,
                    cancellationToken);

                TempData["Success"] = "MRI uploaded and analysed successfully.";
                return RedirectToAction(nameof(Details), new { id = scanId });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadRecordsAsync(medicalRecordId, cancellationToken);
                return View();
            }
        }

        /// <summary>One scan: image, AI result and the review form.</summary>
        [HttpGet]
        public async Task<IActionResult> Details(
            int id,
            CancellationToken cancellationToken)
        {
            var scan = await _mriScanService.GetDetailsAsync(id, cancellationToken);

            if (scan == null)
            {
                return NotFound();
            }

            return View(scan);
        }

        /// <summary>The doctor confirms (Verified) or changes (Corrected) the AI result.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(
            MriVerifyVM model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please choose the final class.";
                return RedirectToAction(nameof(Details), new { id = model.ScanId });
            }

            try
            {
                await _mriScanService.VerifyAsync(model, cancellationToken);
                TempData["Success"] = "Your review was saved.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = model.ScanId });
        }

        /// <summary>Fills the "medical record" dropdown of the upload page.</summary>
        private async Task LoadRecordsAsync(
            int? selectedId,
            CancellationToken cancellationToken)
        {
            ViewBag.Records = await _mriScanService.GetMyRecordOptionsAsync(cancellationToken);
            ViewBag.SelectedRecordId = selectedId;
        }
    }
}
