using System.Buffers.Binary;
using System.Globalization;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyPoll.Library;

/// <summary>
/// IMDb scores from the optional "IMDb Ratings" plugin
/// (https://github.com/voc0der/jellyfin-plugin-imdb-ratings).
/// </summary>
/// <remarks>
/// That plugin also writes its scores into CommunityRating, but Jellyfin doesn't record where a
/// CommunityRating came from: titles the plugin couldn't match keep their TMDb score. So the score is
/// read from the index file the plugin maintains, which holds IMDb scores only. Without the plugin (or
/// its index, which its "Apply Ratings During Library Scans" setting controls) there is simply no score.
/// </remarks>
public sealed class ImdbRatingLookup
{
    internal static readonly Guid ImdbRatingsPluginId = new("f5a3c7e1-9b2d-4f6a-8e0c-1d3b5a7c9e2f");

    // Index layout, little-endian: "IMDBRIDX", uint32 version, uint32 count, then three arrays of
    // `count` entries: uint32 ids (ascending), byte ratings (score * 10), uint32 votes.
    private const int HeaderSize = 16;
    private const uint SupportedVersion = 1;

    private readonly IPluginManager _pluginManager;
    private readonly string _indexPath;
    private readonly ILogger<ImdbRatingLookup> _logger;

    public ImdbRatingLookup(IPluginManager pluginManager, IApplicationPaths paths, ILogger<ImdbRatingLookup> logger)
    {
        _pluginManager = pluginManager;
        _indexPath = Path.Join(paths.DataPath, "imdb-ratings-cache", "title.ratings.idx");
        _logger = logger;
    }

    /// <summary>The title's IMDb score, or null when the plugin isn't running or doesn't know the title.</summary>
    public double? GetRating(string? imdbId)
    {
        // The index file can outlive the plugin, so an uninstalled or disabled plugin must be ruled out first.
        if (_pluginManager.GetPlugin(ImdbRatingsPluginId)?.Manifest.Status != PluginStatus.Active)
        {
            return null;
        }

        try
        {
            return ReadRating(_indexPath, imdbId);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not read the IMDb Ratings plugin's index at {Path}", _indexPath);
            return null;
        }
    }

    /// <summary>Binary search directly in the file, so the ~15 MB index is never loaded into memory.</summary>
    internal static double? ReadRating(string indexPath, string? imdbId)
    {
        if (imdbId is null
            || !imdbId.StartsWith("tt", StringComparison.Ordinal)
            || !uint.TryParse(imdbId.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            || !File.Exists(indexPath))
        {
            return null;
        }

        // Share everything: the plugin replaces this file while the server is running.
        using var file = File.OpenHandle(indexPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        Span<byte> header = stackalloc byte[HeaderSize];
        if (RandomAccess.Read(file, header, 0) != HeaderSize
            || !header[..8].SequenceEqual("IMDBRIDX"u8)
            || BinaryPrimitives.ReadUInt32LittleEndian(header[8..]) != SupportedVersion)
        {
            return null;
        }

        long count = BinaryPrimitives.ReadUInt32LittleEndian(header[12..]);
        if (RandomAccess.GetLength(file) != HeaderSize + (count * 9))
        {
            return null;
        }

        Span<byte> buffer = stackalloc byte[4];
        long low = 0;
        long high = count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            if (RandomAccess.Read(file, buffer, HeaderSize + (middle * 4)) != 4)
            {
                return null;
            }

            var candidate = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
            if (candidate == id)
            {
                return RandomAccess.Read(file, buffer[..1], HeaderSize + (count * 4) + middle) == 1
                    ? buffer[0] / 10d
                    : null;
            }

            if (candidate < id)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return null;
    }
}
