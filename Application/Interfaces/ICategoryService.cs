using Application.DTOs;
using Domain.Filters;

namespace Application.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(CategoryFilter filter, CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoryDto?> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, CategoryDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasDependenciesAsync(int id, CancellationToken cancellationToken = default);
}
