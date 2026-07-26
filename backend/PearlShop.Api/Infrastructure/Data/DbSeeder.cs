using Microsoft.EntityFrameworkCore;
using PearlShop.Api.Domain.Entities;
using PearlShop.Api.Infrastructure.Data;

namespace PearlShop.Api.Infrastructure.Data;

/// <summary>
/// Seeds sample data for local development and interview demos.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ShopDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Categories.AnyAsync()) return;

        var electronics = new Category { Name = "Electronics", Slug = "electronics" };
        var books = new Category { Name = "Books", Slug = "books" };
        var home = new Category { Name = "Home & Kitchen", Slug = "home-kitchen" };

        context.Categories.AddRange(electronics, books, home);
        await context.SaveChangesAsync();

        context.Products.AddRange(
            new Product { Name = "Wireless Headphones", Description = "Noise-cancelling over-ear headphones", Price = 149.99m, StockQuantity = 50, CategoryId = electronics.Id },
            new Product { Name = "Mechanical Keyboard", Description = "RGB mechanical keyboard with Cherry MX switches", Price = 89.99m, StockQuantity = 30, CategoryId = electronics.Id },
            new Product { Name = "USB-C Hub", Description = "7-in-1 USB-C hub with HDMI and ethernet", Price = 49.99m, StockQuantity = 100, CategoryId = electronics.Id },
            new Product { Name = "Clean Code", Description = "A Handbook of Agile Software Craftsmanship by Robert Martin", Price = 34.99m, StockQuantity = 200, CategoryId = books.Id },
            new Product { Name = "Designing Data-Intensive Applications", Description = "By Martin Kleppmann", Price = 44.99m, StockQuantity = 75, CategoryId = books.Id },
            new Product { Name = "Coffee Maker", Description = "Programmable drip coffee maker 12-cup", Price = 59.99m, StockQuantity = 40, CategoryId = home.Id },
            new Product { Name = "Air Fryer", Description = "5.8QT digital air fryer", Price = 79.99m, StockQuantity = 25, CategoryId = home.Id }
        );

        context.Users.Add(new User
        {
            Email = "demo@pearlshop.com",
            FullName = "Demo User",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo@123"),
            Role = "Customer"
        });

        await context.SaveChangesAsync();
    }
}
