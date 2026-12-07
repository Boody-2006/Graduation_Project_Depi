using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementations
{
    public class NotificationRepository
        : GenericRepository<Notification>, INotificationRepository
    {
        public NotificationRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(
            string userId,
            int take = 20,
            CancellationToken cancellationToken = default)
        {
            take = Math.Clamp(take, 1, 100);

            return await _context.Set<Notification>()
                .AsNoTracking()
                .Where(notification => notification.UserId == userId)
                .OrderByDescending(notification => notification.CreatedAt)
                .ThenByDescending(notification => notification.Id)
                .Take(take)
                .ToListAsync(cancellationToken);
        }

        public Task<int> GetUnreadCountAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            return _context.Set<Notification>()
                .CountAsync(
                    notification =>
                        notification.UserId == userId && !notification.IsRead,
                    cancellationToken);
        }

        public async Task<bool> MarkAsReadAsync(
            int notificationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var notification = await _context.Set<Notification>()
                .FirstOrDefaultAsync(
                    item => item.Id == notificationId &&
                            item.UserId == userId,
                    cancellationToken);

            if (notification is null)
            {
                return false;
            }

            notification.IsRead = true;
            return true;
        }
    }
}