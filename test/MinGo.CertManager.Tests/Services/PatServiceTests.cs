using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MinGo.CertManager.Application.Services;
using MinGo.CertManager.Infrastructure.Data;
using MinGo.CertManager.Infrastructure.Repositories;

namespace MinGo.CertManager.Tests.Services;

public class PatServiceTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly PatService _service;

    public PatServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _service = new PatService(new PatRepository(_db));
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreatePatAsync_ShouldReturnMgpToken_AndStoreOnlyHash()
    {
        var (token, id) = await _service.CreatePatAsync("test", null);

        Assert.Matches("^mgp_[0-9a-f]{40}$", token);
        var stored = await _db.PersonalAccessTokens.SingleAsync(p => p.Id == id);
        Assert.Equal(Sha256Hex(token), stored.TokenHash);
        Assert.NotEqual(token, stored.TokenHash);
        Assert.Equal(1, stored.Status);
        Assert.Null(stored.ExpiresAt);
    }

    [Fact]
    public async Task ValidatePatAsync_ShouldPass_AndUpdateLastUsed()
    {
        var (token, id) = await _service.CreatePatAsync("test", DateTime.UtcNow.AddDays(1));

        Assert.True(await _service.ValidatePatAsync(token));

        var stored = await _db.PersonalAccessTokens.SingleAsync(p => p.Id == id);
        Assert.NotNull(stored.LastUsedAt);
    }

    [Fact]
    public async Task ValidatePatAsync_ShouldFail_WhenTokenUnknown()
    {
        await _service.CreatePatAsync("test", null);

        Assert.False(await _service.ValidatePatAsync("mgp_" + new string('0', 40)));
    }

    [Fact]
    public async Task ValidatePatAsync_ShouldFail_WhenDisabled()
    {
        var (token, id) = await _service.CreatePatAsync("test", null);

        Assert.True(await _service.DisablePatAsync(id));
        Assert.False(await _service.ValidatePatAsync(token));
    }

    [Fact]
    public async Task ValidatePatAsync_ShouldFail_WhenExpired()
    {
        var (token, _) = await _service.CreatePatAsync("test", DateTime.UtcNow.AddMinutes(-1));

        Assert.False(await _service.ValidatePatAsync(token));
    }

    [Fact]
    public async Task EnablePatAsync_ShouldRestoreValidity()
    {
        var (token, id) = await _service.CreatePatAsync("test", null);

        Assert.True(await _service.DisablePatAsync(id));
        Assert.True(await _service.EnablePatAsync(id));
        Assert.True(await _service.ValidatePatAsync(token));
    }

    [Fact]
    public async Task GetAllPatsAsync_ShouldMaskToken_AndNotExposePlaintext()
    {
        var (token, _) = await _service.CreatePatAsync("desc", null);

        var item = Assert.Single(await _service.GetAllPatsAsync());
        Assert.StartsWith("****", item.TokenMask);
        Assert.Equal(12, item.TokenMask.Length);
        Assert.NotEqual(token, item.TokenMask);
        Assert.Equal("desc", item.Description);
    }

    [Fact]
    public async Task DeletePatAsync_ShouldRevokeToken()
    {
        var (token, id) = await _service.CreatePatAsync("test", null);

        Assert.True(await _service.DeletePatAsync(id));
        Assert.False(await _service.ValidatePatAsync(token));
    }

    private static string Sha256Hex(string input)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }
}