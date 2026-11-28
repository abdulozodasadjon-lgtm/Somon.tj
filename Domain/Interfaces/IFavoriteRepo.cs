namespace Domain.Interfaces;

using Domain.Entities;

public interface IFavoriteRepo
{
    Task<List<Favorite>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Favorite?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Favorite> AddAsync(Favorite entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(Favorite entity, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
