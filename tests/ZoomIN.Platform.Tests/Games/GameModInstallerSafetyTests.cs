using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Tests.Games;

/// <summary>Failures, concurrency and updates of the installer (M20 review).</summary>
public sealed class GameModInstallerSafetyTests : IDisposable
{
    private static readonly GameInfo s_game = GameCatalog.Btd6;
    private readonly GameFolderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private string Manifest => _rig.InGame("UserData", "ZoomIN", "install.json");

    [Fact]
    public async Task FailureMidInstall_WithoutEarlierInstall_LeavesTheFolderAsBefore()
    {
        // A folder where the manifest goes: extracting and copying work, writing the manifest fails.
        Directory.CreateDirectory(Manifest);

        var result = await Install(_rig.Installer());

        Assert.NotEqual(ModInstallResult.Ok, result);
        Assert.Equal(["BloonsTD6.exe"], _rig.Files());

        // UserData\ was there before (the blocking folder above), so it stays; our folder goes.
        Assert.Equal(["UserData"], _rig.Folders());
    }

    [Fact]
    public async Task FailureMidReinstall_KeepsTheEarlierInstall()
    {
        var installer = _rig.Installer();
        await Install(installer);
        var installed = _rig.Files();
        File.WriteAllText(Path.Combine(_rig.ModFolder, s_game.ModFileName), "mod v2");

        // The manifest is open (readable, not replaceable): the reinstall copies the mod, then fails.
        ModInstallResult result;
        using (new FileStream(Manifest, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            result = await Install(installer);
        }

        Assert.NotEqual(ModInstallResult.Ok, result);
        Assert.Equal(installed, _rig.Files());
        Assert.Equal(GameModStatus.Installed, installer.Status(s_game, _rig.GameFolder));

        Assert.Equal(ModInstallResult.Ok, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(["BloonsTD6.exe"], _rig.Files());
    }

    [Fact]
    public async Task SecondOperation_WhileOneRuns_IsBusy_AndThePendingOneIsVisible()
    {
        _rig.Hold = new TaskCompletionSource();
        var installer = _rig.Installer();

        var first = Install(installer);
        var pending = installer.Pending(s_game);

        Assert.NotNull(pending);
        Assert.Equal(ModInstallResult.Busy, await Install(installer));
        Assert.Equal(ModInstallResult.Busy, await installer.UninstallAsync(s_game, _rig.GameFolder));

        _rig.Hold.SetResult();
        Assert.Equal(ModInstallResult.Ok, await first);
        await pending;
        Assert.Null(installer.Pending(s_game));
    }

    [Fact]
    public async Task ChangedModInZoomIN_IsOutdated_UntilInstalledAgain()
    {
        var installer = _rig.Installer();
        Assert.False(installer.IsModOutdated(s_game, _rig.GameFolder));
        await Install(installer);
        Assert.False(installer.IsModOutdated(s_game, _rig.GameFolder));

        File.WriteAllText(Path.Combine(_rig.ModFolder, s_game.ModFileName), "mod v2");
        Assert.True(installer.IsModOutdated(s_game, _rig.GameFolder));

        Assert.Equal(ModInstallResult.Ok, await Install(installer));
        Assert.False(installer.IsModOutdated(s_game, _rig.GameFolder));
        Assert.Equal("mod v2", File.ReadAllText(_rig.InGame("Mods", "ZoomIN.Mods.Btd6.dll")));
    }

    [Fact]
    public async Task UnwritableConfig_IsReported_ButTheInstallStays()
    {
        Directory.CreateDirectory(_rig.InGame("UserData", "ZoomIN", "btd6.json"));
        var installer = _rig.Installer();

        Assert.Equal(ModInstallResult.ConfigNotWritten, await Install(installer));
        Assert.Equal(GameModStatus.Installed, installer.Status(s_game, _rig.GameFolder));
    }

    [Fact]
    public async Task UncheckableRunningState_IsRefused()
    {
        _rig.RunningCheckFails = true;
        var installer = _rig.Installer();

        Assert.Equal(ModInstallResult.Failed, await Install(installer));
        Assert.Equal(ModInstallResult.Failed, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(["BloonsTD6.exe"], _rig.Files());
    }

    private Task<ModInstallResult> Install(Platform.Games.GameModInstaller installer) =>
        installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);
}
