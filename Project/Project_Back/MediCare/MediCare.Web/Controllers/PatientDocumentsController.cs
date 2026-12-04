
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Patient")]
    public class PatientDocumentsController : Controller
    {
        private readonly IPatientMedicalDocumentsService _documentService;
        private readonly ICurrentUserService _currentUserService;

        public PatientDocumentsController(
            IPatientMedicalDocumentsService documentService,
            ICurrentUserService currentUserService)
        {
            _documentService = documentService;
            _currentUserService = currentUserService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var patientId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(patientId))
                return Challenge();

            var documents = await _documentService
                .GetMyDocumentsAsync(
                    patientId,
                    cancellationToken);

            return View(documents);
        }
    }
}
