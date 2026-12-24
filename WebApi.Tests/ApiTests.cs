using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.DTOs;
using Application.Interfaces;
using Domain.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.Tests;

public class ApiTests
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/health/ready")]
    public async Task Health_IsPublic(string path)
    {
        using var factory = new ApiFactory();

        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Users_AreVisibleOnlyToAdmin()
    {
        using var factory = new ApiFactory();
        var user = await factory.CreateUserAsync("user@test.local");
        var admin = await factory.CreateAdminAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Categories_CreateAfterCachedRead_IsVisibleImmediately()
    {
        using var factory = new ApiFactory();
        var admin = await factory.CreateAdminAsync();
        Assert.Empty((await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!);

        (await admin.PostAsJsonAsync("/api/categories", new { name = "Cars", description = "" }))
            .EnsureSuccessStatusCode();

        Assert.Single((await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!);
    }

    [Fact]
    public async Task Reviews_InvalidRating_ReturnsBadRequest()
    {
        using var factory = new ApiFactory();
        var user = await factory.CreateUserAsync("user@test.local");

        var response = await user.PostAsJsonAsync("/api/reviews", new { rating = 6, comment = "ok" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Favorites_OfAnotherUser_AreNotVisible()
    {
        using var factory = new ApiFactory();
        var owner = await factory.CreateUserAsync("owner@test.local");
        var stranger = await factory.CreateUserAsync("stranger@test.local");
        var categoryId = await factory.AddCategoryAsync("Cars");
        (await owner.PostAsJsonAsync("/api/products", new
        {
            categoryId, title = "Car", description = "Good", price = 1, city = "Dushanbe", address = "Rudaki 1"
        })).EnsureSuccessStatusCode();
        var created = await owner.PostAsJsonAsync("/api/favorites", new { productId = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(created.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(created.Headers.Location)).StatusCode);
    }

    [Fact]
    public async Task UnhandledException_ReturnsProblemDetailsWithoutInternals()
    {
        var service = new Mock<ICategoryService>();
        service.Setup(s => s.GetAllAsync(It.IsAny<CategoryFilter>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret detail"));
        using var factory = new ApiFactory
        {
            ConfigureServices = services => services.AddScoped(_ => service.Object)
        };

        var response = await factory.CreateClient().GetAsync("/api/categories");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(500, JsonDocument.Parse(body).RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("secret detail", body);
    }
}
