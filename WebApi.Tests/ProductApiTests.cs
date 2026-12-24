using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Tests;

public class ProductApiTests
{
    private static object Product(int categoryId, string title = "Car", decimal price = 100, int userId = 0)
        => new { categoryId, userId, title, description = "Good", price, city = "Dushanbe", address = "Rudaki 1" };

    private static async Task<int> SeedProductAsync(ApiFactory factory, HttpClient owner)
    {
        var categoryId = await factory.AddCategoryAsync("Cars");
        (await owner.PostAsJsonAsync("/api/products", Product(categoryId))).EnsureSuccessStatusCode();
        return await factory.WithDbAsync(db => db.Products.Select(p => p.Id).SingleAsync());
    }

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/products", Product(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Invalid_ReturnsValidationProblem()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateUserAsync("user@test.local");

        var response = await client.PostAsJsonAsync("/api/products", Product(1, title: "", price: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Title", out _));
        Assert.True(errors.TryGetProperty("Price", out _));
    }

    [Fact]
    public async Task Create_ByUser_IgnoresForeignUserId()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateUserAsync("user@test.local");
        var adminId = await factory.WithDbAsync(db =>
            db.Users.Where(u => u.Email == ApiFactory.AdminEmail).Select(u => u.Id).SingleAsync());
        var categoryId = await factory.AddCategoryAsync("Cars");

        (await client.PostAsJsonAsync("/api/products", Product(categoryId, userId: adminId)))
            .EnsureSuccessStatusCode();

        var owner = await factory.WithDbAsync(db => db.Products.Select(p => p.User.Email).SingleAsync());
        Assert.Equal("user@test.local", owner);
    }

    [Fact]
    public async Task Get_ReturnsProductWithCategory_WithoutPasswordHash()
    {
        using var factory = new ApiFactory();
        var id = await SeedProductAsync(factory, await factory.CreateUserAsync("user@test.local"));

        var response = await factory.CreateClient().GetAsync($"/api/products/{id}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cars", JsonDocument.Parse(body).RootElement
            .GetProperty("data").GetProperty("category").GetProperty("name").GetString());
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAll_InvertedPriceRange_ReturnsBadRequest()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/api/products?minPrice=10&maxPrice=5");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDelete_ByStranger_AreForbidden()
    {
        using var factory = new ApiFactory();
        var id = await SeedProductAsync(factory, await factory.CreateUserAsync("owner@test.local"));
        var stranger = await factory.CreateUserAsync("stranger@test.local");

        var update = await stranger.PutAsJsonAsync($"/api/products/{id}", Product(1));
        var delete = await stranger.DeleteAsync($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Delete_ByOwner_RemovesProduct()
    {
        using var factory = new ApiFactory();
        var owner = await factory.CreateUserAsync("owner@test.local");
        var id = await SeedProductAsync(factory, owner);

        (await owner.DeleteAsync($"/api/products/{id}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/products/{id}")).StatusCode);
    }
}
