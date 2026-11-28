using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepo _repository;
    public UserService(IUserRepo repository) => _repository = repository;

    public async Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => (await _repository.GetAllAsync(cancellationToken)).Select(x => new UserDto { Id = x.Id }).ToList();

    public async Task<UserDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        return entity is null ? null : new UserDto { Id = entity.Id };
    }

    public async Task<UserDto> CreateAsync(UserDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.AddAsync(new User { Id = dto.Id }, cancellationToken);
        return new UserDto { Id = entity.Id };
    }

    public async Task<bool> UpdateAsync(int id, UserDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null) return false;
        entity.Id = id;
        await _repository.UpdateAsync(entity, cancellationToken);
        return true;
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => _repository.DeleteAsync(id, cancellationToken);
}
