
using Application.DTOs;
using Application.Interfaces;
using Application.Responses;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Services;

public class ProductService(IProductRepo repo) : IProductService
{
    private readonly IProductRepo _repo = repo;

    // CREATE
    public async Task<ApiResponse<bool>> AddProductAsync(ProductDto product)
    {
        if (product is null
            || string.IsNullOrWhiteSpace(product.Title)
            || string.IsNullOrWhiteSpace(product.Description)
            || string.IsNullOrWhiteSpace(product.City)
            || string.IsNullOrWhiteSpace(product.Address)
            || product.Price <= 0)
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Title, description, city, address, and a positive price are required.",
                Data = false
            };
        }

        if (!await _repo.CategoryExists(product.CategoryId))
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Category not found.",
                Data = false
            };
        }

        if (!await _repo.UserExists(product.UserId))
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "User not found.",
                Data = false
            };
        }

        var prod = new Product
        {
            CategoryId = product.CategoryId,
            UserId = product.UserId,
            Title = product.Title.Trim(),
            Description = product.Description.Trim(),
            Price = product.Price,
            City = product.City.Trim(),
            Address = product.Address.Trim(),
            IsActive = true
        };

        var added = await _repo.AddProduct(prod);

        return new ApiResponse<bool>
        {
            IsSuccess = added,
            Message = added
                ? "Product added successfully."
                : "Product was not added.",
            Data = added
        };
    }

    // READ ALL + SEARCH + PAGINATION
    public async Task<PagedResponse<List<Product>>> GetProductsAsync(
        ProductFilter filter)
    {
        var pageNumber = Math.Max(filter.PageNumber, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var normalizedFilter = new ProductFilter
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            Search = filter.Search?.Trim(),
            Title = filter.Title?.Trim(),
            Description = filter.Description?.Trim(),
            City = filter.City?.Trim(),
            Address = filter.Address?.Trim(),
            CategoryId = filter.CategoryId,
            UserId = filter.UserId,
            Price = filter.Price,
            MinPrice = filter.MinPrice,
            MaxPrice = filter.MaxPrice,
            IsActive = filter.IsActive,
            SortBy = filter.SortBy,
            Descending = filter.Descending
        };

        var (products, totalCount) =
            await _repo.GetProducts(normalizedFilter);

        return new PagedResponse<List<Product>>
        {
            Data = products,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // READ BY ID
    public async Task<ApiResponse<Product>> GetProductAsync(int id)
    {
        if (id <= 0)
        {
            return new ApiResponse<Product>
            {
                IsSuccess = false,
                Message = "Invalid product ID.",
                Data = null
            };
        }

        var product = await _repo.GetProduct(id);

        return new ApiResponse<Product>
        {
            IsSuccess = product is not null,
            Message = product is not null
                ? "Product found."
                : "Product not found.",
            Data = product
        };
    }

    // UPDATE
    public async Task<ApiResponse<bool>> UpdateProductAsync(
        int id, ProductDto product)
    {
        if (id <= 0)
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Invalid product ID.",
                Data = false
            };
        }

        if (product is null
            || string.IsNullOrWhiteSpace(product.Title)
            || string.IsNullOrWhiteSpace(product.Description)
            || string.IsNullOrWhiteSpace(product.City)
            || string.IsNullOrWhiteSpace(product.Address)
            || product.Price <= 0)
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Title, description, city, address, and a positive price are required.",
                Data = false
            };
        }

        var existingProduct = await _repo.GetProduct(id);

        if (existingProduct is null)
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Product not found.",
                Data = false
            };
        }

        if (!await _repo.CategoryExists(product.CategoryId))
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Category not found.",
                Data = false
            };
        }

        if (!await _repo.UserExists(product.UserId))
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "User not found.",
                Data = false
            };
        }

        existingProduct.CategoryId = product.CategoryId;
        existingProduct.UserId = product.UserId;
        existingProduct.Title = product.Title.Trim();
        existingProduct.Description = product.Description.Trim();
        existingProduct.Price = product.Price;
        existingProduct.City = product.City.Trim();
        existingProduct.Address = product.Address.Trim();

        var updated = await _repo.UpdateProduct(existingProduct);

        return new ApiResponse<bool>
        {
            IsSuccess = updated,
            Message = updated
                ? "Product updated successfully."
                : "Product was not updated.",
            Data = updated
        };
    }

    // DELETE
    public async Task<ApiResponse<bool>> DeleteProductAsync(int id)
    {
        if (id <= 0)
        {
            return new ApiResponse<bool>
            {
                IsSuccess = false,
                Message = "Invalid product ID.",
                Data = false
            };
        }

        var deleted = await _repo.DeleteProduct(id);

        return new ApiResponse<bool>
        {
            IsSuccess = deleted,
            Message = deleted
                ? "Product deleted successfully."
                : "Product not found.",
            Data = deleted
        };
    }
}
