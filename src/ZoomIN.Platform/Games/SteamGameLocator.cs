using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// Finds a Steam game (ADR-0034): Steam's folder from HKCU\Software\Valve\Steam "SteamPath", the
/// libraries from steamapps\libraryfolders.vdf, and in them the app manifest
/// appmanifest_&lt;id&gt;.acf, whose "installdir" names the folder below steamapps\common.
/// </summary>
public sealed class SteamGameLocator : IGameLocator
{
    private const string SteamKey = @"Software\Valve\Steam";
    private readonly ILogger _log;
    private readonly Func<string?> _steamPath;

    public SteamGameLocator(ILogger<SteamGameLocator> log)
        : this(log, ReadSteamPath)
    {
    }

    /// <summary>For tests: a Steam folder of their own instead of the registry.</summary>
    internal SteamGameLocator(ILogger log, Func<string?> steamPath)
    {
        _log = log;
        _steamPath = steamPath;
    }

    public string? FindFolder(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        try
        {
            var steam = _steamPath();
            if (string.IsNullOrWhiteSpace(steam))
            {
                _log.GameNotFound(game.Id, "no Steam");
                return null;
            }

            var libraries = Libraries(Path.GetFullPath(steam));
            for (var i = 0; i < libraries.Count; i++)
            {
                if (GameFolderIn(libraries[i], game) is { } folder)
                {
                    _log.GameFound(game.Id, i, libraries.Count);
                    return folder;
                }
            }

            _log.GameNotFound(game.Id, "not in any library");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            _log.LibrariesUnreadable(game.Id, ex.GetType().Name);
        }

        return null;
    }

    // Steam's own folder first; libraryfolders.vdf normally lists it too.
    private static List<string> Libraries(string steam)
    {
        var libraries = new List<string> { steam };
        var list = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(list))
        {
            foreach (var path in SteamLibraryParser.LibraryPaths(File.ReadAllText(list)))
            {
                var full = Path.GetFullPath(path);
                if (!libraries.Contains(full, StringComparer.OrdinalIgnoreCase))
                {
                    libraries.Add(full);
                }
            }
        }

        return libraries;
    }

    private static string? GameFolderIn(string library, GameInfo game)
    {
        var manifest = Path.Combine(library, "steamapps", $"appmanifest_{game.SteamAppId}.acf");
        if (!File.Exists(manifest) || SteamLibraryParser.InstallDir(File.ReadAllText(manifest)) is not { } dir)
        {
            return null;
        }

        // An app manifest without the program (download unfinished, files deleted) does not count.
        var folder = Path.Combine(library, "steamapps", "common", dir);
        return File.Exists(Path.Combine(folder, game.Process)) ? folder : null;
    }

    private static string? ReadSteamPath()
    {
        using var key = Registry.CurrentUser.OpenSubKey(SteamKey);
        return key?.GetValue("SteamPath") as string;
    }
}
