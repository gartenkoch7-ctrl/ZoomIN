using ZoomIN.Core.WindowFilters;

namespace ZoomIN.Core.Games;

/// <summary>
/// The games ZoomIN ships an adaptation for (ADR-0034): a checked list without anti-cheat. A game
/// of this list starts without ZoomIN's own colour filter (<see cref="WindowFilterPresets"/>), so
/// nothing acts twice.
/// </summary>
public static class GameCatalog
{
    /// <summary>Bloons TD 6 (Ninja Kiwi, Unity/IL2CPP, Steam 960090).</summary>
    public static GameInfo Btd6 { get; } = new("btd6", "Bloons TD 6", 960090, "BloonsTD6.exe", "ZoomIN.Mods.Btd6.dll", "btd6.json");

    public static IReadOnlyList<GameInfo> All { get; } = [Btd6];

    /// <summary>The game with this id (case-insensitive), or null.</summary>
    public static GameInfo? ById(string id) =>
        All.FirstOrDefault(game => string.Equals(game.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The game whose program file this is (case-insensitive, as Windows compares file names), or null.</summary>
    public static GameInfo? ByProcess(string process) =>
        All.FirstOrDefault(game => string.Equals(game.Process, process, StringComparison.OrdinalIgnoreCase));

    public static bool IsGame(string process) => ByProcess(process) is not null;
}
