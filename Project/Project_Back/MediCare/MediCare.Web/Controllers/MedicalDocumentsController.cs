using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Doctor,Patient")]
    public class MedicalDocumentsController : Controller
    {
        private readonly IMedicalDocumentService _documentService;

        public MedicalDocumentsController(
            IMedicalDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int medicalRecordId)
        {
            try
            {
                var documents = await _documentService
                    .GetByMedicalRecordIdAsync(medicalRecordId);

                ViewBag.MedicalRecordId = medicalRecordId;

                return View(documents);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Upload(int medicalRecordId)
        {
            try
            {
                await _documentService
                    .GetByMedicalRecordIdAsync(medicalRecordId);

                ViewBag.MedicalRecordId = medicalRecordId;

                return View();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [Authorize(Roles = "Doctor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(
            int medicalRecordId,
            IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file.";
                return RedirectToAction(
                    nameof(Upload),
                    new { medicalRecordId });
            }

            try
            {
                using var stream = file.OpenReadStream();

                await _documentService.UploadAsync(
                    medicalRecordId,
                    file.FileName,
                    file.ContentType,
                    stream,
                    file.Length);

                TempData["Success"] = "Document uploaded successfully.";

                return RedirectToAction(
                    nameof(Index),
                    new { medicalRecordId });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(
                nameof(Upload),
                new { medicalRecordId });
        }

        [HttpGet]
        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var document = await _documentService.DownloadAsync(id);

                if (document == null)
                    return NotFound();

                return File(
                    document.Value.Content,
                    document.Value.ContentType,
                    document.Value.FileName);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }
    }
}