using Microsoft.EntityFrameworkCore;
using PearlShop.Api.Domain.Entities;

namespace PearlShop.Api.Infrastructure.Data;

/// <summary>
/// EF Core DbContext — ORM layer between C# and relational DB.
/// NORMALIZATION: Tables map 1:1 to entities; FK relationships enforce referential integrity.
/// See docs/04-database-sql.md for raw SQL equivalents and indexing strategy.
/// </summary>
public class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // INDEX: Email lookup on every login — must be indexed
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // INDEX: Product search by category — composite-friendly
        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.CategoryId, p.IsActive });

        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(o => o.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderItem>()
            .Property(oi => oi.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Slug)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId);

        base.OnModelCreating(modelBuilder);
    }
}
