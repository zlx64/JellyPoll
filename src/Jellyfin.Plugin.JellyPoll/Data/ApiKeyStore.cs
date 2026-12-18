using Dapper;

namespace Jellyfin.Plugin.JellyPoll.Data;

/// <summary>The JellyPoll API key and when it was created and last used.</summary>
public sealed class ApiKeyRow
{
    public string Key { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string? LastUsedAt { get; set; }
}

/// <summary>Persistence for the single JellyPoll API key (schema v4).</summary>
public interface IApiKeyStore
{
    /// <summary>The current key, or null when none was generated.</summary>
    ApiKeyRow? Get();

    /// <summary>Stores the key, replacing any existing one.</summary>
    void Replace(ApiKeyRow key);

    /// <summary>Removes the key. Returns false when there was none.</summary>
    bool Delete();

    /// <summary>Records a use, only if <paramref name="key"/> is still the current key.</summary>
    void SetLastUsed(string key, string at);
}

public sealed class SqliteApiKeyStore : IApiKeyStore
{
    private readonly Db _db;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public SqliteApiKeyStore(Db db)
    {
        _db = db;
    }

    public ApiKeyRow? Get()
    {
        using var conn = _db.Open();
        var raw = conn.QuerySingleOrDefault<Raw>(
            "SELECT api_key AS Key, created_by AS CreatedBy, created_at AS CreatedAt, last_used_at AS LastUsedAt " +
            "FROM api_key WHERE slot = 1;");
        return raw is null ? null : new ApiKeyRow
        {
            Key = raw.Key,
            CreatedBy = Guid.Parse(raw.CreatedBy),
            CreatedAt = raw.CreatedAt,
            LastUsedAt = raw.LastUsedAt
        };
    }

    public void Replace(ApiKeyRow key) => Write(conn => conn.Execute(
        "INSERT OR REPLACE INTO api_key (slot, api_key, created_by, created_at, last_used_at) VALUES (1, @key, @by, @at, NULL);",
        new { key = key.Key, by = key.CreatedBy.ToString(), at = key.CreatedAt }));

    public bool Delete() => Write(conn => conn.Execute("DELETE FROM api_key;")) > 0;

    public void SetLastUsed(string key, string at) => Write(conn => conn.Execute(
        "UPDATE api_key SET last_used_at = @at WHERE slot = 1 AND api_key = @key;", new { at, key }));

    private int Write(Func<Microsoft.Data.Sqlite.SqliteConnection, int> action)
    {
        _writeLock.Wait();
        try
        {
            using var conn = _db.Open();
            return action(conn);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private sealed class Raw
    {
        public string Key { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public string CreatedAt { get; set; } = string.Empty;
        public string? LastUsedAt { get; set; }
    }
}
