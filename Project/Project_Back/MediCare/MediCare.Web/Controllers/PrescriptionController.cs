using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    /// <summary>Print-friendly prescription page and PDF download.</summary>
    [Authorize(Roles = "Doctor,Patient")]
    public class PrescriptionController : Controller
    {
        private readonly IPrescriptionService _prescriptionService;
        private readonly IPrescriptionPdfService _pdfService;

        public PrescriptionController(
            IPrescriptionService prescriptionService,
            IPrescriptionPdfService pdfService)
        {
            _prescriptionService = prescriptionService;
            _pdfService = pdfService;
        }

        [HttpGet]
        public async Task<IActionResult> Print(int medicalRecordId)
        {
            try
            {
                var model = await _prescriptionService.GetPrintModelAsync(medicalRecordId);
                if (model == null) return NotFound();
                return View(model);
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException) { return NotFound(); }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPdf(int medicalRecordId)
        {
            try
            {
                var pdf = await _pdfService.GenerateAsync(medicalRecordId);
                if (pdf == null) return NotFound();
                return File(pdf, "application/pdf", $"Prescription_{medicalRecordId}.pdf");
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException) { return NotFound(); }
        }
    }
}