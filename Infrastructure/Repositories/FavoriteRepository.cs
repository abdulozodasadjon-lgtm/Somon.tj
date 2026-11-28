namespace Infrastructure.Repositories;

using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class FavoriteRepository : IFavoriteRepo
{
    private readonly AppDbContext _context;

    public FavoriteRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Favorite>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.Favorites.AsNoTracking().ToListAsync(cancellationToken);
    }

    public Task<Favorite?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Favorites.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Favorite> AddAsync(Favorite favorite, CancellationToken cancellationToken = default)
    {
        _context.Favorites.Add(favorite);
        await _context.SaveChangesAsync(cancellationToken);
        return favorite;
    }

    public async Task UpdateAsync(Favorite favorite, CancellationToken cancellationToken = default)
    {
        _context.Favorites.Update(favorite);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var favorite = await _context.Favorites.FindAsync([id], cancellationToken);
        if (favorite is null)
        {
            return false;
        }

        _context.Favorites.Remove(favorite);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
