using System;
using System.Runtime.InteropServices;
using MelonLoader;
using ZoomIN.Mods.Btd6Probe;

[assembly: MelonInfo(typeof(ProbeMod), "ZoomIN BTD6 Probe", "0.0.1", "ZoomIN contributors")]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike M20: F8 writes what the scene is made of, F9 tries darkening the map, F10 the menus.
/// Keys are read through Win32 because the game may have the legacy Unity input turned off.
/// </summary>
public sealed class ProbeMod : MelonMod
{
    private const int VkF8 = 0x77;
    private const int VkF9 = 0x78;
    private const int VkF10 = 0x79;

    private readonly bool[] _down = new bool[3];
    private SceneDump _dump;
    private Experiments _experiments;
    private Commands _commands;

    public override void OnInitializeMelon()
    {
        _dump = new SceneDump(LoggerInstance);
        _experiments = new Experiments(LoggerInstance);
        _commands = new Commands(LoggerInstance, _dump, _experiments);
        LoggerInstance.Msg("F8 = dump scene, F9 = darken map (toggle), F10 = darken menus (toggle)");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        LoggerInstance.Msg($"Scene initialized: {buildIndex} '{sceneName}'");
        _experiments?.Forget();
    }

    public override void OnUpdate()
    {
        Run(() => _commands.Poll());
        if (Pressed(0, VkF8))
        {
            Run(() => _dump.Write());
        }

        if (Pressed(1, VkF9))
        {
            Run(() => _experiments.ToggleMap());
        }

        if (Pressed(2, VkF10))
        {
            Run(() => _experiments.ToggleMenus());
        }
    }

    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            LoggerInstance.Error(ex.ToString());
        }
    }

    private bool Pressed(int slot, int key)
    {
        var now = (GetAsyncKeyState(key) & 0x8000) != 0;
        var pressed = now && !_down[slot];
        _down[slot] = now;
        return pressed;
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
}
