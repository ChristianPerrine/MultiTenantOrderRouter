using Microsoft.EntityFrameworkCore;
using OrderRouter.Api.Data;
using OrderRouter.Api.Domain;
using OrderRouter.Api.Messaging;
using OrderRouter.Api.Services;

namespace OrderRouter.Tests;

public class OrderServiceTests
{
    private static OrderService CreateService(out AppDbContext db)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return new OrderService(db, new InMemoryEventBus());
    }

    [Fact]
    public async Task TenantRules_AutoApprovesUnderLimitForMarios_RequiresReviewForLuigis()
    {
        var service = CreateService(out _);

        var marioOrder = await service.CreateOrderAsync("marios-pizza", new CreateOrderRequest("Alice", 30m));
        var luigiOrder = await service.CreateOrderAsync("luigis-pizza", new CreateOrderRequest("Bob", 30m));

        Assert.Equal(OrderStatus.Approved, marioOrder.Status);
        Assert.Equal(OrderStatus.Pending, luigiOrder.Status);
    }

    [Fact]
    public async Task TenantIsolation_PreventsCrossTenantAccess()
    {
        var service = CreateService(out _);
        var marioOrder = await service.CreateOrderAsync("marios-pizza", new CreateOrderRequest("Alice", 25m));

        var luigiOrders = await service.GetOrdersAsync("luigis-pizza");
        Assert.Empty(luigiOrders);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.TransitionStatusAsync("luigis-pizza", marioOrder.Id, OrderStatus.Processing));
    }

    [Fact]
    public async Task StateMachine_BlocksInvalidStatusJump()
    {
        var service = CreateService(out _);
        var order = await service.CreateOrderAsync("luigis-pizza", new CreateOrderRequest("Bob", 40m));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TransitionStatusAsync("luigis-pizza", order.Id, OrderStatus.Completed));
    }
}