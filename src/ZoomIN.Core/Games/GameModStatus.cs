namespace ZoomIN.Core.Games;

/// <summary>State of a game's adaptation on this PC.</summary>
public enum GameModStatus
{
    /// <summary>The game is not installed (no Steam library has it).</summary>
    GameNotFound,

    /// <summary>The game is there, ZoomIN's adaptation is not.</summary>
    NotInstalled,

    /// <summary>ZoomIN's install manifest is in the game folder.</summary>
    Installed,
}
