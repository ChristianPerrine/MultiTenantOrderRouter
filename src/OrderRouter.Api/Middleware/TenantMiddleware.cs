namespace OrderRouter.Api.Middleware;

public class TenantContext
{
    public string TenantId { get; set; } = string.Empty;
}

public class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantId) || string.IsNullOrWhiteSpace(tenantId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "Missing required header: X-Tenant-Id" });
            return;
        }

        tenantContext.TenantId = tenantId.ToString().Trim().ToLowerInvariant();
        await next(context);
    }
}