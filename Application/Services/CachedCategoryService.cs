using System.Text.Json;
using Application.DTOs;
using Application.Interfaces;
using Domain.Filters;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Caches category reads. Every key contains a version that changes on each write,
/// so one write invalidates all cached filter combinations at once.
/// A cache outage is logged and falls back to the inner service.
/// </summary>
public class CachedCategoryService(
    ICategoryService inner,
    IDistributedCache cache,
    ILogger<CachedCategoryService> logger) : ICategoryService
{
    public const string VersionKey = "categories:version";

    private static readonly DistributedCacheEntryOptions EntryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    public async Task<List<CategoryDto>> GetAllAsync(
        CategoryFilter filter,
        CancellationToken cancellationToken = default)
        => (await GetOrLoadAsync(
            $"list:{JsonSerializer.Serialize(filter)}",
            async () => (List<CategoryDto>?)await inner.GetAllAsync(filter, cancellationToken),
            cancellationToken))!;

    public Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => GetOrLoadAsync($"id:{id}", () => inner.GetByIdAsync(id, cancellationToken), cancellationToken);

    public async Task<CategoryDto?> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default)
    {
        var created = await inner.CreateAsync(dto, cancellationToken);
        if (created is not null) await InvalidateAsync();
        return created;
    }

    public async Task<bool> UpdateAsync(int id, CategoryDto dto, CancellationToken cancellationToken = default)
    {
        var updated = await inner.UpdateAsync(id, dto, cancellationToken);
        if (updated) await InvalidateAsync();
        return updated;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await inner.DeleteAsync(id, cancellationToken);
        if (deleted) await InvalidateAsync();
        return deleted;
    }

    public Task<bool> HasDependenciesAsync(int id, CancellationToken cancellationToken = default)
        => inner.HasDependenciesAsync(id, cancellationToken);

    private async Task<T?> GetOrLoadAsync<T>(
        string key,
        Func<Task<T?>> load,
        CancellationToken cancellationToken) where T : class
    {
        string? versionedKey = null;
        try
        {
            var version = await cache.GetStringAsync(VersionKey, cancellationToken);
            if (version is null)
            {
                version = Guid.NewGuid().ToString("N");
                await cache.SetStringAsync(VersionKey, version, cancellationToken);
            }

            versionedKey = $"categories:{version}:{key}";
            var cached = await cache.GetStringAsync(versionedKey, cancellationToken);
            if (cached is not null) return JsonSerializer.Deserialize<T>(cached);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Category cache read failed; using the database.");
            versionedKey = null;
        }

        var value = await load();
        if (value is null || versionedKey is null) return value;

        try
        {
            await cache.SetStringAsync(
                versionedKey, JsonSerializer.Serialize(value), EntryOptions, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Category cache write failed.");
        }

        return value;
    }

    // Not cancellable: the database write has already been committed.
    private async Task InvalidateAsync()
    {
        try
        {
            await cache.SetStringAsync(VersionKey, Guid.NewGuid().ToString("N"));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Category cache invalidation failed; entries may be stale for 5 minutes.");
        }
    }
}
