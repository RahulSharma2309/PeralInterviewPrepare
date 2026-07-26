using PearlShop.Api.Application.DTOs;
using PearlShop.Api.Application.Interfaces;
using PearlShop.Api.Domain.Interfaces;

namespace PearlShop.Api.Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(ProductQuery query, CancellationToken ct = default)
    {
        var products = await _unitOfWork.Products.SearchAsync(query.Search, query.CategoryId, ct);

        return products
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _unitOfWork.Products.GetByIdWithCategoryAsync(id, ct);
        return product is null ? null : MapToDto(product);
    }

    private static ProductDto MapToDto(Domain.Entities.Product p) =>
        new(p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.Category?.Name ?? "", p.IsActive);
}
