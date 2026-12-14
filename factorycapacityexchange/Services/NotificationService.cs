using factorycapacityexchange.Data;
using factorycapacityexchange.Models;

namespace factorycapacityexchange.Services
{
    public sealed class NotificationService : INotificationService
    {
        private readonly FactoryDbContext _context;

        public NotificationService(FactoryDbContext context)
        {
            _context = context;
        }

        public void Stage(int recipientUserId, string title, string message)
        {
            if (recipientUserId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recipientUserId));
            }

            if (string.IsNullOrWhiteSpace(title) || title.Length > 150)
            {
                throw new ArgumentException("Notification title must be non-empty and no longer than 150 characters.", nameof(title));
            }

            if (string.IsNullOrWhiteSpace(message) || message.Length > 500)
            {
                throw new ArgumentException("Notification message must be non-empty and no longer than 500 characters.", nameof(message));
            }

            _context.Notifications.Add(new Notification
            {
                UserId = recipientUserId,
                Title = title.Trim(),
                Message = message.Trim(),
                IsRead = false
            });
        }
    }
}
