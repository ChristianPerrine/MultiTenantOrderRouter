namespace OrderRouter.Api.Domain;

public enum OrderStatus
{
    Pending,
    Approved,
    Processing,
    Completed,
    Rejected
}

public class TenantConfig
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal AutoApproveLimit { get; set; }
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TenantId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}

public record OrderDocumentSnapshot(
    string id,
    string partitionKey,
    string customerName,
    decimal totalAmount,
    string status,
    DateTime lastUpdatedUtc
);

public record CreateOrderRequest(string CustomerName, decimal TotalAmount);
public record UpdateStatusRequest(OrderStatus NewStatus);
public record OrderEvent(string TenantId, Guid OrderId, string EventType, OrderStatus Status);