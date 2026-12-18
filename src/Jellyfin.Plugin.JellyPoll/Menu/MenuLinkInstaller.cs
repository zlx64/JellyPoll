using System.Text.Json;
using System.Text.Json.Nodes;
using MediaBrowser.Common.Configuration;

namespace Jellyfin.Plugin.JellyPoll.Menu;

/// <summary>
/// Adds/removes the "Jelly Polls" entry in the web client's config.json menuLinks
/// (doc 06 §4). Creates a one-time backup before first write.
/// </summary>
public sealed class MenuLinkInstaller
{
    public const string MenuName = "Jelly Polls";
    public const string MenuUrl = "/JellyPoll/Web/";
    public const string MenuIcon = "how_to_vote";

    private readonly Func<string> _webPath;

    public MenuLinkInstaller(IApplicationPaths applicationPaths)
        : this(() => applicationPaths.WebPath)
    {
    }

    private MenuLinkInstaller(Func<string> webPath)
    {
        _webPath = webPath;
    }

    /// <summary>For tests: an installer that works on config.json inside <paramref name="webPath"/>.</summary>
    public static MenuLinkInstaller ForWebPath(string webPath) => new(() => webPath);

    public string WebConfigPath => Path.Combine(_webPath(), "config.json");

    /// <summary>Installs or removes the menu link. Returns true when the entry is present afterwards.</summary>
    /// <exception cref="FileNotFoundException">config.json does not exist.</exception>
    /// <exception cref="InvalidOperationException">config.json is not a valid JSON object.</exception>
    public bool SetMenuLink(bool install)
    {
        var path = WebConfigPath;
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Web client config.json not found at " + path);
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject
                ?? throw new InvalidOperationException("config.json is not a JSON object");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("config.json is not valid JSON: " + ex.Message, ex);
        }

        if (root["menuLinks"] is not JsonArray menuLinks)
        {
            if (!install)
            {
                return false; // nothing to remove
            }

            if (root["menuLinks"] is not null)
            {
                throw new InvalidOperationException("config.json has a menuLinks value that is not an array");
            }

            menuLinks = new JsonArray();
            root["menuLinks"] = menuLinks;
        }

        var existingIndex = FindIndex(menuLinks);

        if (existingIndex >= 0)
        {
            if (install)
            {
                if (menuLinks[existingIndex]?["name"]?.GetValue<string>() == MenuName)
                {
                    return true; // already installed
                }

                menuLinks[existingIndex]!["name"] = MenuName; // rename entry from the previous display name
            }
            else
            {
                menuLinks.RemoveAt(existingIndex);
            }
        }
        else if (install)
        {
            // Best-effort backup: a read-only directory (common in Docker) must not block
            // the write itself — config.json may still be writable even if the folder isn't.
            try
            {
                BackupOnce(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // no backup — continue
            }

            menuLinks.Add(new JsonObject
            {
                ["name"] = MenuName,
                ["url"] = MenuUrl,
                ["icon"] = MenuIcon
            });
        }
        else
        {
            return false; // already absent
        }

        WriteAtomically(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return install;
    }

    /// <summary>
    /// Writes via a temp file + replace so a crash mid-write cannot leave a truncated
    /// config.json. Falls back to a direct write when the directory itself is read-only
    /// but the file is writable (common with Docker bind mounts).
    /// </summary>
    private static void WriteAtomically(string path, string contents)
    {
        var temp = path + ".jellypoll.tmp";
        try
        {
            File.WriteAllText(temp, contents);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            File.WriteAllText(path, contents);
            return;
        }

        try
        {
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(temp);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // best effort
            }

            throw;
        }
    }

    public bool IsInstalled()
    {
        var path = WebConfigPath;
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path));
            return FindIndex(root?["menuLinks"] as JsonArray) >= 0;
        }
        catch
        {
            return false;
        }
    }

    private static int FindIndex(JsonArray? menuLinks)
    {
        if (menuLinks is null)
        {
            return -1;
        }

        for (var i = 0; i < menuLinks.Count; i++)
        {
            if (menuLinks[i]?["url"]?.GetValue<string>() == MenuUrl)
            {
                return i;
            }
        }

        return -1;
    }

    private void BackupOnce(string path)
    {
        var backup = path + ".jellypoll.bak";
        if (!File.Exists(backup))
        {
            File.Copy(path, backup);
        }
    }
}
