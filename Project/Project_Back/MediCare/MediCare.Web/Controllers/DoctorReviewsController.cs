
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MediCare.Web.Controllers
{
    public class DoctorReviewsController : Controller
    {
        private readonly IDoctorReviewService _reviewService;

        public DoctorReviewsController(
            IDoctorReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string doctorId)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
                return BadRequest();

            var reviews = await _reviewService
                .GetDoctorReviewsAsync(doctorId);

            ViewBag.DoctorId = doctorId;

            return View(reviews);
        }

        [HttpGet]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create(int appointmentId)
        {
            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(patientId))
                return Challenge();

            var canReview = await _reviewService
                .CanPatientReviewAsync(patientId, appointmentId);

            if (!canReview)
            {
                TempData["ErrorMessage"] =
                    "This appointment is not eligible for review.";

                return RedirectToAction(
                    "MyAppointments",
                    "Booking");
            }

            var model = new AddDoctorReviewVM
            {
                AppointmentId = appointmentId
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Patient")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AddDoctorReviewVM model)
        {
            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(patientId))
                return Challenge();

            if (!ModelState.IsValid)
                return View(model);

            var result = await _reviewService.AddReviewAsync(
                patientId,
                model);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.ErrorMessage);

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Your review has been submitted successfully.";

            return RedirectToAction(
                "MyAppointments",
                "Booking");
        }
    }
}
