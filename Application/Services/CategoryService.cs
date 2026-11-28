using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepo _repository;
    public CategoryService(ICategoryRepo repository) => _repository = repository;

    public async Task<List<CategoryDto>> GetAllAsync(CategoryFilter filter, CancellationToken cancellationToken = default)
        => (await _repository.GetAllAsync(filter, cancellationToken)).Select(ToDto).ToList();

    public async Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<CategoryDto?> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ParentCategoryId.HasValue
            && await _repository.GetByIdAsync(dto.ParentCategoryId.Value, cancellationToken) is null)
        {
            return null;
        }

        var entity = await _repository.AddAsync(new Category
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            ParentCategoryId = dto.ParentCategoryId
        }, cancellationToken);
        return ToDto(entity);
    }

    public async Task<bool> UpdateAsync(int id, CategoryDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null || await HasCycleAsync(id, dto.ParentCategoryId, cancellationToken)) return false;

        if (dto.ParentCategoryId.HasValue
            && await _repository.GetByIdAsync(dto.ParentCategoryId.Value, cancellationToken) is null)
        {
            return false;
        }

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description.Trim();
        entity.ParentCategoryId = dto.ParentCategoryId;
        return await _repository.UpdateAsync(entity, cancellationToken);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => _repository.DeleteAsync(id, cancellationToken);

    public Task<bool> HasDependenciesAsync(int id, CancellationToken cancellationToken = default)
        => _repository.HasDependenciesAsync(id, cancellationToken);

    private async Task<bool> HasCycleAsync(int categoryId, int? parentId, CancellationToken cancellationToken)
    {
        while (parentId.HasValue)
        {
            if (parentId.Value == categoryId) return true;
            var parent = await _repository.GetByIdAsync(parentId.Value, cancellationToken);
            if (parent is null) return false;
            parentId = parent.ParentCategoryId;
        }

        return false;
    }

    private static CategoryDto ToDto(Category category)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            ParentCategoryId = category.ParentCategoryId,
            ParentCategoryName = category.ParentCategory?.Name
        };
    }
}
