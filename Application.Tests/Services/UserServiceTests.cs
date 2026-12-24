using Application.DTOs;
using Application.Services;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepo> _repo = new();
    private readonly UserService _service;

    public UserServiceTests() => _service = new UserService(_repo.Object);

    [Fact]
    public async Task GetAllAsync_MapsIds()
    {
        _repo.Setup(r => r.GetAllAsync(default)).ReturnsAsync([new User { Id = 1 }, new User { Id = 2 }]);

        var result = await _service.GetAllAsync();

        Assert.Equal([1, 2], result.Select(u => u.Id));
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync((User?)null);

        Assert.Null(await _service.GetByIdAsync(1));
    }

    [Fact]
    public async Task GetByIdAsync_Exists_ReturnsDto()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(new User { Id = 1 });

        Assert.Equal(1, (await _service.GetByIdAsync(1))!.Id);
    }

    [Fact]
    public async Task CreateAsync_ReturnsCreatedId()
    {
        _repo.Setup(r => r.AddAsync(It.IsAny<User>(), default)).ReturnsAsync(new User { Id = 11 });

        var result = await _service.CreateAsync(new UserDto());

        Assert.Equal(11, result.Id);
    }

    [Fact]
    public async Task UpdateAsync_Missing_ReturnsFalse()
    {
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync((User?)null);

        Assert.False(await _service.UpdateAsync(1, new UserDto()));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<User>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_Exists_CallsRepoAndReturnsTrue()
    {
        var user = new User { Id = 1 };
        _repo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(user);

        Assert.True(await _service.UpdateAsync(1, new UserDto()));
        _repo.Verify(r => r.UpdateAsync(user, default), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToRepo()
    {
        _repo.Setup(r => r.DeleteAsync(1, default)).ReturnsAsync(true);

        Assert.True(await _service.DeleteAsync(1));
    }
}
