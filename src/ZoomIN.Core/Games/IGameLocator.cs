namespace ZoomIN.Core.Games;

/// <summary>Finds where a game is installed (Steam libraries).</summary>
public interface IGameLocator
{
    /// <summary>The game's folder, or null if it is not installed or Steam is missing.</summary>
    string? FindFolder(GameInfo game);
}
