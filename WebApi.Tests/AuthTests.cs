using System.Net;
using System.Net.Http.Json;

namespace WebApi.Tests;

public class AuthTests
{
    private static object Credentials(string email, string password = ApiFactory.Password) => new { email, password };

    [Fact]
    public async Task Register_ThenLogin_IgnoresEmailCase()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateUserAsync("User@Test.local");

        var login = await client.PostAsJsonAsync("/api/auth/login", Credentials("user@test.LOCAL"));

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateUserAsync("user@test.local");

        var response = await client.PostAsJsonAsync("/api/auth/register", Credentials("user@test.local"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_ShortPassword_ReturnsBadRequest()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", Credentials("user@test.local", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.AdminEmail, "wrong-password-1")]
    [InlineData("nobody@test.local", ApiFactory.Password)]
    public async Task Login_WrongCredentials_ReturnsUnauthorized(string email, string password)
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", Credentials(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_OverRateLimit_ReturnsTooManyRequests()
    {
        using var factory = new ApiFactory { AuthPermitsPerMinute = 2 };
        var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", Credentials("nobody@test.local"));
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(
            [HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests],
            statuses);
    }
}
