using Application.DTOs;

namespace Application.Interfaces;

public interface IFavoriteService
{
    Task<List<FavoriteDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<FavoriteDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<FavoriteDto> CreateAsync(FavoriteDto dto, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, FavoriteDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
