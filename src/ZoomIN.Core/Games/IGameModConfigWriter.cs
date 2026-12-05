namespace ZoomIN.Core.Games;

/// <summary>Writes the live config the mod polls (<see cref="GameModConfig"/>).</summary>
public interface IGameModConfigWriter
{
    /// <summary>Atomically (temp file + move); false if it could not be written.</summary>
    bool Write(GameInfo game, string folder, GameAdaptationOptions options);
}
