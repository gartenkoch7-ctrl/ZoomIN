namespace ZoomIN.Core.Games;

/// <summary>
/// A game ZoomIN can adapt with its own mod (ADR-0034). Only games of the checked list in
/// <see cref="GameCatalog"/>, never games with anti-cheat.
/// </summary>
/// <param name="Id">Stable short id, e.g. "btd6"; used in settings and telemetry.</param>
/// <param name="Name">Display name of the game.</param>
/// <param name="SteamAppId">Steam app id; its appmanifest_&lt;id&gt;.acf tells the library and folder.</param>
/// <param name="Process">Program file name, e.g. "BloonsTD6.exe" (no path).</param>
/// <param name="ModFileName">Our mod, shipped in GameMods\ next to ZoomIN.exe and copied to &lt;game&gt;\Mods\.</param>
/// <param name="ConfigFileName">Live settings the mod polls, in &lt;game&gt;\UserData\ZoomIN\.</param>
public sealed record GameInfo(string Id, string Name, int SteamAppId, string Process, string ModFileName, string ConfigFileName)
{
    /// <summary>The process name as Windows lists running processes: without ".exe".</summary>
    public string ProcessWithoutExtension => Path.GetFileNameWithoutExtension(Process);
}
