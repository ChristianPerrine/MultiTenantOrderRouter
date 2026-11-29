using Microsoft.EntityFrameworkCore;
using OrderRouter.Api.Data;
using OrderRouter.Api.Domain;
using OrderRouter.Api.Messaging;

namespace OrderRouter.Api.Services;

public class OrderService(AppDbContext db, InMemoryEventBus eventBus)
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Approved, OrderStatus.Rejected],
        [OrderStatus.Approved] = [OrderStatus.Processing, OrderStatus.Rejected],
        [OrderStatus.Processing] = [OrderStatus.Completed],
        [OrderStatus.Completed] = [],
        [OrderStatus.Rejected] = []
    };

    public async Task<Order> CreateOrderAsync(string tenantId, CreateOrderRequest request)
    {
        var tenant = await db.Tenants.FindAsync(tenantId)
            ?? throw new KeyNotFoundException($"Unknown tenant '{tenantId}'.");

        var initialStatus = request.TotalAmount <= tenant.AutoApproveLimit
            ? OrderStatus.Approved
            : OrderStatus.Pending;

        var order = new Order
        {
            TenantId = tenantId,
            CustomerName = request.CustomerName,
            TotalAmount = request.TotalAmount,
            Status = initialStatus
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        await eventBus.PublishAsync(new OrderEvent(tenantId, order.Id, "OrderCreated", order.Status));
        return order;
    }

    public async Task<List<Order>> GetOrdersAsync(string tenantId)
        => await db.Orders.Where(o => o.TenantId == tenantId).OrderByDescending(o => o.CreatedAtUtc).ToListAsync();

    public async Task<OrderDocumentSnapshot?> GetOrderDocumentAsync(string tenantId, Guid orderId)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.Id == orderId);
        return order is null
            ? null
            : new OrderDocumentSnapshot(order.Id.ToString(), order.TenantId, order.CustomerName,
                order.TotalAmount, order.Status.ToString(), order.CreatedAtUtc);
    }

    public async Task<Order> TransitionStatusAsync(string tenantId, Guid orderId, OrderStatus nextStatus)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.Id == orderId)
            ?? throw new KeyNotFoundException("Order not found for this tenant.");

        if (!AllowedTransitions[order.Status].Contains(nextStatus))
            throw new InvalidOperationException($"Invalid transition from {order.Status} to {nextStatus}.");

        order.Status = nextStatus;
        await db.SaveChangesAsync();

        await eventBus.PublishAsync(new OrderEvent(tenantId, order.Id, "OrderStatusChanged", order.Status));
        return order;
    }

    public async Task<List<AuditLog>> GetAuditLogsAsync(string tenantId)
        => await db.AuditLogs.Where(a => a.TenantId == tenantId).OrderByDescending(a => a.TimestampUtc).ToListAsync();
}