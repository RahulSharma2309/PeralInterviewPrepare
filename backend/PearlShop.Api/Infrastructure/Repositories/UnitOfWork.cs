using PearlShop.Api.Domain.Interfaces;
using PearlShop.Api.Infrastructure.Data;

namespace PearlShop.Api.Infrastructure.Repositories;

/// <summary>
/// UNIT OF WORK PATTERN: Single transaction boundary across multiple repositories.
/// ACID: SaveChangesAsync commits atomically — all or nothing.
/// Interview: "One DbContext per request scope; UnitOfWork wraps it."
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly ShopDbContext _context;

    public UnitOfWork(ShopDbContext context)
    {
        _context = context;
        Products = new ProductRepository(context);
        Orders = new OrderRepository(context);
        Users = new UserRepository(context);
    }

    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public IUserRepository Users { get; }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        await _context.SaveChangesAsync(ct);

    public async ValueTask DisposeAsync() => await _context.DisposeAsync();
}
