using Jellyfin.Plugin.JellyPoll.Data;
using Jellyfin.Plugin.JellyPoll.Services;
using Xunit;

namespace Jellyfin.Plugin.JellyPoll.Tests;

/// <summary>The single JellyPoll API key: generation, replacement, validation, revocation (SQLite store).</summary>
public class ApiKeyTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "jellypoll-tests", Guid.NewGuid().ToString("N"));
    private readonly SqliteApiKeyStore _store;
    private DateTimeOffset _now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private readonly ApiKeyService _svc;
    private readonly Guid _admin = Guid.NewGuid();

    public ApiKeyTests()
    {
        var db = new Db(Path.Combine(_dir, "test.db"));
        new SqlitePollRepository(db).Initialize(); // runs the migrations, as in the plugin
        _store = new SqliteApiKeyStore(db);
        _svc = new ApiKeyService(_store, () => _now);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    [Fact]
    public void NoKeyByDefault()
    {
        Assert.Null(_svc.Current());
        Assert.False(_svc.Validate("jp_anything"));
        Assert.False(_svc.Revoke());
    }

    [Fact]
    public void Generate_ReturnsPrefixedRandomKey_ThatCanBeReadBack()
    {
        var key = _svc.Generate(_admin).Key;

        Assert.StartsWith("jp_", key);
        Assert.Equal(46, key.Length); // "jp_" + 43 base64url chars (256 bits)

        var stored = _store.Get()!;
        Assert.Equal(key, stored.Key);
        Assert.Equal(key, _svc.Current()!.Key);
        Assert.Equal(_admin, stored.CreatedBy);
        Assert.Equal("2026-12-18T12:00:00Z", stored.CreatedAt);
        Assert.Null(stored.LastUsedAt);
    }

    [Fact]
    public void Generate_Again_ReplacesTheKey_OldOneStopsWorking()
    {
        var first = _svc.Generate(_admin).Key;
        Assert.True(_svc.Validate(first));

        _now = _now.AddHours(1);
        var second = _svc.Generate(_admin).Key;

        Assert.NotEqual(first, second);
        Assert.False(_svc.Validate(first));
        Assert.True(_svc.Validate(second));
        Assert.Equal("2026-12-18T13:00:00Z", _svc.Current()!.CreatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("jp_wrong")]
    [InlineData("not-a-jellypoll-key")]
    public void Validate_RejectsWrongKeys(string? key)
    {
        _svc.Generate(_admin);
        Assert.False(_svc.Validate(key));
    }

    [Fact]
    public void Validate_RecordsLastUseAtMostEveryFewMinutes()
    {
        var key = _svc.Generate(_admin).Key;

        Assert.True(_svc.Validate(" " + key + " "));
        Assert.Equal("2026-12-18T12:00:00Z", _svc.Current()!.LastUsedAt);

        _now = _now.AddMinutes(1);
        Assert.True(_svc.Validate(key));
        Assert.Equal("2026-12-18T12:00:00Z", _svc.Current()!.LastUsedAt);

        _now = _now.AddMinutes(10);
        Assert.True(_svc.Validate(key));
        Assert.Equal("2026-12-18T12:11:00Z", _svc.Current()!.LastUsedAt);
    }

    [Fact]
    public void Generate_ResetsLastUsed()
    {
        var key = _svc.Generate(_admin).Key;
        _svc.Validate(key);

        _svc.Generate(_admin);

        Assert.Null(_svc.Current()!.LastUsedAt);
    }

    [Fact]
    public void Revoke_RemovesTheKey()
    {
        var key = _svc.Generate(_admin).Key;

        Assert.True(_svc.Revoke());

        Assert.Null(_svc.Current());
        Assert.False(_svc.Validate(key));
        Assert.False(_svc.Revoke());
    }
}
