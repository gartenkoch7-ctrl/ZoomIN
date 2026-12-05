using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using ZoomIN.App.Localization;
using ZoomIN.Core.Games;

namespace ZoomIN.App.ViewModels;

/// <summary>One game on the page "Spiele" (M20): where it is, whether the adaptation is installed and on.</summary>
public sealed partial class GameRow : ObservableObject
{
    private readonly Action<GameRow, bool> _enabledChanged;
    private readonly Action<GameRow, double> _cursorScaleChanged;
    private readonly bool _ready;

    public GameRow(
        GameInfo game,
        string? folder,
        bool modAvailable,
        GameModStatus status,
        GameAdaptationOptions options,
        Action<GameRow, bool> enabledChanged,
        Action<GameRow, double> cursorScaleChanged)
    {
        ArgumentNullException.ThrowIfNull(options);
        Game = game;
        Folder = folder;
        ModAvailable = modAvailable;
        Status = status;
        Enabled = options.Enabled;
        CursorScale = options.Normalized().CursorScale;
        _enabledChanged = enabledChanged;
        _cursorScaleChanged = cursorScaleChanged;
        _ready = true;
    }

    public GameInfo Game { get; }

    public string Name => Game.Name;

    /// <summary>The game folder, or null if the game is not installed.</summary>
    public string? Folder { get; }

    /// <summary>The game's program, for its icon (read at runtime, never shipped).</summary>
    public string? ExePath => Folder is null ? null : Path.Combine(Folder, Game.Process);

    /// <summary>Our mod file is shipped with this ZoomIN.</summary>
    public bool ModAvailable { get; }

    public string Description => Text.Get("Games.Desc." + Game.Id);

    public string ModMissingText => Text.Format("Games.ModMissing", Game.Name);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(IsInstalled), nameof(ShowInstall), nameof(CanInstall), nameof(CanUninstall), nameof(CanToggle), nameof(ShowModMissing), nameof(ShowUpdate), nameof(CanUpdate))]
    public partial GameModStatus Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool Enabled { get; set; }

    /// <summary>Pointer size in the game, 1–4 (1 = the game's own pointer); acts live like <see cref="Enabled"/>.</summary>
    [ObservableProperty]
    public partial double CursorScale { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInstall), nameof(CanUninstall), nameof(CanToggle), nameof(CanUpdate))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>The mod in the game folder differs from the one shipped with this ZoomIN.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowUpdate), nameof(CanUpdate))]
    public partial bool UpdateAvailable { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIcon), nameof(NoIcon))]
    public partial ImageSource? Icon { get; set; }

    public string StatusText => Status switch
    {
        GameModStatus.GameNotFound => Text.Get("Games.Status.NotFound"),
        GameModStatus.NotInstalled => Text.Get("Games.Status.NotInstalled"),
        _ => Text.Get(Enabled ? "Games.Status.Installed" : "Games.Status.Off"),
    };

    public bool IsInstalled => Status == GameModStatus.Installed;

    public bool ShowInstall => !IsInstalled;

    public bool CanInstall => Status == GameModStatus.NotInstalled && ModAvailable && !IsBusy;

    public bool CanUninstall => IsInstalled && !IsBusy;

    public bool CanToggle => IsInstalled && !IsBusy;

    public bool ShowUpdate => IsInstalled && UpdateAvailable;

    public bool CanUpdate => ShowUpdate && ModAvailable && !IsBusy;

    /// <summary>The game is there, but this ZoomIN was built without the mod: say why "Install" is off.</summary>
    public bool ShowModMissing => Status == GameModStatus.NotInstalled && !ModAvailable;

    public bool HasMessage => Message.Length > 0;

    public bool HasIcon => Icon is not null;

    public bool NoIcon => Icon is null;

    partial void OnEnabledChanged(bool value)
    {
        if (_ready)
        {
            _enabledChanged(this, value);
        }
    }

    partial void OnCursorScaleChanged(double value)
    {
        if (_ready)
        {
            _cursorScaleChanged(this, value);
        }
    }
}
