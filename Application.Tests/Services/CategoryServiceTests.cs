using Application.DTOs;
using Application.Services;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Tests.Services;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepo> _repo = new();
    private readonly CategoryService _service;

    public CategoryServiceTests() => _service = new CategoryService(_repo.Object);

    [Fact]
    public async Task GetAllAsync_MapsEntitiesToDtos()
    {
        var parent = new Category { Id = 1, Name = "Electronics", Description = "" };
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CategoryFilter>(), default))
            .ReturnsAsync([
                parent,
                new Category { Id = 2, Name = "Phones", Description = "d", ParentCategoryId = 1, ParentCategory = parent }
            ]);

        var result = await _service.GetAllAsync(new CategoryFilter());

        Assert.Equal(2, result.Count);
        Assert.Null(result[0].ParentCategoryName);
        Assert.Equal("Electronics", result[1].ParentCategoryName);
        Assert.Equal(1, result[1].ParentCategoryId);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        _repo.Setup(r => r.GetByIdAsync(9, default)).ReturnsAsync((Category?)null);

        Assert.Null(await _service.GetByIdAsync(9));
    }

    [Fact]
    public async Task CreateAsync_WithoutParent_CreatesTrimmedCategory()
    {
        Category? saved = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<Category>(), default))
            .Callback<Category, CancellationToken>((c, _) => { saved = c; c.Id = 10; })
            .ReturnsAsync((Category c, CancellationToken _) => c);

        var result = await _service.CreateAsync(new CategoryDto { Name = "  Cars ", Description = " Auto " });

        Assert.NotNull(result);
        Assert.Equal(10, result!.Id);
        Assert.Equal("Cars", saved!.Name);
        Assert.Equal("Auto", saved.Description);
    }

    [Fact]
    public async Task CreateAsync_ParentMissing_ReturnsNull()
    {
        _repo.Setup(r => r.GetByIdAsync(5, default)).ReturnsAsync((Category?)null);

        var result = await _service.CreateAsync(new CategoryDto { Name = "Cars", ParentCategoryId = 5 });

        Assert.Null(result);
        _repo.Verify(r => r.AddAsync(It.IsAny<Category>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_Missing_ReturnsFalse()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync((Category?)null);

        Assert.False(await _service.UpdateAsync(1, new CategoryDto { Name = "X" }));
    }

    [Fact]
    public async Task UpdateAsync_ParentIsItself_ReturnsFalse()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default))
            .ReturnsAsync(new Category { Id = 1, Name = "A", Description = "" });

        var result = await _service.UpdateAsync(1, new CategoryDto { Name = "A", ParentCategoryId = 1 });

        Assert.False(result);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Category>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_IndirectCycle_ReturnsFalse()
    {
        // 1 -> parent 2 would create a cycle because 2 already has parent 1.
        _repo.Setup(r => r.GetByIdAsync(1, default))
            .ReturnsAsync(new Category { Id = 1, Name = "A", Description = "" });
        _repo.Setup(r => r.GetByIdAsync(2, default))
            .ReturnsAsync(new Category { Id = 2, Name = "B", Description = "", ParentCategoryId = 1 });

        var result = await _service.UpdateAsync(1, new CategoryDto { Name = "A", ParentCategoryId = 2 });

        Assert.False(result);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Category>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ValidParent_UpdatesCategory()
    {
        var entity = new Category { Id = 1, Name = "Old", Description = "" };
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(entity);
        _repo.Setup(r => r.GetByIdAsync(3, default))
            .ReturnsAsync(new Category { Id = 3, Name = "Root", Description = "" });
        _repo.Setup(r => r.UpdateAsync(entity, default)).ReturnsAsync(true);

        var result = await _service.UpdateAsync(1, new CategoryDto { Name = " New ", Description = " D ", ParentCategoryId = 3 });

        Assert.True(result);
        Assert.Equal("New", entity.Name);
        Assert.Equal("D", entity.Description);
        Assert.Equal(3, entity.ParentCategoryId);
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToRepo()
    {
        _repo.Setup(r => r.DeleteAsync(4, default)).ReturnsAsync(true);

        Assert.True(await _service.DeleteAsync(4));
        _repo.Verify(r => r.DeleteAsync(4, default), Times.Once);
    }

    [Fact]
    public async Task HasDependenciesAsync_DelegatesToRepo()
    {
        _repo.Setup(r => r.HasDependenciesAsync(4, default)).ReturnsAsync(true);

        Assert.True(await _service.HasDependenciesAsync(4));
    }
}
