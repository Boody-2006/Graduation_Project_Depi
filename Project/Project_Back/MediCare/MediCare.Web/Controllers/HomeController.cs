using System.Diagnostics;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace MediCare.Web.Controllers
{
    /// <summary>
    /// Handles public landing pages and centralized friendly error / status code pages.
    /// </summary>
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        /// <summary>Initializes a new instance of <see cref="HomeController"/>.</summary>
        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        /// <summary>Displays the clinic home page.</summary>
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>Displays the privacy policy page.</summary>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Global unhandled exception handler (500). Logs full details via ILogger and shows a safe error page without stack traces.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();

            if (exceptionFeature != null)
            {
                _logger.LogError(
                    exceptionFeature.Error,
                    "Unhandled exception on path {Path} (RequestId: {RequestId}, User: {User}).",
                    exceptionFeature.Path,
                    requestId,
                    User.Identity?.Name ?? "Anonymous");
            }

            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return View(new ErrorViewModel { RequestId = requestId });
        }

        /// <summary>
        /// Renders custom friendly pages for HTTP status codes (404 Not Found, 403 Forbidden, 500 Server Error).
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public new IActionResult StatusCode(int code)
        {
            var statusFeature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            var originalPath = statusFeature?.OriginalPath ?? HttpContext.Request.Path.Value ?? "unknown";

            _logger.LogWarning(
                "HTTP {StatusCode} returned for path {Path} (User: {User}).",
                code,
                originalPath,
                User.Identity?.Name ?? "Anonymous");

            Response.StatusCode = code;

            if (code == StatusCodes.Status404NotFound)
                return View("NotFound");

            if (code == StatusCodes.Status403Forbidden)
                return View("AccessDenied");

            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
