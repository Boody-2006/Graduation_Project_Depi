using System.Security.Claims;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize]
    [Route("notifications")]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(
            INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var notifications =
                await _notificationService.GetMyNotificationsAsync(
                    userId,
                    take: 100,
                    cancellationToken);

            return View(notifications);
        }

        [HttpGet("recent")]
        public async Task<IActionResult> GetRecent(
            [FromQuery] int take = 10,
            CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var notifications =
                await _notificationService.GetMyNotificationsAsync(
                    userId,
                    take,
                    cancellationToken);

            return Ok(notifications);
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount(
            CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var count = await _notificationService.GetUnreadCountAsync(
                userId,
                cancellationToken);

            return Ok(new { count });
        }

        [HttpPost("{notificationId:int}/read")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(
            int notificationId,
            CancellationToken cancellationToken = default)
        {
            if (notificationId <= 0)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var marked = await _notificationService.MarkAsReadAsync(
                notificationId,
                userId,
                cancellationToken);

            if (!marked)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}