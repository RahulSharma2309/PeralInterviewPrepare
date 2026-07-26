using Microsoft.EntityFrameworkCore;
using PearlShop.Api.Domain.Entities;
using PearlShop.Api.Domain.Interfaces;
using PearlShop.Api.Infrastructure.Data;

namespace PearlShop.Api.Infrastructure.Repositories;

/// <summary>
/// GENERIC REPOSITORY: Shared CRUD — DRY for all entities.
/// Interview: "Generic repo for common ops; specialized repos for complex queries."
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ShopDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(ShopDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await DbSet.FindAsync([id], ct);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default) =>
        await DbSet.AsNoTracking().ToListAsync(ct);

    public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await DbSet.AddAsync(entity, ct);
        return entity;
    }

    public virtual Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        DbSet.Update(entity);
        return Task.CompletedTask;
    }

    public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await GetByIdAsync(id, ct);
        if (entity is not null)
            DbSet.Remove(entity);
    }
}

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ShopDbContext context) : base(context) { }

    /// <summary>
    /// SQL equivalent in database/scripts/02-queries.sql — JOIN + WHERE + LIKE
    /// AsNoTracking: read-only query — no change tracking overhead (performance)
    /// </summary>
    public async Task<IReadOnlyList<Product>> SearchAsync(string? term, int? categoryId, CancellationToken ct = default)
    {
        var query = Context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive);

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term));

        return await query.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<Product?> GetByIdWithCategoryAsync(int id, CancellationToken ct = default) =>
        await Context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
}

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ShopDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Order>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        await Context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);

    public async Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken ct = default) =>
        await Context.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
}

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(ShopDbContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await Context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
}
