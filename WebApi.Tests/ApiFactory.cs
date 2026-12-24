using System.Net.Http.Headers;
using System.Net.Http.Json;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebApi.Controllers;

namespace WebApi.Tests;

/// <summary>Hosts the real API on an in-memory SQLite database; no external services needed.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string Password = "test-password-123";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public int AuthPermitsPerMinute { get; init; } = 1000;
    public Action<IServiceCollection>? ConfigureServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        // Not Development, so the developer's user secrets are never loaded.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Authentication:Jwt:Secret", new string('t', 32));
        builder.UseSetting("AdminBootstrap:Email", AdminEmail);
        builder.UseSetting("AdminBootstrap:Password", Password);
        builder.UseSetting("ConnectionStrings:Redis", "");
        builder.UseSetting("ListingExpiration:Enabled", "false");
        builder.UseSetting("RateLimiting:AuthPermitsPerMinute", AuthPermitsPerMinute.ToString());
        builder.UseSetting(
            "Serilog:WriteTo:File:Args:path",
            Path.Combine(Path.GetTempPath(), "somontj-tests", "test-.log"));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            ConfigureServices?.Invoke(services);
        });
    }

    public async Task<HttpClient> CreateUserAsync(string email)
    {
        var client = CreateClient();
        await AuthorizeAsync(client, "register", email);
        return client;
    }

    public async Task<HttpClient> CreateAdminAsync()
    {
        var client = CreateClient();
        await AuthorizeAsync(client, "login", AdminEmail);
        return client;
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task<int> AddCategoryAsync(string name) => WithDbAsync(async db =>
    {
        var category = new Category { Name = name, Description = "" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    });

    private static async Task AuthorizeAsync(HttpClient client, string action, string email)
    {
        var response = await client.PostAsJsonAsync($"/api/auth/{action}", new { email, password = Password });
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
