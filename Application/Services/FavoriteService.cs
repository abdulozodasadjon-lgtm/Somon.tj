using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class FavoriteService : IFavoriteService
{
    private readonly IFavoriteRepo _repository;
    public FavoriteService(IFavoriteRepo repository) => _repository = repository;

    public async Task<List<FavoriteDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => (await _repository.GetAllAsync(cancellationToken)).Select(x => new FavoriteDto { Id = x.Id }).ToList();

    public async Task<FavoriteDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        return entity is null ? null : new FavoriteDto { Id = entity.Id };
    }

    public async Task<FavoriteDto> CreateAsync(FavoriteDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.AddAsync(new Favorite { Id = dto.Id }, cancellationToken);
        return new FavoriteDto { Id = entity.Id };
    }

    public async Task<bool> UpdateAsync(int id, FavoriteDto dto, CancellationToken cancellationToken = default)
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
