namespace Application.Interfaces;

using Application.DTOs;
using Application.Responses;
using Domain.Entities;
using Domain.Filters;

public interface IProductService
{
    Task<ApiResponse<bool>> AddProductAsync(ProductDto product);
    Task<ApiResponse<bool>> DeleteProductAsync(int id);
    Task<ApiResponse<Product>> GetProductAsync(int id);
    Task<PagedResponse<List<Product>>> GetProductsAsync(ProductFilter filter);
    Task<ApiResponse<bool>> UpdateProductAsync(int id, ProductDto product);
}
