using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ProductRepository(AppDbContext context) : IProductRepo
{
    public async Task<(List<Product> Products, int TotalCount)> GetProducts(ProductFilter filter)
    {
        IQueryable<Product> query = context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.User);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(product =>
                product.Title.ToLower().Contains(search)
                || product.Description.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var title = filter.Title.Trim().ToLower();
            query = query.Where(product => product.Title.ToLower().Contains(title));
        }

        if (!string.IsNullOrWhiteSpace(filter.Description))
        {
            var description = filter.Description.Trim().ToLower();
            query = query.Where(product => product.Description.ToLower().Contains(description));
        }

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim().ToLower();
            query = query.Where(product => product.City.ToLower().Contains(city));
        }

        if (!string.IsNullOrWhiteSpace(filter.Address))
        {
            var address = filter.Address.Trim().ToLower();
            query = query.Where(product => product.Address.ToLower().Contains(address));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == filter.CategoryId.Value);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(product => product.UserId == filter.UserId.Value);
        }

        if (filter.Price.HasValue)
        {
            query = query.Where(product => product.Price == filter.Price.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(product => product.Price >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(product => product.Price <= filter.MaxPrice.Value);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(product => product.IsActive == filter.IsActive.Value);
        }

        var totalCount = await query.CountAsync();
        var pageNumber = Math.Max(filter.PageNumber, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var skip = (int)Math.Min((long)(pageNumber - 1) * pageSize, int.MaxValue);

        query = (filter.SortBy.Trim().ToLower(), filter.Descending) switch
        {
            ("price", true) => query.OrderByDescending(product => product.Price).ThenBy(product => product.Id),
            ("price", false) => query.OrderBy(product => product.Price).ThenBy(product => product.Id),
            ("title", true) => query.OrderByDescending(product => product.Title).ThenBy(product => product.Id),
            ("title", false) => query.OrderBy(product => product.Title).ThenBy(product => product.Id),
            (_, true) => query.OrderByDescending(product => product.CreatedAt).ThenBy(product => product.Id),
            _ => query.OrderBy(product => product.CreatedAt).ThenBy(product => product.Id)
        };

        var products = await query.Skip(skip).Take(pageSize).ToListAsync();
        return (products, totalCount);
    }

    public Task<Product?> GetProduct(int id)
    {
        return context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.User)
            .FirstOrDefaultAsync(product => product.Id == id);
    }

    public Task<bool> CategoryExists(int categoryId)
        => context.Categories.AnyAsync(category => category.Id == categoryId);

    public Task<bool> UserExists(int userId)
        => context.Users.AnyAsync(user => user.Id == userId);

    public async Task<bool> AddProduct(Product product)
    {
        await context.Products.AddAsync(product);
        return await context.SaveChangesAsync() > 0;
    }

    public async Task<bool> UpdateProduct(Product product)
    {
        var existing = await context.Products.FirstOrDefaultAsync(item => item.Id == product.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Title = product.Title;
        existing.Description = product.Description;
        existing.Price = product.Price;
        existing.City = product.City;
        existing.Address = product.Address;
        existing.CategoryId = product.CategoryId;
        existing.UserId = product.UserId;
        existing.IsActive = product.IsActive;
        return await context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteProduct(int id)
    {
        var product = await context.Products.FirstOrDefaultAsync(item => item.Id == id);
        if (product is null)
        {
            return false;
        }

        context.Products.Remove(product);
        return await context.SaveChangesAsync() > 0;
    }

    public Task<int> DeactivateCreatedBefore(DateTime cutoffUtc, CancellationToken cancellationToken = default)
        => context.Products
            .Where(product => product.IsActive && product.CreatedAt < cutoffUtc)
            .ExecuteUpdateAsync(
                update => update.SetProperty(product => product.IsActive, false),
                cancellationToken);
}
