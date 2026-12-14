using System.Linq.Expressions;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Company,Factory")]
    public class NotificationsController : ControllerBase
    {
        private static readonly Expression<Func<Notification, NotificationDto>> NotificationProjection =
            notification => new NotificationDto
            {
                NotificationId = notification.NotificationId,
                UserId = notification.UserId,
                Title = notification.Title,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            };

        private readonly FactoryDbContext _context;

        public NotificationsController(FactoryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<NotificationDto>>> GetNotifications()
        {
            var notifications = _context.Notifications.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                notifications = notifications.Where(notification => notification.UserId == userId);
            }

            var results = await notifications
                .OrderByDescending(notification => notification.CreatedAt)
                .ThenByDescending(notification => notification.NotificationId)
                .Select(NotificationProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<NotificationDto>> GetNotificationById(int id)
        {
            var notifications = _context.Notifications.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                notifications = notifications.Where(notification => notification.UserId == userId);
            }

            var notification = await notifications
                .Where(item => item.NotificationId == id)
                .Select(NotificationProjection)
                .FirstOrDefaultAsync();

            return notification is null ? NotFound() : Ok(notification);
        }

        [HttpPatch("{id:int}/read")]
        public async Task<ActionResult<NotificationDto>> MarkAsRead(int id)
        {
            var notifications = _context.Notifications.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                notifications = notifications.Where(notification => notification.UserId == userId);
            }

            var notification = await notifications
                .FirstOrDefaultAsync(item => item.NotificationId == id);

            if (notification is null)
            {
                return NotFound();
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return Ok(ToDto(notification));
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static NotificationDto ToDto(Notification notification)
        {
            return new NotificationDto
            {
                NotificationId = notification.NotificationId,
                UserId = notification.UserId,
                Title = notification.Title,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            };
        }
    }
}
