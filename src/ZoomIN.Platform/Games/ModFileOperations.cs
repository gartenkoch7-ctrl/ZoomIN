using System.IO.Compression;
using System.Text.Json;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// The file work in one game folder (ADR-0034): extract the loader without overwriting anything,
/// copy our mod, read and write the manifest, delete what a <see cref="ModRemovalPlan"/> names.
/// Every relative path is checked to stay inside the game folder. Errors are thrown to the caller.
/// </summary>
internal sealed class ModFileOperations
{
    private readonly string _root;

    public ModFileOperations(string gameFolder)
    {
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameFolder)) + Path.DirectorySeparatorChar;
    }

    /// <summary>
    /// Extracts every ZIP entry that does not exist yet; adds each file it writes to
    /// <paramref name="written"/> before writing, so a failed write is removed too. Returns the
    /// number of entries skipped (unsafe or already there).
    /// </summary>
    public int ExtractLoader(string zip, List<string> written)
    {
        var skipped = 0;
        using var archive = ZipFile.OpenRead(zip);
        foreach (var entry in archive.Entries)
        {
            if (entry.Name.Length == 0)
            {
                continue;
            }

            var relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
            if (Inside(relative) is not { } target || File.Exists(target) || Directory.Exists(target))
            {
                skipped++;
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            written.Add(relative);
            entry.ExtractToFile(target, overwrite: false);
        }

        return skipped;
    }

    /// <summary>Copies our mod to Mods\ (ours by name, so a copy from an older ZoomIN is replaced).</summary>
    public void CopyMod(string source, GameInfo game, List<string> written)
    {
        var relative = ModFolderLayout.ModFile(game);
        var target = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        written.Add(relative);
        File.Copy(source, target, overwrite: true);
    }

    public bool HasLoader() =>
        File.Exists(Path.Combine(_root, ModFolderLayout.LoaderProxy)) || Directory.Exists(Path.Combine(_root, ModFolderLayout.LoaderFolder));

    /// <summary>Those of the relative paths that exist now, as file or folder.</summary>
    public List<string> Existing(IEnumerable<string> relatives) =>
        relatives.Where(relative => Inside(relative) is { } path && (File.Exists(path) || Directory.Exists(path))).ToList();

    public bool HasManifest() => File.Exists(Path.Combine(_root, ModFolderLayout.ManifestFile));

    /// <summary>The manifest, or null if there is none; throws <see cref="JsonException"/> if it is broken.</summary>
    public ModInstallManifest? ReadManifest()
    {
        var path = Path.Combine(_root, ModFolderLayout.ManifestFile);
        return File.Exists(path)
            ? JsonSerializer.Deserialize(File.ReadAllText(path), GamesJsonContext.Default.ModInstallManifest)
            : null;
    }

    public void WriteManifest(ModInstallManifest manifest) =>
        WriteAtomically(ModFolderLayout.ManifestFile, JsonSerializer.Serialize(manifest, GamesJsonContext.Default.ModInstallManifest));

    /// <summary>Temp file + move: a reader (the mod) never sees half a file.</summary>
    public void WriteAtomically(string relative, string json)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        try
        {
            File.WriteAllText(temp, json);
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            // No stray ".tmp" in the game folder; the caller sees the original error.
            File.Delete(temp);
            throw;
        }
    }

    /// <summary>Deletes what the plan names, in its order; returns the number of files deleted.</summary>
    public int Remove(ModRemovalPlan plan)
    {
        var deleted = 0;
        foreach (var file in plan.Files)
        {
            if (Inside(file) is { } path && File.Exists(path))
            {
                File.Delete(path);
                deleted++;
            }
        }

        foreach (var directory in plan.Folders)
        {
            if (Inside(directory) is { } path && Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }

        foreach (var directory in plan.FoldersIfEmpty)
        {
            if (Inside(directory) is { } path && Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
            {
                Directory.Delete(path);
            }
        }

        return deleted;
    }

    // The full path of a relative entry, or null if it is unsafe or would leave the game folder.
    private string? Inside(string relative)
    {
        if (!ModFolderLayout.IsSafeRelative(relative))
        {
            return null;
        }

        var full = Path.GetFullPath(Path.Combine(_root, relative));
        return full.StartsWith(_root, StringComparison.OrdinalIgnoreCase) && full.Length > _root.Length ? full : null;
    }
}
