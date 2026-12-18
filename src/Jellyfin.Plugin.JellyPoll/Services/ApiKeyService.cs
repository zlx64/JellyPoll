using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Jellyfin.Plugin.JellyPoll.Data;

namespace Jellyfin.Plugin.JellyPoll.Services;

/// <summary>
/// JellyPoll's own API key for the read-only integration API (used by the Telegram bot).
/// There is at most one key: generating a new one replaces the old one. The key is a random
/// 256-bit value, stored so admins can copy it from the settings page at any time. Unlike a
/// Jellyfin API key, it can only read poll titles and standings.
/// </summary>
public sealed class ApiKeyService
{
    /// <summary>Prefix that makes the key recognizable (e.g. in secret scanners and logs).</summary>
    public const string KeyPrefix = "jp_";

    /// <summary>HTTP header that carries the key.</summary>
    public const string HeaderName = "X-JellyPoll-Key";

    private static readonly TimeSpan LastUsedResolution = TimeSpan.FromMinutes(5);

    private readonly IApiKeyStore _store;
    private readonly Func<DateTimeOffset> _clock;

    public ApiKeyService(IApiKeyStore store)
        : this(store, () => DateTimeOffset.UtcNow)
    {
    }

    internal ApiKeyService(IApiKeyStore store, Func<DateTimeOffset> clock)
    {
        _store = store;
        _clock = clock;
    }

    /// <summary>Generates the key, replacing (and so revoking) any existing one.</summary>
    public ApiKeyRow Generate(Guid createdBy)
    {
        var row = new ApiKeyRow
        {
            Key = KeyPrefix + Base64Url(RandomNumberGenerator.GetBytes(32)),
            CreatedBy = createdBy,
            CreatedAt = Format(_clock())
        };
        _store.Replace(row);
        return row;
    }

    /// <summary>The current key, or null when there is none.</summary>
    public ApiKeyRow? Current() => _store.Get();

    /// <summary>Removes the key. Returns false when there was none.</summary>
    public bool Revoke() => _store.Delete();

    /// <summary>True when <paramref name="key"/> is the current JellyPoll API key. Records when it was last used.</summary>
    public bool Validate(string? key)
    {
        key = key?.Trim();
        if (string.IsNullOrEmpty(key) || !key.StartsWith(KeyPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var row = _store.Get();
        if (row is null)
        {
            return false;
        }

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(row.Key)))
        {
            return false;
        }

        // Write "last used" at most every few minutes so a busy bot does not write on every request.
        var now = _clock();
        if (row.LastUsedAt is null
            || !DateTimeOffset.TryParse(row.LastUsedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var last)
            || now - last >= LastUsedResolution)
        {
            _store.SetLastUsed(row.Key, Format(now));
        }

        return true;
    }

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Format(DateTimeOffset t)
        => t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
