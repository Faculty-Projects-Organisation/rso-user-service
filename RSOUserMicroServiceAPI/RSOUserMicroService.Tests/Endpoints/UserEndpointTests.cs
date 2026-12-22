using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RSO.Core.AdModels;
using RSO.Core.BL;
using RSO.Core.UserModels;
using Xunit;

namespace RSOUserMicroService.Tests.Endpoints;

public class UserEndpointTests : IClassFixture<UserApiFactory>
{
    private readonly HttpClient _client;

    public UserEndpointTests(UserApiFactory factory) => _client = factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    [Theory]
    [InlineData("/hello")]
    [InlineData("/users/hello")]
    public async Task GreetingRoutesPreserved(string route)
    {
        Assert.Equal("Hello from user service.", await _client.GetStringAsync(route, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task EmptyLoginRejected()
    {
        var response = await _client.PostAsJsonAsync("/users/api/login", new { emailOrUsername = "", password = "" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ValidLoginReturnsToken()
    {
        var response = await _client.PostAsJsonAsync("/users/api/login", new { emailOrUsername = "test", password = "test-only" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("fake-local-token", await response.Content.ReadFromJsonAsync<string>(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidLoginRejected()
    {
        var response = await _client.PostAsJsonAsync("/users/api/login", new { emailOrUsername = "unknown", password = "bad-test-password" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationDetectsExistingName()
    {
        var response = await _client.PostAsJsonAsync("/users/api/register", new { userName="test",userEmail="test@example.invalid",userPassword="test-only",userAddress="test",userZipCode="1000" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ExistingUserResponseDoesNotIncludePassword()
    {
        var json = await _client.GetStringAsync("/users/api/1", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(1, doc.RootElement.GetProperty("id").GetInt32());
        Assert.False(doc.RootElement.TryGetProperty("userPassword", out _));
    }

    [Fact]
    public async Task MissingUserReturnsBadRequest()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/users/api/999", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task DevelopmentOpenApiContainsLoginAndUserRoutes()
    {
        using var doc = JsonDocument.Parse(await _client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken));
        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/users/api/login", out _));
        Assert.True(paths.TryGetProperty("/users/api/{id}", out _));
    }

    [Fact]
    public async Task HealthRouteWorksWithoutExternalChecks()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/users/api/health", TestContext.Current.CancellationToken)).StatusCode);
    }
}

public sealed class UserApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:UserServicesRSOdB"] = "Host=127.0.0.1;Port=1;Database=fake;Username=fake;Password=fake;Timeout=1",
                ["JwtSecurityTokenConfiguration:Issuer"] = "local-test",
                ["JwtSecurityTokenConfiguration:Audience"] = "local-test",
                ["JwtSecurityTokenConfiguration:SecretKey"] = "local-test-only-not-a-real-secret-32-bytes",
                ["CrossEndpointsFunctionalityConfiguration:GetAdsByUserIdEndpoint"] = "http://127.0.0.1:1",
                ["CrossEndpointsFunctionalityConfiguration:DeleteAdsByUserIdEndpoint"] = "http://127.0.0.1:1"
            }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUserLogic>();
            services.AddSingleton<IUserLogic, FakeUserLogic>();
            services.PostConfigure<HealthCheckServiceOptions>(options => options.Registrations.Clear());
        });
    }
}

public sealed class FakeUserLogic : IUserLogic
{
    private static User TestUser => new() { UserId = 1, UserName = "test", UserEmail = "test@example.invalid",
        UserPassword = "test-only", UserAddress = "test", UserZipCode = "1000", UserCity = "local",
        RegisteredOn = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

    public Task<string?> GetCityFromZipCodeAsync(string userZipCode) => Task.FromResult<string?>("local");
    public Task<bool> DeleteUserAsync(int userId) => Task.FromResult(userId == 1);
    public string? GetJwtToken(User existingUser) => existingUser is not null ? "fake-local-token" : null;
    public Task<List<User>> GetAllUsersAsync() => Task.FromResult(new List<User> { TestUser });
    public Task<User> GetUserByIdAsync(int id) => Task.FromResult(id == 1 ? TestUser : null!);
    public User GetUserByUsernameOrEmailAndPassword(string emailOrUsername, string password) =>
        emailOrUsername == "test" && password == "test-only" ? TestUser : null!;
    public Task<List<Ad>?> GetUsersAdsAsync(int userId) => Task.FromResult<List<Ad>?>([]);
    public Task<bool> IsEmailUniqueAsync(string userEmail) => Task.FromResult(true);
    public Task<bool> IsUserNameUniqueAsync(string userName) => Task.FromResult(true);
    public Task<User> RegisterUserAsync(User newUser) => Task.FromResult(newUser);
    public Task<bool> UpdateUserAsync(User user) => Task.FromResult(true);
    public Task<bool> UpdateUserDataAsync(User userData) => Task.FromResult(true);
    public Task<bool> UsernameOrEmailAlreadyTakenAsync(string userName, string email) => Task.FromResult(userName == "test");
    public List<Ad> GetUsersAdsByRPC(int userId) => [];
}

public class GrpcDemoTests
{
    [Fact]
    public async Task JsonTranscodingGreetsLocally()
    {
        using var factory = new WebApplicationFactory<UserService.Program>();
        using var client = factory.CreateClient();
        using var json = JsonDocument.Parse(await client.GetStringAsync("/v1/greeter/Local", TestContext.Current.CancellationToken));
        Assert.Equal("Hello Local", json.RootElement.GetProperty("message").GetString());
    }
}
