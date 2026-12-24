using Application.DTOs;
using Application.Services;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Tests.Services;

public class FavoriteServiceTests
{
    private readonly Mock<IFavoriteRepo> _repo = new();
    private readonly FavoriteService _service;

    public FavoriteServiceTests() => _service = new FavoriteService(_repo.Object);

    [Fact]
    public async Task GetAllAsync_MapsIds()
    {
        _repo.Setup(r => r.GetAllAsync(default)).ReturnsAsync([new Favorite { Id = 3 }]);

        var result = await _service.GetAllAsync();

        Assert.Equal(3, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync((Favorite?)null);

        Assert.Null(await _service.GetByIdAsync(1));
    }

    [Fact]
    public async Task CreateAsync_ReturnsCreatedId()
    {
        _repo.Setup(r => r.AddAsync(It.IsAny<Favorite>(), default)).ReturnsAsync(new Favorite { Id = 5 });

        Assert.Equal(5, (await _service.CreateAsync(new FavoriteDto())).Id);
    }

    [Fact]
    public async Task UpdateAsync_Missing_ReturnsFalse()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync((Favorite?)null);

        Assert.False(await _service.UpdateAsync(1, new FavoriteDto()));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Favorite>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_Exists_ReturnsTrue()
    {
        var fav = new Favorite { Id = 1 };
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(fav);

        Assert.True(await _service.UpdateAsync(1, new FavoriteDto()));
        _repo.Verify(r => r.UpdateAsync(fav, default), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToRepo()
    {
        _repo.Setup(r => r.DeleteAsync(2, default)).ReturnsAsync(true);

        Assert.True(await _service.DeleteAsync(2));
    }
}
