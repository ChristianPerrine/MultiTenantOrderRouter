using System.Threading.Channels;
using OrderRouter.Api.Data;
using OrderRouter.Api.Domain;

namespace OrderRouter.Api.Messaging;

public class InMemoryEventBus
{
    private readonly Channel<OrderEvent> _channel = Channel.CreateUnbounded<OrderEvent>();

    public ValueTask PublishAsync(OrderEvent orderEvent, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(orderEvent, ct);

    public IAsyncEnumerable<OrderEvent> ReadAllAsync(CancellationToken ct)
        => _channel.Reader.ReadAllAsync(ct);
}

public class OrderEventWorker(
    InMemoryEventBus eventBus,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderEventWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var evt in eventBus.ReadAllAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            db.AuditLogs.Add(new AuditLog
            {
                TenantId = evt.TenantId,
                OrderId = evt.OrderId,
                EventType = evt.EventType,
                Details = $"Async worker processed {evt.EventType} -> Status: {evt.Status}"
            });

            await db.SaveChangesAsync(stoppingToken);
            logger.LogInformation("[Webhook Dispatch] Tenant={Tenant} Order={OrderId} Event={Event}",
                evt.TenantId, evt.OrderId, evt.EventType);
        }
    }
}