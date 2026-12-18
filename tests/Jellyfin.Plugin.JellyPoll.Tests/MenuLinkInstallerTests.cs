using System.Text.Json.Nodes;
using Jellyfin.Plugin.JellyPoll.Menu;
using Xunit;

namespace Jellyfin.Plugin.JellyPoll.Tests;

/// <summary>Menu link installer against a temp web folder.</summary>
public class MenuLinkInstallerTests : IDisposable
{
    private readonly string _dir;
    private readonly MenuLinkInstaller _installer;

    public MenuLinkInstallerTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "jellypoll-menulink-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _installer = MenuLinkInstaller.ForWebPath(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    private string ConfigPath => Path.Combine(_dir, "config.json");

    private JsonArray? MenuLinks() => JsonNode.Parse(File.ReadAllText(ConfigPath))?["menuLinks"] as JsonArray;

    [Fact]
    public void Install_Fresh_ReturnsTrueAndAddsEntry()
    {
        File.WriteAllText(ConfigPath, """{ "menuLinks": [] }""");

        Assert.True(_installer.SetMenuLink(true));

        var links = MenuLinks()!;
        Assert.Single(links);
        Assert.Equal(MenuLinkInstaller.MenuUrl, links[0]!["url"]!.GetValue<string>());
        Assert.True(_installer.IsInstalled());
        Assert.False(File.Exists(ConfigPath + ".jellypoll.tmp"));
    }

    [Fact]
    public void Install_Twice_StaysSingleEntry()
    {
        File.WriteAllText(ConfigPath, """{ "menuLinks": [] }""");

        Assert.True(_installer.SetMenuLink(true));
        Assert.True(_installer.SetMenuLink(true));

        Assert.Single(MenuLinks()!);
    }

    [Fact]
    public void Install_MissingMenuLinks_CreatesArray()
    {
        File.WriteAllText(ConfigPath, """{ "themes": [] }""");

        Assert.True(_installer.SetMenuLink(true));

        Assert.Single(MenuLinks()!);
        Assert.NotNull(JsonNode.Parse(File.ReadAllText(ConfigPath))!["themes"]);
    }

    [Fact]
    public void Remove_DeletesEntryAndReturnsFalse()
    {
        File.WriteAllText(ConfigPath, """{ "menuLinks": [ { "name": "Other", "url": "/x" } ] }""");
        _installer.SetMenuLink(true);

        Assert.False(_installer.SetMenuLink(false));

        var links = MenuLinks()!;
        Assert.Single(links);
        Assert.Equal("/x", links[0]!["url"]!.GetValue<string>());
        Assert.False(_installer.IsInstalled());
    }

    [Fact]
    public void Remove_WithoutMenuLinks_ReturnsFalseAndLeavesFileAlone()
    {
        const string json = """{ "themes": [] }""";
        File.WriteAllText(ConfigPath, json);

        Assert.False(_installer.SetMenuLink(false));
        Assert.Equal(json, File.ReadAllText(ConfigPath));
    }

    [Fact]
    public void InvalidJson_ThrowsInvalidOperation()
    {
        File.WriteAllText(ConfigPath, "{ not json");

        Assert.Throws<InvalidOperationException>(() => _installer.SetMenuLink(true));
    }

    [Fact]
    public void MissingFile_ThrowsFileNotFound()
    {
        Assert.Throws<FileNotFoundException>(() => _installer.SetMenuLink(true));
    }
}
