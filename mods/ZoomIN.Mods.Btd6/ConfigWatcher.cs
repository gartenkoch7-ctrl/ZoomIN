using System;
using System.IO;
using MelonLoader.Utils;

namespace ZoomIN.Mods.Btd6;

/// <summary>
/// Looks at the config file about once a second (by its write time) so a switch in ZoomIN takes
/// effect while the game runs. Polling instead of a pipe: no thread, no connection to keep alive.
/// </summary>
internal sealed class ConfigWatcher
{
    private const int PollFrames = 60;

    private readonly string _file;
    private DateTime _seen = DateTime.MinValue;
    private int _frames;

    public ConfigWatcher()
    {
        _file = Path.Combine(MelonEnvironment.UserDataDirectory, "ZoomIN", "btd6.json");
        Current = ModConfig.Read(_file) ?? new ModConfig();
        _seen = Stamp();
    }

    public ModConfig Current { get; private set; }

    /// <summary>True when the file changed and <see cref="Current"/> holds the new values.</summary>
    public bool Poll()
    {
        if (++_frames % PollFrames != 0)
        {
            return false;
        }

        var stamp = Stamp();
        if (stamp == _seen)
        {
            return false;
        }

        var config = ModConfig.Read(_file);
        if (config is null)
        {
            return false;
        }

        _seen = stamp;
        if (config == Current)
        {
            return false;
        }

        Current = config;
        return true;
    }

    private DateTime Stamp() => File.Exists(_file) ? File.GetLastWriteTimeUtc(_file) : DateTime.MinValue;
}
