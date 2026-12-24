using Domain.Entities;
using Domain.Filters;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Tests;

public sealed class ProductRepositoryTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AppDbContext _db;
    private readonly ProductRepository _repository;

    public ProductRepositoryTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        var user = new User { Email = "u@test.local", PasswordHash = "x" };
        var category = new Category { Name = "All", Description = "" };
        _db.Products.AddRange(
            Create("Cheap phone", 100, "Khujand", 40),
            Create("Expensive phone", 900, "Dushanbe", 20),
            Create("Car", 5000, "Dushanbe", 1));
        _db.SaveChanges();
        _db.ChangeTracker.Clear();
        _repository = new ProductRepository(_db);

        Product Create(string title, decimal price, string city, int ageDays) => new()
        {
            Title = title, Price = price, City = city, Description = "", Address = "",
            CreatedAt = Now.AddDays(-ageDays), User = user, Category = category
        };
    }

    private async Task<string[]> TitlesAsync(ProductFilter filter)
        => (await _repository.GetProducts(filter)).Products.Select(p => p.Title).ToArray();

    [Fact]
    public async Task GetProducts_Default_ReturnsNewestFirst()
        => Assert.Equal(["Car", "Expensive phone", "Cheap phone"], await TitlesAsync(new ProductFilter()));

    [Fact]
    public async Task GetProducts_CombinesSearchCityAndPrice()
        => Assert.Equal(["Expensive phone"], await TitlesAsync(
            new ProductFilter { Search = "PHONE", City = "dushanbe", MinPrice = 500, MaxPrice = 1000 }));

    [Fact]
    public async Task GetProducts_SortsByPrice()
        => Assert.Equal(["Cheap phone", "Expensive phone", "Car"], await TitlesAsync(
            new ProductFilter { SortBy = "price", Descending = false }));

    [Fact]
    public async Task GetProducts_SecondPage_KeepsTotalCount()
    {
        var (products, total) = await _repository.GetProducts(new ProductFilter { PageNumber = 2, PageSize = 2 });

        Assert.Equal("Cheap phone", Assert.Single(products).Title);
        Assert.Equal(3, total);
    }

    [Fact]
    public async Task DeactivateCreatedBefore_HidesOnlyOldActiveProducts()
    {
        Assert.Equal(1, await _repository.DeactivateCreatedBefore(Now.AddDays(-30)));
        Assert.Equal(0, await _repository.DeactivateCreatedBefore(Now.AddDays(-30)));

        Assert.Equal(["Cheap phone"], await TitlesAsync(new ProductFilter { IsActive = false }));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
