namespace ZoomIN.Core.Games;

/// <summary>
/// &lt;game&gt;\UserData\ZoomIN\install.json: what ZoomIN wrote into a game folder, so it can remove
/// exactly that again (ADR-0034). Properties use <c>set</c> for the JSON source generator (see the
/// remark on AppSettings); treat instances as immutable.
/// </summary>
public sealed record ModInstallManifest
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    /// <summary>
    /// ZoomIN extracted MelonLoader. False if version.dll or MelonLoader\ were there before: then the
    /// loader belongs to someone else and stays on uninstall.
    /// </summary>
    public bool LoaderInstalledByZoomIN { get; set; }

    /// <summary>Paths relative to the game folder of every file ZoomIN wrote.</summary>
    public IReadOnlyList<string> Files { get; set; } = [];

    /// <summary>
    /// Which of MelonLoader's data folders and generated files (<see cref="ModFolderLayout.LoaderDataFolders"/>,
    /// <see cref="ModFolderLayout.LoaderGeneratedFiles"/>) were there before ZoomIN extracted its loader:
    /// removal leaves them alone. Missing in older manifests = none.
    /// </summary>
    public IReadOnlyList<string> PreexistingPaths { get; set; } = [];
}
