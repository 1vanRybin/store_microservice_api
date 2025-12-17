using Microsoft.EntityFrameworkCore;
using ProductService.Domain.Entities;

namespace ProductService.Infrastructure.Data;

public class ProductDbContext : DbContext
{
    public ProductDbContext(DbContextOptions<ProductDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Price).IsRequired().HasColumnType("decimal(18,2)");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Stock).IsRequired();
        });

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Laptop", Price = 99.99m, Description = "High-performance laptop", Stock = 50 },
            new Product { Id = 2, Name = "Mouse", Price = 49.99m, Description = "Wireless mouse", Stock = 100 },
            new Product { Id = 3, Name = "Keyboard", Price = 99.99m, Description = "Mechanical keyboard", Stock = 75 },
            new Product { Id = 4, Name = "Monitor", Price = 299.99m, Description = "4K Monitor", Stock = 30 }
        );
    }
}

