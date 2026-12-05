using System.Text.Json;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Tests.Games;

public sealed class GameModInstallerTests : IDisposable
{
    private static readonly GameInfo s_game = GameCatalog.Btd6;
    private readonly GameFolderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task FreshInstall_AddsLoaderModManifestAndConfig_UninstallLeavesTheFolderAsBefore()
    {
        var before = _rig.Files();
        var installer = _rig.Installer();

        var result = await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);

        Assert.Equal(ModInstallResult.Ok, result);
        Assert.Equal(GameModStatus.Installed, installer.Status(s_game, _rig.GameFolder));
        Assert.True(File.Exists(_rig.InGame("version.dll")));
        Assert.True(File.Exists(_rig.InGame("MelonLoader", "net6", "MelonLoader.dll")));
        Assert.Equal("mod v1", File.ReadAllText(_rig.InGame("Mods", "ZoomIN.Mods.Btd6.dll")));
        Assert.True(File.Exists(_rig.InGame("UserData", "ZoomIN", "btd6.json")));
        Assert.False(File.Exists(Path.Combine(_rig.GameFolder, "..", "escape.txt")));
        using (var manifest = JsonDocument.Parse(File.ReadAllText(_rig.InGame("UserData", "ZoomIN", "install.json"))))
        {
            Assert.True(manifest.RootElement.GetProperty("LoaderInstalledByZoomIN").GetBoolean());
            Assert.Equal(1, manifest.RootElement.GetProperty("Version").GetInt32());
            Assert.Equal(4, manifest.RootElement.GetProperty("Files").GetArrayLength());
        }

        // What MelonLoader creates at the first start of the game.
        File.WriteAllText(_rig.InGame("MelonLoader", "Latest.log"), "log");
        Directory.CreateDirectory(_rig.InGame("Plugins"));
        Directory.CreateDirectory(_rig.InGame("UserLibs"));
        File.WriteAllText(_rig.InGame("UserData", "MelonPreferences.cfg"), "prefs");
        File.WriteAllText(_rig.InGame("UserData", "Loader.cfg"), "loader");

        Assert.Equal(ModInstallResult.Ok, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(before, _rig.Files());
        Assert.Empty(_rig.Folders());
        Assert.Equal(GameModStatus.NotInstalled, installer.Status(s_game, _rig.GameFolder));
    }

    [Fact]
    public async Task OwnLoader_KeepsDataThatWasThereBefore()
    {
        // Leftovers of an earlier, removed MelonLoader: not ours, so they survive our uninstall.
        Directory.CreateDirectory(_rig.InGame("Mods"));
        Directory.CreateDirectory(_rig.InGame("UserData"));
        File.WriteAllText(_rig.InGame("UserData", "MelonPreferences.cfg"), "their prefs");
        var installer = _rig.Installer();

        Assert.Equal(ModInstallResult.Ok, await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None));
        using (var manifest = JsonDocument.Parse(File.ReadAllText(_rig.InGame("UserData", "ZoomIN", "install.json"))))
        {
            var before = manifest.RootElement.GetProperty("PreexistingPaths").EnumerateArray().Select(path => path.GetString()).ToList();
            Assert.Equal(["Mods", "UserData", Path.Combine("UserData", "MelonPreferences.cfg")], before);
        }

        Assert.Equal(ModInstallResult.Ok, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(["BloonsTD6.exe", Path.Combine("UserData", "MelonPreferences.cfg")], _rig.Files());
        Assert.Equal(["Mods", "UserData"], _rig.Folders());
        Assert.Equal("their prefs", File.ReadAllText(_rig.InGame("UserData", "MelonPreferences.cfg")));
    }

    [Fact]
    public async Task ForeignLoader_IsKept_AndNothingIsDownloaded()
    {
        File.WriteAllText(_rig.InGame("version.dll"), "theirs");
        Directory.CreateDirectory(_rig.InGame("Mods"));
        File.WriteAllText(_rig.InGame("Mods", "Other.dll"), "other mod");
        Directory.CreateDirectory(_rig.InGame("UserData"));
        File.WriteAllText(_rig.InGame("UserData", "MelonPreferences.cfg"), "prefs");
        var before = _rig.Files();
        var installer = _rig.Installer();

        Assert.Equal(ModInstallResult.Ok, await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None));
        Assert.Equal(0, _rig.Downloads);
        Assert.Equal("theirs", File.ReadAllText(_rig.InGame("version.dll")));
        Assert.False(Directory.Exists(_rig.InGame("MelonLoader")));

        Assert.Equal(ModInstallResult.Ok, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(before, _rig.Files());
    }

    [Fact]
    public async Task InstallingAgain_KeepsOurLoaderOurs_AndReplacesTheMod()
    {
        var installer = _rig.Installer();
        await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);
        File.WriteAllText(Path.Combine(_rig.ModFolder, s_game.ModFileName), "mod v2");

        Assert.Equal(ModInstallResult.Ok, await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None));
        Assert.Equal("mod v2", File.ReadAllText(_rig.InGame("Mods", "ZoomIN.Mods.Btd6.dll")));

        await installer.UninstallAsync(s_game, _rig.GameFolder);
        Assert.Equal(["BloonsTD6.exe"], _rig.Files());
    }

    [Fact]
    public async Task ChecksumMismatch_WritesNothing_AndKeepsNoDownload()
    {
        _rig.Sha256 = new string('0', 64);
        var before = _rig.Files();

        var result = await _rig.Installer().InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);

        Assert.Equal(ModInstallResult.ChecksumMismatch, result);
        Assert.Equal(before, _rig.Files());
        Assert.Empty(Directory.EnumerateFiles(_rig.CacheFolder));
    }

    [Fact]
    public async Task CachedZip_IsUsedAgain()
    {
        var installer = _rig.Installer();
        await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);
        await installer.UninstallAsync(s_game, _rig.GameFolder);

        await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);

        Assert.Equal(1, _rig.Downloads);
    }

    [Fact]
    public async Task RunningGame_IsRefused_ForInstallAndUninstall()
    {
        _rig.Running = true;
        var installer = _rig.Installer();

        Assert.Equal(ModInstallResult.GameRunning, await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None));
        Assert.Equal(ModInstallResult.GameRunning, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(["BloonsTD6.exe"], _rig.Files());
    }

    [Fact]
    public async Task MissingMod_IsRefused()
    {
        File.Delete(Path.Combine(_rig.ModFolder, s_game.ModFileName));
        var installer = _rig.Installer();

        Assert.False(installer.IsModAvailable(s_game));
        Assert.Equal(ModInstallResult.ModFileMissing, await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None));
        Assert.Equal(0, _rig.Downloads);
    }

    [Fact]
    public async Task BrokenManifest_RemovesOnlyTheModAndOurFolder()
    {
        File.WriteAllText(_rig.InGame("version.dll"), "theirs");
        var installer = _rig.Installer();
        await installer.InstallAsync(s_game, _rig.GameFolder, GameAdaptationOptions.Default, CancellationToken.None);
        File.WriteAllText(_rig.InGame("UserData", "ZoomIN", "install.json"), "{ broken");

        Assert.Equal(ModInstallResult.Ok, await installer.UninstallAsync(s_game, _rig.GameFolder));
        Assert.Equal(["BloonsTD6.exe", "version.dll"], _rig.Files());
    }

    [Fact]
    public void Status_WithoutFolder_IsGameNotFound()
    {
        Assert.Equal(GameModStatus.GameNotFound, _rig.Installer().Status(s_game, null));
    }
}
