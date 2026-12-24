using Application.DTOs;
using Application.Services;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepo> _repo = new();
    private readonly ProductService _service;

    public ProductServiceTests() => _service = new ProductService(_repo.Object);

    private static ProductDto ValidDto() => new()
    {
        CategoryId = 1,
        UserId = 2,
        Title = "  iPhone 15  ",
        Description = " Good condition ",
        Price = 1000,
        City = " Dushanbe ",
        Address = " Rudaki 10 "
    };

    // ---------- AddProductAsync ----------

    [Fact]
    public async Task AddProductAsync_ValidProduct_AddsTrimmedActiveProduct()
    {
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(true);
        _repo.Setup(r => r.UserExists(2)).ReturnsAsync(true);
        Product? saved = null;
        _repo.Setup(r => r.AddProduct(It.IsAny<Product>()))
            .Callback<Product>(p => saved = p)
            .ReturnsAsync(true);

        var result = await _service.AddProductAsync(ValidDto());

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
        Assert.NotNull(saved);
        Assert.Equal("iPhone 15", saved!.Title);
        Assert.Equal("Good condition", saved.Description);
        Assert.Equal("Dushanbe", saved.City);
        Assert.Equal("Rudaki 10", saved.Address);
        Assert.True(saved.IsActive);
    }

    [Theory]
    [InlineData(null, "d", "c", "a", 10)]
    [InlineData("t", " ", "c", "a", 10)]
    [InlineData("t", "d", "", "a", 10)]
    [InlineData("t", "d", "c", null, 10)]
    [InlineData("t", "d", "c", "a", 0)]
    [InlineData("t", "d", "c", "a", -5)]
    public async Task AddProductAsync_InvalidInput_ReturnsFailureWithoutCallingRepo(
        string? title, string? description, string? city, string? address, decimal price)
    {
        var dto = new ProductDto
        {
            CategoryId = 1, UserId = 1, Title = title, Description = description,
            City = city, Address = address, Price = price
        };

        var result = await _service.AddProductAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.False(result.Data);
        _repo.Verify(r => r.AddProduct(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task AddProductAsync_CategoryMissing_ReturnsCategoryNotFound()
    {
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(false);

        var result = await _service.AddProductAsync(ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("Category not found.", result.Message);
        _repo.Verify(r => r.AddProduct(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task AddProductAsync_UserMissing_ReturnsUserNotFound()
    {
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(true);
        _repo.Setup(r => r.UserExists(2)).ReturnsAsync(false);

        var result = await _service.AddProductAsync(ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("User not found.", result.Message);
        _repo.Verify(r => r.AddProduct(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task AddProductAsync_RepoFails_ReturnsFailure()
    {
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(true);
        _repo.Setup(r => r.UserExists(2)).ReturnsAsync(true);
        _repo.Setup(r => r.AddProduct(It.IsAny<Product>())).ReturnsAsync(false);

        var result = await _service.AddProductAsync(ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("Product was not added.", result.Message);
    }

    // ---------- GetProductsAsync ----------

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-3, 500, 1, 100)]
    [InlineData(2, 20, 2, 20)]
    public async Task GetProductsAsync_NormalizesPaging(int page, int size, int expectedPage, int expectedSize)
    {
        ProductFilter? passed = null;
        _repo.Setup(r => r.GetProducts(It.IsAny<ProductFilter>()))
            .Callback<ProductFilter>(f => passed = f)
            .ReturnsAsync((new List<Product>(), 0));

        var result = await _service.GetProductsAsync(new ProductFilter { PageNumber = page, PageSize = size });

        Assert.Equal(expectedPage, result.PageNumber);
        Assert.Equal(expectedSize, result.PageSize);
        Assert.Equal(expectedPage, passed!.PageNumber);
        Assert.Equal(expectedSize, passed.PageSize);
    }

    [Fact]
    public async Task GetProductsAsync_TrimsSearchAndReturnsTotals()
    {
        ProductFilter? passed = null;
        var products = new List<Product> { new() { Id = 1 }, new() { Id = 2 } };
        _repo.Setup(r => r.GetProducts(It.IsAny<ProductFilter>()))
            .Callback<ProductFilter>(f => passed = f)
            .ReturnsAsync((products, 25));

        var result = await _service.GetProductsAsync(
            new ProductFilter { Search = "  phone ", City = " Khujand ", PageSize = 10 });

        Assert.Equal("phone", passed!.Search);
        Assert.Equal("Khujand", passed.City);
        Assert.Equal(2, result.Data.Count);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    // ---------- GetProductAsync ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetProductAsync_InvalidId_ReturnsFailure(int id)
    {
        var result = await _service.GetProductAsync(id);

        Assert.False(result.IsSuccess);
        Assert.Equal("Invalid product ID.", result.Message);
        _repo.Verify(r => r.GetProduct(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetProductAsync_Exists_ReturnsProduct()
    {
        var product = new Product { Id = 5, Title = "Car" };
        _repo.Setup(r => r.GetProduct(5)).ReturnsAsync(product);

        var result = await _service.GetProductAsync(5);

        Assert.True(result.IsSuccess);
        Assert.Same(product, result.Data);
    }

    [Fact]
    public async Task GetProductAsync_Missing_ReturnsNotFound()
    {
        _repo.Setup(r => r.GetProduct(5)).ReturnsAsync((Product?)null);

        var result = await _service.GetProductAsync(5);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Data);
        Assert.Equal("Product not found.", result.Message);
    }

    // ---------- UpdateProductAsync ----------

    [Fact]
    public async Task UpdateProductAsync_Valid_UpdatesExistingProduct()
    {
        var existing = new Product { Id = 7, Title = "Old" };
        _repo.Setup(r => r.GetProduct(7)).ReturnsAsync(existing);
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(true);
        _repo.Setup(r => r.UserExists(2)).ReturnsAsync(true);
        _repo.Setup(r => r.UpdateProduct(existing)).ReturnsAsync(true);

        var result = await _service.UpdateProductAsync(7, ValidDto());

        Assert.True(result.IsSuccess);
        Assert.Equal("iPhone 15", existing.Title);
        Assert.Equal(1000, existing.Price);
        Assert.Equal(1, existing.CategoryId);
        _repo.Verify(r => r.UpdateProduct(existing), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_InvalidId_ReturnsFailure()
    {
        var result = await _service.UpdateProductAsync(0, ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("Invalid product ID.", result.Message);
    }

    [Fact]
    public async Task UpdateProductAsync_Missing_ReturnsNotFound()
    {
        _repo.Setup(r => r.GetProduct(7)).ReturnsAsync((Product?)null);

        var result = await _service.UpdateProductAsync(7, ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("Product not found.", result.Message);
        _repo.Verify(r => r.UpdateProduct(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProductAsync_CategoryMissing_ReturnsFailure()
    {
        _repo.Setup(r => r.GetProduct(7)).ReturnsAsync(new Product { Id = 7 });
        _repo.Setup(r => r.CategoryExists(1)).ReturnsAsync(false);

        var result = await _service.UpdateProductAsync(7, ValidDto());

        Assert.False(result.IsSuccess);
        Assert.Equal("Category not found.", result.Message);
    }

    // ---------- DeleteProductAsync ----------

    [Fact]
    public async Task DeleteProductAsync_InvalidId_ReturnsFailure()
    {
        var result = await _service.DeleteProductAsync(-1);

        Assert.False(result.IsSuccess);
        _repo.Verify(r => r.DeleteProduct(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(true, "Product deleted successfully.")]
    [InlineData(false, "Product not found.")]
    public async Task DeleteProductAsync_ReturnsRepoResult(bool deleted, string message)
    {
        _repo.Setup(r => r.DeleteProduct(3)).ReturnsAsync(deleted);

        var result = await _service.DeleteProductAsync(3);

        Assert.Equal(deleted, result.IsSuccess);
        Assert.Equal(deleted, result.Data);
        Assert.Equal(message, result.Message);
    }
}
