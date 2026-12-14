using System.Linq.Expressions;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using factorycapacityexchange.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private static readonly Expression<Func<Order, OrderDto>> OrderProjection = order => new OrderDto
        {
            OrderId = order.OrderId,
            RequestId = order.RequestId,
            ProductName = order.Request.ProductName,
            QuotationId = order.QuotationId,
            CompanyId = order.CompanyId,
            CompanyName = order.Company.CompanyName,
            FactoryId = order.FactoryId,
            FactoryName = order.Factory.FactoryName,
            OrderDate = order.OrderDate,
            TotalPrice = order.TotalPrice,
            CurrentStatus = order.CurrentStatus,
            DeliveryDate = order.DeliveryDate
        };

        private readonly FactoryDbContext _context;
        private readonly INotificationService _notificationService;

        public OrdersController(FactoryDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrders()
        {
            var orders = _context.Orders.AsQueryable();

            if (!User.IsInRole("Admin") && User.IsInRole("Company"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var companyId = await GetCompanyIdForUserAsync(userId);
                if (companyId is null)
                {
                    return Ok(Array.Empty<OrderDto>());
                }

                orders = orders.Where(order => order.CompanyId == companyId.Value);
            }
            else if (!User.IsInRole("Admin") && User.IsInRole("Factory"))
            {
                if (!TryGetCurrentUserId(out var userId))
                {
                    return Forbid();
                }

                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return Ok(Array.Empty<OrderDto>());
                }

                orders = orders.Where(order => order.FactoryId == factoryId.Value);
            }

            var results = await orders
                .Select(OrderProjection)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<OrderDto>> GetOrderById(int id)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(item => item.OrderId == id);

            if (order is null)
            {
                return NotFound();
            }

            if (!await CanCurrentUserAccessOrderAsync(order))
            {
                return Forbid();
            }

            var result = await _context.Orders
                .Where(item => item.OrderId == id)
                .Select(OrderProjection)
                .SingleAsync();

            return Ok(result);
        }

        [HttpGet("{id:int}/history")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public async Task<ActionResult<IEnumerable<OrderStatusHistoryDto>>> GetOrderHistory(int id)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(item => item.OrderId == id);

            if (order is null)
            {
                return NotFound();
            }

            if (!await CanCurrentUserAccessOrderAsync(order))
            {
                return Forbid();
            }

            var history = await _context.OrderStatusHistories
                .Where(item => item.OrderId == id)
                .OrderBy(item => item.UpdatedAt)
                .ThenBy(item => item.StatusHistoryId)
                .Select(item => new OrderStatusHistoryDto
                {
                    StatusHistoryId = item.StatusHistoryId,
                    OrderId = item.OrderId,
                    Status = item.Status,
                    Notes = item.Notes,
                    UpdatedAt = item.UpdatedAt
                })
                .ToListAsync();

            return Ok(history);
        }

        [HttpPatch("{id:int}/status")]
        [Authorize(Roles = "Admin,Company,Factory")]
        public Task<IActionResult> UpdateOrderStatus(
            int id,
            UpdateOrderStatusDto updateOrderStatusDto)
        {
            return ApplyOrderStatusChangeAsync(id, updateOrderStatusDto, isAdminCorrection: false);
        }

        [HttpPatch("~/api/Admin/Orders/{id:int}/status-correction")]
        [Authorize(Roles = "Admin")]
        public Task<IActionResult> CorrectOrderStatus(
            int id,
            UpdateOrderStatusDto updateOrderStatusDto)
        {
            return ApplyOrderStatusChangeAsync(id, updateOrderStatusDto, isAdminCorrection: true);
        }

        [HttpPost]
        [Authorize(Roles = "Company")]
        public async Task<ActionResult<OrderDto>> CreateOrder(CreateOrderDto createOrderDto)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var companyId = await GetCompanyIdForUserAsync(userId);
            if (companyId is null)
            {
                return Forbid();
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var quotation = await _context.Quotations
                    .Include(item => item.Request)
                        .ThenInclude(request => request.Company)
                    .Include(item => item.Factory)
                    .FirstOrDefaultAsync(item => item.QuotationId == createOrderDto.QuotationId);

                if (quotation is null)
                {
                    return NotFound("The quotation was not found.");
                }

                var request = quotation.Request;

                if (request.CompanyId != companyId.Value)
                {
                    return Forbid();
                }

                if (quotation.Status != "Pending")
                {
                    return Conflict("Only Pending quotations can be accepted.");
                }

                if (request.Status != "Open")
                {
                    return Conflict("The request is no longer Open.");
                }

                var hasExistingOrder = await _context.Orders.AnyAsync(order =>
                    order.RequestId == request.RequestId ||
                    order.QuotationId == quotation.QuotationId);

                if (hasExistingOrder)
                {
                    return Conflict("An order already exists for this request or quotation.");
                }

                var otherPendingQuotations = await _context.Quotations
                    .Where(item => item.RequestId == request.RequestId &&
                                   item.QuotationId != quotation.QuotationId &&
                                   item.Status == "Pending")
                    .OrderBy(item => item.QuotationId)
                    .ToListAsync();

                var requestUpdatedRows = await _context.ManufacturingRequests
                    .Where(item => item.RequestId == request.RequestId &&
                                   item.Status == "Open" &&
                                   !_context.Orders.Any(existingOrder =>
                                       existingOrder.RequestId == request.RequestId))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status, "Assigned"));

                if (requestUpdatedRows != 1)
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    return Conflict("The request is no longer Open or already has an Order.");
                }

                quotation.Status = "Accepted";

                foreach (var otherQuotation in otherPendingQuotations)
                {
                    otherQuotation.Status = "Rejected";
                }

                var order = new Order
                {
                    RequestId = request.RequestId,
                    QuotationId = quotation.QuotationId,
                    CompanyId = request.CompanyId,
                    FactoryId = quotation.FactoryId,
                    TotalPrice = quotation.Price,
                    CurrentStatus = "Confirmed",
                    DeliveryDate = null
                };

                var initialHistory = new OrderStatusHistory
                {
                    Order = order,
                    Status = "Confirmed"
                };

                _context.Orders.Add(order);
                _context.OrderStatusHistories.Add(initialHistory);

                await _context.SaveChangesAsync();
                _notificationService.Stage(
                    quotation.Factory.UserId,
                    "Order created",
                    $"Order {order.OrderId} was created for request {request.RequestId} ({request.ProductName}).");
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var result = new OrderDto
                {
                    OrderId = order.OrderId,
                    RequestId = order.RequestId,
                    ProductName = request.ProductName,
                    QuotationId = order.QuotationId,
                    CompanyId = order.CompanyId,
                    CompanyName = request.Company.CompanyName,
                    FactoryId = order.FactoryId,
                    FactoryName = quotation.Factory.FactoryName,
                    OrderDate = order.OrderDate,
                    TotalPrice = order.TotalPrice,
                    CurrentStatus = order.CurrentStatus,
                    DeliveryDate = order.DeliveryDate
                };

                return CreatedAtAction(nameof(GetOrderById), new { id = order.OrderId }, result);
            }
            catch (DbUpdateException exception) when (
                IsOrderUniqueConstraintViolation(exception))
            {
                await transaction.RollbackAsync();
                _context.ChangeTracker.Clear();
                return Conflict("An order already exists for this request or quotation.");
            }
            catch
            {
                await transaction.RollbackAsync();
                _context.ChangeTracker.Clear();
                throw;
            }
        }

        private async Task<bool> CanCurrentUserAccessOrderAsync(Order order)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            if (!TryGetCurrentUserId(out var userId))
            {
                return false;
            }

            if (User.IsInRole("Company"))
            {
                var companyId = await GetCompanyIdForUserAsync(userId);
                return companyId == order.CompanyId;
            }

            if (User.IsInRole("Factory"))
            {
                var factoryId = await GetFactoryIdForUserAsync(userId);
                return factoryId == order.FactoryId;
            }

            return false;
        }

        private async Task<IActionResult> ApplyOrderStatusChangeAsync(
            int orderId,
            UpdateOrderStatusDto updateDto,
            bool isAdminCorrection)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var actorRole = GetCurrentActorRole();
            if (actorRole is null || (isAdminCorrection && actorRole != "Admin"))
            {
                return Forbid();
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = await _context.Orders
                    .AsNoTracking()
                    .Include(item => item.Company)
                    .Include(item => item.Factory)
                    .Include(item => item.Request)
                    .FirstOrDefaultAsync(item => item.OrderId == orderId);

                if (order is null)
                {
                    return NotFound();
                }

                if (!isAdminCorrection &&
                    !await IsOrderParticipantAsync(order, actorRole, userId))
                {
                    return Forbid();
                }

                var newStatus = updateDto.Status.Trim();
                if (!IsKnownOrderStatus(newStatus))
                {
                    return BadRequest("Status is not a recognized order status.");
                }

                if (string.Equals(order.CurrentStatus, newStatus, StringComparison.Ordinal))
                {
                    return Conflict("The order already has this status.");
                }

                var isCancellation = newStatus == "Cancelled";
                var notes = NormalizeOptional(updateDto.Notes);

                if ((isCancellation || isAdminCorrection) && notes is null)
                {
                    return BadRequest("A reason is required for cancellation and Admin status corrections.");
                }

                if (isAdminCorrection)
                {
                    if (!IsNonterminalStatus(order.CurrentStatus) ||
                        !IsNonterminalStatus(newStatus))
                    {
                        return Conflict("Admin corrections are limited to nonterminal statuses.");
                    }
                }
                else
                {
                    var allowedRoles = GetAllowedRolesForTransition(order.CurrentStatus, newStatus);
                    if (allowedRoles is null)
                    {
                        return Conflict("This order status transition is not allowed.");
                    }

                    if (!allowedRoles.Contains(actorRole, StringComparer.Ordinal))
                    {
                        return Forbid();
                    }
                }

                var historyNotes = BuildStatusHistoryNotes(actorRole, userId, notes, isCancellation || isAdminCorrection);
                if (historyNotes.Length > 500)
                {
                    return BadRequest("Notes are too long after adding the required audit information.");
                }

                var affectedRows = await _context.Orders
                    .Where(item => item.OrderId == orderId && item.CurrentStatus == order.CurrentStatus)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.CurrentStatus, newStatus));

                if (affectedRows != 1)
                {
                    await transaction.RollbackAsync();
                    return Conflict("The order status changed concurrently. Reload the order and try again.");
                }

                if (newStatus is "Delivered" or "Cancelled")
                {
                    var requestStatus = newStatus == "Delivered" ? "Completed" : "Cancelled";
                    var requestAffectedRows = await _context.ManufacturingRequests
                        .Where(item => item.RequestId == order.RequestId &&
                                       (item.Status == "Open" || item.Status == "Assigned"))
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(item => item.Status, requestStatus));

                    if (requestAffectedRows != 1)
                    {
                        await transaction.RollbackAsync();
                        return Conflict("The request is no longer in an active state; the order status was not changed.");
                    }
                }

                if (actorRole == "Admin")
                {
                    _notificationService.Stage(
                        order.Company.UserId,
                        "Order status changed",
                        $"Order {orderId} status changed to {newStatus}.");
                    _notificationService.Stage(
                        order.Factory.UserId,
                        "Order status changed",
                        $"Order {orderId} status changed to {newStatus}.");
                }
                else
                {
                    var recipientUserId = actorRole == "Company"
                        ? order.Factory.UserId
                        : order.Company.UserId;
                    _notificationService.Stage(
                        recipientUserId,
                        "Order status changed",
                        $"Order {orderId} status changed to {newStatus}.");
                }

                _context.OrderStatusHistories.Add(new OrderStatusHistory
                {
                    OrderId = orderId,
                    Status = newStatus,
                    Notes = historyNotes
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                order.CurrentStatus = newStatus;
                return Ok(ToOrderDto(order));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<bool> IsOrderParticipantAsync(Order order, string actorRole, int userId)
        {
            if (actorRole == "Company")
            {
                var companyId = await GetCompanyIdForUserAsync(userId);
                return companyId == order.CompanyId && order.Company.UserId == userId;
            }

            if (actorRole == "Factory")
            {
                var factoryId = await GetFactoryIdForUserAsync(userId);
                return factoryId == order.FactoryId && order.Factory.UserId == userId;
            }

            return actorRole == "Admin";
        }

        private string? GetCurrentActorRole()
        {
            if (User.IsInRole("Admin"))
            {
                return "Admin";
            }

            if (User.IsInRole("Company"))
            {
                return "Company";
            }

            if (User.IsInRole("Factory"))
            {
                return "Factory";
            }

            return null;
        }

        private static string[]? GetAllowedRolesForTransition(string currentStatus, string newStatus)
        {
            return (currentStatus, newStatus) switch
            {
                ("Confirmed", "InProgress") => ["Factory"],
                ("InProgress", "ReadyForDelivery") => ["Factory"],
                ("ReadyForDelivery", "Delivered") => ["Company"],
                ("Confirmed", "Cancelled") => ["Company", "Factory"],
                ("InProgress", "Cancelled") => ["Admin"],
                ("ReadyForDelivery", "Cancelled") => ["Admin"],
                _ => null
            };
        }

        private static bool IsKnownOrderStatus(string status)
        {
            return status is "Confirmed" or "InProgress" or "ReadyForDelivery" or "Delivered" or "Cancelled";
        }

        private static bool IsNonterminalStatus(string status)
        {
            return status is "Confirmed" or "InProgress" or "ReadyForDelivery";
        }

        private static string BuildStatusHistoryNotes(
            string actorRole,
            int userId,
            string? notes,
            bool reasonRequired)
        {
            var auditNotes = $"ActorRole={actorRole}; ActorUserId={userId}";

            if (notes is not null)
            {
                auditNotes += reasonRequired ? $"; Reason={notes}" : $"; Notes={notes}";
            }

            return auditNotes;
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static OrderDto ToOrderDto(Order order)
        {
            return new OrderDto
            {
                OrderId = order.OrderId,
                RequestId = order.RequestId,
                ProductName = order.Request.ProductName,
                QuotationId = order.QuotationId,
                CompanyId = order.CompanyId,
                CompanyName = order.Company.CompanyName,
                FactoryId = order.FactoryId,
                FactoryName = order.Factory.FactoryName,
                OrderDate = order.OrderDate,
                TotalPrice = order.TotalPrice,
                CurrentStatus = order.CurrentStatus,
                DeliveryDate = order.DeliveryDate
            };
        }

        private Task<int?> GetCompanyIdForUserAsync(int userId)
        {
            return _context.Companies
                .Where(company => company.UserId == userId)
                .Select(company => (int?)company.CompanyId)
                .FirstOrDefaultAsync();
        }

        private Task<int?> GetFactoryIdForUserAsync(int userId)
        {
            return _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static bool IsOrderUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.GetBaseException() is SqlException sqlException &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627 ||
                    sqlException.Number == 1205);
        }
    }
}
