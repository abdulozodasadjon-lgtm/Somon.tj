namespace Domain.Interfaces;

using Domain.Entities;
using Domain.Filters;

public interface ICategoryRepo
{
    Task<List<Category>> GetAllAsync(CategoryFilter filter, CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Category> AddAsync(Category entity, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Category entity, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasDependenciesAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}
