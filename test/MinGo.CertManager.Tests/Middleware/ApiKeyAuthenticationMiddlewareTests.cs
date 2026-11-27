using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MinGo.CertManager.Application.Services;
using MinGo.CertManager.Core.Services;
using MinGo.CertManager.Infrastructure.Data;
using MinGo.CertManager.Infrastructure.Repositories;
using MinGo.CertManager.Web.Middleware;

namespace MinGo.CertManager.Tests.Middleware;

public class ApiKeyAuthenticationMiddlewareTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly ServiceProvider _serviceProvider;
    private bool _nextCalled;

    public ApiKeyAuthenticationMiddlewareTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);

        var services = new ServiceCollection();
        services.AddSingleton(_db);
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddScoped<IPatRepository, PatRepository>();
        services.AddScoped<IApiKeyService, ApiKeyService>();
        services.AddScoped<IPatService, PatService>();
        _serviceProvider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
        _db.Dispose();
    }

    private async Task<(int StatusCode, string Body)> InvokeAsync(string? authorization, string path = "/api/external/certificates")
    {
        _nextCalled = false;

        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        if (authorization != null)
        {
            context.Request.Headers.Authorization = authorization;
        }

        var middleware = new ApiKeyAuthenticationMiddleware(
            _ => { _nextCalled = true; return Task.CompletedTask; },
            _serviceProvider);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, body);
    }

    private async Task<string> CreatePatAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatService>();
        var (token, _) = await service.CreatePatAsync("test", null);
        return token;
    }

    private async Task<string> CreateApiKeyAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
        var (key, _, _) = await service.CreateApiKeyAsync(1, "test", null);
        return key;
    }

    [Fact]
    public async Task ValidPat_ShouldPass()
    {
        var token = await CreatePatAsync();

        var (status, _) = await InvokeAsync($"Bearer {token}");

        Assert.True(_nextCalled);
        Assert.Equal(200, status);
    }

    [Fact]
    public async Task ValidApiKey_ShouldStillPass()
    {
        var key = await CreateApiKeyAsync();

        var (status, _) = await InvokeAsync($"ApiKey {key}");

        Assert.True(_nextCalled);
        Assert.Equal(200, status);
    }

    [Fact]
    public async Task InvalidPat_ShouldReturn401WithAuthInvalidPat()
    {
        var (status, body) = await InvokeAsync("Bearer mgp_" + new string('0', 40));

        Assert.False(_nextCalled);
        Assert.Equal(401, status);
        Assert.Contains("AUTH_INVALID_PAT", body);
    }

    [Fact]
    public async Task BearerWithApiKeyValue_ShouldNotPass()
    {
        var key = await CreateApiKeyAsync();

        var (status, body) = await InvokeAsync($"Bearer {key}");

        Assert.False(_nextCalled);
        Assert.Equal(401, status);
        Assert.Contains("AUTH_INVALID_PAT", body);
    }

    [Fact]
    public async Task ApiKeySchemeWithPatValue_ShouldNotPass()
    {
        var token = await CreatePatAsync();

        var (status, body) = await InvokeAsync($"ApiKey {token}");

        Assert.False(_nextCalled);
        Assert.Equal(401, status);
        Assert.Contains("AUTH_INVALID_API_KEY", body);
    }

    [Fact]
    public async Task MissingHeader_ShouldReturn401WithMissingApiKey()
    {
        var (status, body) = await InvokeAsync(null);

        Assert.False(_nextCalled);
        Assert.Equal(401, status);
        Assert.Contains("AUTH_MISSING_API_KEY", body);
    }

    [Fact]
    public async Task NonExternalApiPath_ShouldPassWithoutAuth()
    {
        var (status, _) = await InvokeAsync(null, "/api/other");

        Assert.True(_nextCalled);
        Assert.Equal(200, status);
    }
}