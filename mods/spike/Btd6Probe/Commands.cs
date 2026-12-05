using System;
using System.IO;
using System.Linq;
using System.Text;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine.UI;

namespace ZoomIN.Mods.Btd6Probe;

/// <summary>
/// Spike only: lets the agent drive the game without a mouse. Reads UserData/ZoomINProbe/cmd.txt,
/// one command per line, then deletes it: "dump", "map", "menus", "buttons", "click &lt;text&gt;",
/// "screen" (whole frame with UI).
/// "click" presses the first active button whose path or label contains the text.
/// </summary>
internal sealed class Commands
{
    private readonly MelonLogger.Instance _log;
    private readonly SceneDump _dump;
    private readonly Experiments _experiments;
    private readonly MapBlit _blit;
    private readonly PanelDarken _panels;
    private readonly ShaderProps _props;
    private readonly Screenshot _shot;
    private readonly TextProbe _texts;
    private readonly string _file;
    private int _frames;

    public Commands(MelonLogger.Instance log, SceneDump dump, Experiments experiments)
    {
        _log = log;
        _dump = dump;
        _experiments = experiments;
        _blit = new MapBlit(log);
        _panels = new PanelDarken(log);
        _props = new ShaderProps(log);
        _shot = new Screenshot(log);
        _texts = new TextProbe(log);
        _file = Path.Combine(MelonEnvironment.UserDataDirectory, "ZoomINProbe", "cmd.txt");
    }

    public void Poll()
    {
        if (++_frames % 20 != 0 || !File.Exists(_file))
        {
            return;
        }

        var lines = File.ReadAllLines(_file);
        File.Delete(_file);
        foreach (var line in lines.Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            _log.Msg($"Command: {line}");
            Run(line);
        }
    }

    private void Run(string line)
    {
        var space = line.IndexOf(' ');
        var verb = space < 0 ? line : line[..space];
        var arg = space < 0 ? "" : line[(space + 1)..];
        switch (verb)
        {
            case "dump": _dump.Write(); break;
            case "map": _experiments.ToggleMap(); break;
            case "menus": _experiments.ToggleMenus(); break;
            case "blit": _blit.Factor = arg.Length > 0 ? float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture) : 0.42f; _blit.Toggle(); break;
            case "panels": _panels.Factor = arg.Length > 0 ? float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture) : 0.38f; _panels.Toggle(); break;
            case "buttons": Buttons(); break;
            case "click": Click(arg); break;
            case "props": _props.Write(arg); break;
            case "shot": _shot.Write(Path.GetDirectoryName(_file)); break;
            case "texts": _texts.Write(Path.GetDirectoryName(_file)); break;
            case "screen": Screen(); break;
            default: _log.Warning($"Unknown command: {verb}"); break;
        }
    }

    // The whole frame as the player sees it, UI included ("shot" renders the cameras only).
    private void Screen()
    {
        var file = Path.Combine(Path.GetDirectoryName(_file)!, "screen.png");
        MelonCoroutines.Start(_shot.WriteScreen(file));
    }

    private void Buttons()
    {
        var text = new StringBuilder();
        foreach (var b in UnityEngine.Object.FindObjectsOfType<Button>())
        {
            if (b.isActiveAndEnabled && b.interactable)
            {
                text.AppendLine($"{SceneDump.PathOf(b.transform)} | {Label(b)}");
            }
        }

        var file = Path.Combine(Path.GetDirectoryName(_file)!, "buttons.txt");
        File.WriteAllText(file, text.ToString());
        _log.Msg($"Buttons written: {file}");
    }

    private void Click(string what)
    {
        foreach (var b in UnityEngine.Object.FindObjectsOfType<Button>())
        {
            if (b.isActiveAndEnabled && b.interactable
                && (SceneDump.PathOf(b.transform).Contains(what, StringComparison.OrdinalIgnoreCase)
                    || Label(b).Contains(what, StringComparison.OrdinalIgnoreCase)))
            {
                _log.Msg($"Click: {SceneDump.PathOf(b.transform)}");
                b.onClick.Invoke();
                return;
            }
        }

        _log.Warning($"No button for '{what}'");
    }

    private static string Label(Button b)
    {
        var t = b.GetComponentInChildren<Il2CppTMPro.TMP_Text>();
        return t != null ? t.text : "";
    }
}
