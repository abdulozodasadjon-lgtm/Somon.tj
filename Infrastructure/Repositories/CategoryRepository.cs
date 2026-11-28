namespace Infrastructure.Repositories;

using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class CategoryRepository : ICategoryRepo
{
    private readonly AppDbContext _context;

    public CategoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Category>> GetAllAsync(CategoryFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Categories.AsNoTracking().Include(category => category.ParentCategory).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.Trim().ToLower();
            query = query.Where(category => category.Name.ToLower().Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(filter.Description))
        {
            var description = filter.Description.Trim().ToLower();
            query = query.Where(category => category.Description.ToLower().Contains(description));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(category =>
                category.Name.ToLower().Contains(search)
                || category.Description.ToLower().Contains(search));
        }

        if (filter.ParentCategoryId.HasValue)
        {
            query = query.Where(category => category.ParentCategoryId == filter.ParentCategoryId.Value);
        }

        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        return query.OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Categories.AsNoTracking()
            .Include(category => category.ParentCategory)
            .FirstOrDefaultAsync(category => category.Id == id, cancellationToken);
    }

    public async Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);
        return category;
    }

    public async Task<bool> UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Categories
            .FirstOrDefaultAsync(item => item.Id == category.Id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.Name = category.Name;
        existing.Description = category.Description;
        existing.ParentCategoryId = category.ParentCategoryId;
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories.FindAsync([id], cancellationToken);
        if (category is null || await HasDependenciesAsync(id, cancellationToken))
        {
            return false;
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> HasDependenciesAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Products.AnyAsync(product => product.CategoryId == id, cancellationToken)
            || await _context.Categories.AnyAsync(category => category.ParentCategoryId == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Categories.AnyAsync(category => category.Id == id, cancellationToken);
    }
}
