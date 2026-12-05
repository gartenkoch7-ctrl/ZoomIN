namespace ZoomIN.Core.Games;

/// <summary>
/// Puts a game adaptation (MelonLoader + our mod) into a game folder and removes it again without
/// leftovers (ADR-0034). Refuses while the game runs. One operation per game at a time.
/// </summary>
public interface IGameModInstaller
{
    /// <summary>Our mod file is shipped with this ZoomIN (GameMods\ next to ZoomIN.exe).</summary>
    bool IsModAvailable(GameInfo game);

    /// <summary>Installed, and the mod in the game folder differs from the one shipped with this ZoomIN.</summary>
    bool IsModOutdated(GameInfo game, string folder);

    /// <summary>Installed or not; <see cref="GameModStatus.GameNotFound"/> for a null folder.</summary>
    GameModStatus Status(GameInfo game, string? folder);

    /// <summary>
    /// The install or removal running for <paramref name="game"/>, or null: a settings page opened
    /// meanwhile waits for it. Completes when the operation ends and never fails.
    /// </summary>
    Task? Pending(GameInfo game);

    /// <summary>Downloads and checks MelonLoader if needed, adds our mod, writes manifest and live config.</summary>
    Task<ModInstallResult> InstallAsync(GameInfo game, string folder, GameAdaptationOptions options, CancellationToken cancellationToken);

    /// <summary>Removes exactly what the manifest lists (see <see cref="ModRemovalPlan"/>).</summary>
    Task<ModInstallResult> UninstallAsync(GameInfo game, string folder);
}
