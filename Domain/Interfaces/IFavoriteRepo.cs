using Domain.Entities;

namespace Domain.Interfaces;

public interface IFavoriteRepo
{
    Task<List<Favorite>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Favorite?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Favorite> AddAsync(Favorite favorite, CancellationToken cancellationToken = default);
    Task UpdateAsync(Favorite favorite, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
