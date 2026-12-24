using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Domain.Filters;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Application.Tests.Services;

public class CachedCategoryServiceTests
{
    private readonly Mock<ICategoryService> _inner = new();
    private readonly CachedCategoryService _service;

    public CachedCategoryServiceTests()
    {
        _service = Create(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
        _inner.Setup(s => s.GetByIdAsync(1, default)).ReturnsAsync(new CategoryDto { Id = 1, Name = "Cars" });
        _inner.Setup(s => s.GetAllAsync(It.IsAny<CategoryFilter>(), default))
            .ReturnsAsync([new CategoryDto { Id = 1, Name = "Cars" }]);
    }

    private CachedCategoryService Create(IDistributedCache cache)
        => new(_inner.Object, cache, NullLogger<CachedCategoryService>.Instance);

    [Fact]
    public async Task GetByIdAsync_SecondCall_IsServedFromCache()
    {
        await _service.GetByIdAsync(1);
        var second = await _service.GetByIdAsync(1);

        Assert.Equal("Cars", second!.Name);
        _inner.Verify(s => s.GetByIdAsync(1, default), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_IsNotCached()
    {
        Assert.Null(await _service.GetByIdAsync(2));
        Assert.Null(await _service.GetByIdAsync(2));

        _inner.Verify(s => s.GetByIdAsync(2, default), Times.Exactly(2));
    }

    [Fact]
    public async Task GetAllAsync_CachesEachFilterSeparately()
    {
        await _service.GetAllAsync(new CategoryFilter { Search = "a" });
        await _service.GetAllAsync(new CategoryFilter { Search = "a" });
        await _service.GetAllAsync(new CategoryFilter { Search = "b" });

        _inner.Verify(s => s.GetAllAsync(It.IsAny<CategoryFilter>(), default), Times.Exactly(2));
    }

    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task SuccessfulWrite_InvalidatesCache(string operation)
    {
        var dto = new CategoryDto { Name = "New" };
        _inner.Setup(s => s.CreateAsync(dto, default)).ReturnsAsync(dto);
        _inner.Setup(s => s.UpdateAsync(1, dto, default)).ReturnsAsync(true);
        _inner.Setup(s => s.DeleteAsync(1, default)).ReturnsAsync(true);
        await _service.GetAllAsync(new CategoryFilter());

        switch (operation)
        {
            case "create": await _service.CreateAsync(dto); break;
            case "update": await _service.UpdateAsync(1, dto); break;
            default: await _service.DeleteAsync(1); break;
        }

        await _service.GetAllAsync(new CategoryFilter());
        _inner.Verify(s => s.GetAllAsync(It.IsAny<CategoryFilter>(), default), Times.Exactly(2));
    }

    [Fact]
    public async Task FailedWrite_KeepsCache()
    {
        await _service.GetByIdAsync(1);
        await _service.UpdateAsync(1, new CategoryDto { Name = "New" });
        await _service.GetByIdAsync(1);

        _inner.Verify(s => s.GetByIdAsync(1, default), Times.Once);
    }

    [Fact]
    public async Task CacheOutage_FallsBackToInnerService()
    {
        // A strict mock without setups throws on every call.
        var service = Create(new Mock<IDistributedCache>(MockBehavior.Strict).Object);
        _inner.Setup(s => s.DeleteAsync(1, default)).ReturnsAsync(true);

        Assert.Equal("Cars", (await service.GetByIdAsync(1))!.Name);
        Assert.True(await service.DeleteAsync(1));
    }
}
