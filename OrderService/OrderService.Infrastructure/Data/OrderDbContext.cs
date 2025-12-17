using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Data;

public class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.Quantity).IsRequired();
            entity.Property(e => e.TotalPrice).IsRequired().HasColumnType("decimal(18,2)");
            entity.Property(e => e.CreatedAt).IsRequired();
            
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<Order>().HasData(
            new Order { Id = 1, UserId = 1, ProductId = 1, Quantity = 2, TotalPrice = 199.98m, CreatedAt = DateTime.UtcNow.AddDays(-5) },
            new Order { Id = 2, UserId = 1, ProductId = 2, Quantity = 1, TotalPrice = 49.99m, CreatedAt = DateTime.UtcNow.AddDays(-2) },
            new Order { Id = 3, UserId = 2, ProductId = 3, Quantity = 3, TotalPrice = 299.97m, CreatedAt = DateTime.UtcNow.AddDays(-3) },
            new Order { Id = 4, UserId = 3, ProductId = 1, Quantity = 1, TotalPrice = 99.99m, CreatedAt = DateTime.UtcNow.AddDays(-1) }
        );
    }
}

