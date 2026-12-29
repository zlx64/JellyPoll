using System.Text;
using Jellyfin.Plugin.JellyPoll.Library;
using Xunit;

namespace Jellyfin.Plugin.JellyPoll.Tests;

public sealed class ImdbRatingLookupTests : IDisposable
{
    private readonly string _path = Path.Join(Path.GetTempPath(), $"jellypoll-{Guid.NewGuid():N}.idx");

    public void Dispose() => File.Delete(_path);

    private void WriteIndex(string magic = "IMDBRIDX", uint version = 1, uint? count = null)
    {
        (uint Id, byte Rating)[] rows = [(1, 57), (266697, 82), (482599, 52), (9288776, 70), (30000000, 100)];
        using var w = new BinaryWriter(File.Create(_path));
        w.Write(Encoding.ASCII.GetBytes(magic));
        w.Write(version);
        w.Write(count ?? (uint)rows.Length);
        foreach (var r in rows) w.Write(r.Id);
        foreach (var r in rows) w.Write(r.Rating);
        foreach (var _ in rows) w.Write(1000u);
    }

    [Theory]
    [InlineData("tt0000001", 5.7)]
    [InlineData("tt0266697", 8.2)]
    [InlineData("tt0482599", 5.2)]
    [InlineData("tt9288776", 7.0)]
    [InlineData("tt30000000", 10.0)]
    public void Finds_rating(string imdbId, double expected)
    {
        WriteIndex();
        Assert.Equal(expected, ImdbRatingLookup.ReadRating(_path, imdbId));
    }

    [Theory]
    [InlineData("tt0000002")]
    [InlineData("tt4000000000")]
    [InlineData("tt99999999999")]
    [InlineData("nm0000001")]
    [InlineData("tt")]
    [InlineData("tt-1")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_or_invalid_id_has_no_rating(string? imdbId)
    {
        WriteIndex();
        Assert.Null(ImdbRatingLookup.ReadRating(_path, imdbId));
    }

    [Fact]
    public void Missing_index_has_no_rating() => Assert.Null(ImdbRatingLookup.ReadRating(_path, "tt0266697"));

    [Fact]
    public void Unknown_format_or_damaged_index_has_no_rating()
    {
        WriteIndex(magic: "SOMEFILE");
        Assert.Null(ImdbRatingLookup.ReadRating(_path, "tt0266697"));
        WriteIndex(version: 2);
        Assert.Null(ImdbRatingLookup.ReadRating(_path, "tt0266697"));
        WriteIndex(count: 6);
        Assert.Null(ImdbRatingLookup.ReadRating(_path, "tt0266697"));
        File.WriteAllBytes(_path, [1, 2, 3]);
        Assert.Null(ImdbRatingLookup.ReadRating(_path, "tt0266697"));
    }
}
