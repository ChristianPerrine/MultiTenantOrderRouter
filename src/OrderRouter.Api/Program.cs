using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrderRouter.Api.Data;
using OrderRouter.Api.Domain;
using OrderRouter.Api.Messaging;
using OrderRouter.Api.Middleware;
using OrderRouter.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(opts =>
    opts.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=orders.db";

builder.Services.AddDbContext<AppDbContext>(opts => opts.UseSqlite(connectionString));
builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton<InMemoryEventBus>();
builder.Services.AddHostedService<OrderEventWorker>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.UseMiddleware<TenantMiddleware>();

app.MapPost("/orders", async (CreateOrderRequest req, TenantContext tenant, OrderService service) =>
{
    try
    {
        var order = await service.CreateOrderAsync(tenant.TenantId, req);
        return Results.Created($"/orders/{order.Id}", order);
    }
    catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
});

app.MapGet("/orders", async (TenantContext tenant, OrderService service)
    => Results.Ok(await service.GetOrdersAsync(tenant.TenantId)));

app.MapGet("/orders/{id:guid}/document", async (Guid id, TenantContext tenant, OrderService service) =>
{
    var doc = await service.GetOrderDocumentAsync(tenant.TenantId, id);
    return doc is null ? Results.NotFound() : Results.Ok(doc);
});

app.MapPatch("/orders/{id:guid}/status", async (Guid id, UpdateStatusRequest req, TenantContext tenant, OrderService service) =>
{
    try
    {
        var updated = await service.TransitionStatusAsync(tenant.TenantId, id, req.NewStatus);
        return Results.Ok(updated);
    }
    catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapGet("/audit-logs", async (TenantContext tenant, OrderService service)
    => Results.Ok(await service.GetAuditLogsAsync(tenant.TenantId)));

app.Run();