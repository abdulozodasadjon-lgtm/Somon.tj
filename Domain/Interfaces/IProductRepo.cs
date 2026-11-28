namespace Domain.Interfaces;

using Domain.Entities;
using Domain.Filters;

public interface IProductRepo
{
    Task<(List<Product> Products, int TotalCount)> GetProducts(ProductFilter filter);
    Task<Product?> GetProduct(int id);
    Task<bool> CategoryExists(int categoryId);
    Task<bool> UserExists(int userId);
    Task<bool> AddProduct(Product product);
    Task<bool> UpdateProduct(Product product);
    Task<bool> DeleteProduct(int id);
}
