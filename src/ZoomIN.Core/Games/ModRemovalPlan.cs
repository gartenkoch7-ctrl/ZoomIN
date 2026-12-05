namespace ZoomIN.Core.Games;

/// <summary>
/// What uninstalling deletes, relative to the game folder (ADR-0034), in this order: the files of
/// the manifest, then whole folders, then folders only if they are empty by then. Nothing else is
/// ever deleted; what was there before ZoomIN's loader (<see cref="ModInstallManifest.PreexistingPaths"/>) stays.
/// </summary>
/// <param name="Files">Files ZoomIN wrote (unsafe manifest entries are dropped).</param>
/// <param name="Folders">Folders deleted with everything inside: our own, and MelonLoader's if we installed it.</param>
/// <param name="FoldersIfEmpty">Folders MelonLoader creates; deleted only if empty after the steps before.</param>
public sealed record ModRemovalPlan(IReadOnlyList<string> Files, IReadOnlyList<string> Folders, IReadOnlyList<string> FoldersIfEmpty)
{
    public static ModRemovalPlan For(ModInstallManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var files = SafeFiles(manifest);
        if (!manifest.LoaderInstalledByZoomIN)
        {
            // Someone else's loader: only our files and our folder go; their folders stay even if empty.
            return new(files, [ModFolderLayout.OwnFolder], []);
        }

        // Our loader: also what it generated in UserData, so UserData can go once it is empty.
        var before = Preexisting(manifest);
        files.Add(ModFolderLayout.LoaderProxy);
        files.AddRange(ModFolderLayout.LoaderGeneratedFiles.Where(file => !before.Contains(file)));
        return new(
            files.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            [ModFolderLayout.LoaderFolder, ModFolderLayout.OwnFolder],
            NewDataFolders(before));
    }

    /// <summary>
    /// What a failed install removes again. Without an earlier install (<paramref name="previous"/>
    /// null): the files it wrote, MelonLoader\ if it extracted the loader (it was not there before),
    /// ZoomIN's folder, and the loader's data folders it created, if empty. Over an earlier install
    /// (even with an unreadable manifest): only files that are new, never ZoomIN's folder with the
    /// earlier manifest, and not our mod file, which the install replaces in place and which is ours anyway.
    /// </summary>
    public static ModRemovalPlan ForRollback(ModInstallManifest attempted, ModInstallManifest? previous, GameInfo game)
    {
        ArgumentNullException.ThrowIfNull(attempted);
        ArgumentNullException.ThrowIfNull(game);
        if (previous is null)
        {
            // The game never ran with the new loader, so it generated nothing: no generated files to remove.
            return attempted.LoaderInstalledByZoomIN
                ? new(SafeFiles(attempted), [ModFolderLayout.LoaderFolder, ModFolderLayout.OwnFolder], NewDataFolders(Preexisting(attempted)))
                : new(SafeFiles(attempted), [ModFolderLayout.OwnFolder], []);
        }

        var keep = new HashSet<string>(previous.Files ?? [], StringComparer.OrdinalIgnoreCase) { ModFolderLayout.ModFile(game) };
        return new(SafeFiles(attempted).Where(file => !keep.Contains(file)).ToList(), [], []);
    }

    private static List<string> SafeFiles(ModInstallManifest manifest) =>
        (manifest.Files ?? []).Where(ModFolderLayout.IsSafeRelative).ToList();

    private static HashSet<string> Preexisting(ModInstallManifest manifest) =>
        new(manifest.PreexistingPaths ?? [], StringComparer.OrdinalIgnoreCase);

    private static List<string> NewDataFolders(HashSet<string> before) =>
        ModFolderLayout.LoaderDataFolders.Where(folder => !before.Contains(folder)).ToList();
}
