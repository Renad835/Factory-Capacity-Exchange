using System.Linq.Expressions;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using factorycapacityexchange.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/Orders/{orderId:int}/messages")]
    [Authorize(Roles = "Admin,Company,Factory")]
    public class MessagesController : ControllerBase
    {
        private static readonly Expression<Func<Message, MessageDto>> MessageProjection = message => new MessageDto
        {
            MessageId = message.MessageId,
            OrderId = message.OrderId,
            SenderId = message.SenderId,
            ReceiverId = message.ReceiverId,
            Content = message.Content,
            SentAt = message.SentAt,
            IsRead = message.IsRead
        };

        private readonly FactoryDbContext _context;
        private readonly INotificationService _notificationService;

        public MessagesController(FactoryDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MessageDto>>> GetMessages(int orderId)
        {
            var order = await GetOrderWithParticipantsAsync(orderId);
            if (order is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") &&
                (!TryGetCurrentUserId(out var userId) || !IsOrderParticipant(order, userId)))
            {
                return Forbid();
            }

            var messages = await _context.Messages
                .Where(message => message.OrderId == orderId)
                .OrderBy(message => message.SentAt)
                .ThenBy(message => message.MessageId)
                .Select(MessageProjection)
                .ToListAsync();

            return Ok(messages);
        }

        [HttpPatch("read")]
        [Authorize(Roles = "Company,Factory")]
        public async Task<IActionResult> MarkReceivedMessagesAsRead(int orderId)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var order = await GetOrderWithParticipantsAsync(orderId);
            if (order is null)
            {
                return NotFound();
            }

            if (!IsOrderParticipant(order, userId))
            {
                return Forbid();
            }

            await _context.Messages
                .Where(message => message.OrderId == orderId &&
                                  message.ReceiverId == userId &&
                                  !message.IsRead)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(message => message.IsRead, true));

            return NoContent();
        }

        [HttpPost]
        [Authorize(Roles = "Company,Factory")]
        public async Task<ActionResult<MessageDto>> SendMessage(
            int orderId,
            CreateMessageDto createMessageDto)
        {
            if (User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var order = await GetOrderWithParticipantsAsync(orderId);
            if (order is null)
            {
                return NotFound();
            }

            int receiverId;
            if (User.IsInRole("Company"))
            {
                if (order.Company.UserId != userId)
                {
                    return Forbid();
                }

                receiverId = order.Factory.UserId;
            }
            else if (User.IsInRole("Factory"))
            {
                if (order.Factory.UserId != userId)
                {
                    return Forbid();
                }

                receiverId = order.Company.UserId;
            }
            else
            {
                return Forbid();
            }

            var content = createMessageDto.Content?.Trim();
            if (string.IsNullOrWhiteSpace(content))
            {
                return BadRequest("Content is required and cannot be whitespace.");
            }

            if (content.Length > 2000)
            {
                return BadRequest("Content cannot exceed 2000 characters.");
            }

            var message = new Message
            {
                OrderId = orderId,
                SenderId = userId,
                ReceiverId = receiverId,
                Content = content,
                IsRead = false
            };

            _context.Messages.Add(message);
            var senderName = await _context.Users
                .Where(user => user.UserId == userId)
                .Select(user => user.Name)
                .FirstOrDefaultAsync();
            _notificationService.Stage(
                receiverId,
                "New order message",
                $"{senderName ?? "A participant"} sent a message on order {orderId}.");
            await _context.SaveChangesAsync();

            var result = await _context.Messages
                .Where(item => item.MessageId == message.MessageId)
                .Select(MessageProjection)
                .SingleAsync();

            return CreatedAtAction(nameof(GetMessages), new { orderId }, result);
        }

        private Task<Order?> GetOrderWithParticipantsAsync(int orderId)
        {
            return _context.Orders
                .Include(order => order.Company)
                .Include(order => order.Factory)
                .FirstOrDefaultAsync(order => order.OrderId == orderId);
        }

        private bool IsOrderParticipant(Order order, int userId)
        {
            return (User.IsInRole("Company") && order.Company.UserId == userId) ||
                   (User.IsInRole("Factory") && order.Factory.UserId == userId);
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }
    }
}
