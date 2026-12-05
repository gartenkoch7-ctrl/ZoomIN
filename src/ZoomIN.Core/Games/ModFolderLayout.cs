namespace ZoomIN.Core.Games;

/// <summary>
/// Names inside a game folder with MelonLoader (ADR-0034), relative to the game folder. Pure
/// path building; the installer in Platform does the IO.
/// </summary>
public static class ModFolderLayout
{
    /// <summary>MelonLoader's proxy DLL that Windows loads into the game.</summary>
    public const string LoaderProxy = "version.dll";

    /// <summary>MelonLoader's own folder; it fills it with generated files at the first start.</summary>
    public const string LoaderFolder = "MelonLoader";

    public const string ModsFolder = "Mods";

    public const string UserDataFolder = "UserData";

    /// <summary>ZoomIN's own folder below UserData: install manifest and live config.</summary>
    public static string OwnFolder { get; } = Path.Combine(UserDataFolder, "ZoomIN");

    public static string ManifestFile { get; } = Path.Combine(OwnFolder, "install.json");

    /// <summary>Folders MelonLoader creates; removed with our loader only if nothing else is left in them.</summary>
    public static IReadOnlyList<string> LoaderDataFolders { get; } = [ModsFolder, "Plugins", "UserLibs", UserDataFolder];

    /// <summary>
    /// Files MelonLoader writes into UserData at the first start of the game. Removed with our own
    /// loader, so UserData can go if nothing else is left in it.
    /// </summary>
    public static IReadOnlyList<string> LoaderGeneratedFiles { get; } =
        [Path.Combine(UserDataFolder, "MelonPreferences.cfg"), Path.Combine(UserDataFolder, "Loader.cfg")];

    /// <summary>Where our mod goes, relative to the game folder.</summary>
    public static string ModFile(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return Path.Combine(ModsFolder, game.ModFileName);
    }

    /// <summary>The live config the mod polls, relative to the game folder.</summary>
    public static string ConfigFile(GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return Path.Combine(OwnFolder, game.ConfigFileName);
    }

    /// <summary>
    /// A plain relative path that stays inside the game folder: no drive, no root, no "..". Entries of
    /// a manifest or a ZIP that fail this are never written or deleted.
    /// </summary>
    public static bool IsSafeRelative(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        var parts = path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 && !parts.Any(part => part is "." or "..");
    }
}
