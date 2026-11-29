using Microsoft.EntityFrameworkCore;
using OrderRouter.Api.Domain;

namespace OrderRouter.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TenantConfig> Tenants => Set<TenantConfig>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantConfig>().HasKey(t => t.TenantId);
        modelBuilder.Entity<Order>().HasIndex(o => o.TenantId);
        modelBuilder.Entity<AuditLog>().HasIndex(a => a.TenantId);

        modelBuilder.Entity<TenantConfig>().HasData(
            new TenantConfig { TenantId = "marios-pizza", Name = "Mario's Pizza", AutoApproveLimit = 50.00m },
            new TenantConfig { TenantId = "luigis-pizza", Name = "Luigi's Pizza", AutoApproveLimit = 0.00m }
        );
    }
}