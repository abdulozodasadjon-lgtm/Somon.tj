using Domain.Entities;
using Domain.Filters;

namespace Domain.Interfaces;

public interface IProductRepo
{
    public Task<bool> AddProduct(Product product);
    Task<(List<Product> Products, int TotalCount)> GetProducts(ProductFilter filter);
    Task<Product?> GetProduct(int id);
    Task<bool> CategoryExists(int categoryId);
    Task<bool> UserExists(int userId);
    public Task<bool> UpdateProduct(Product product);
    public Task<bool> DeleteProduct(int id);
    Task<int> DeactivateCreatedBefore(DateTime cutoffUtc, CancellationToken cancellationToken = default);
}
