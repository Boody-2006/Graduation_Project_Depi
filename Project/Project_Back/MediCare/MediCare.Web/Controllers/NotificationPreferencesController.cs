
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize]
    public class NotificationPreferencesController : Controller
    {
        private readonly INotificationPreferenceService _preferenceService;
        private readonly ICurrentUserService _currentUserService;

        public NotificationPreferencesController(
            INotificationPreferenceService preferenceService,
            ICurrentUserService currentUserService)
        {
            _preferenceService = preferenceService;
            _currentUserService = currentUserService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var preferences = await _preferenceService
                .GetPreferencesAsync(userId, cancellationToken);

            return View(preferences.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            List<NotificationPreferenceVM> model,
            CancellationToken cancellationToken)
        {
            var userId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            if (!ModelState.IsValid)
                return View(model);

            var updated = await _preferenceService
                .UpdatePreferencesAsync(
                    userId,
                    model,
                    cancellationToken);

            if (!updated)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to save your notification preferences.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Your notification preferences have been saved successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
