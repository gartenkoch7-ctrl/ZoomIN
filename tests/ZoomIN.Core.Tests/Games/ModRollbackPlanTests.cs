using ZoomIN.Core.Games;

namespace ZoomIN.Core.Tests.Games;

/// <summary>A failed install leaves the folder as it was, and an earlier install intact.</summary>
public sealed class ModRollbackPlanTests
{
    private static readonly string s_mod = Path.Combine("Mods", "ZoomIN.Mods.Btd6.dll");
    private static readonly string s_loaderFile = Path.Combine("MelonLoader", "net6", "MelonLoader.dll");
    private static readonly string s_own = Path.Combine("UserData", "ZoomIN");

    [Fact]
    public void WithoutEarlierInstall_RemovesOnlyWhatItWrote()
    {
        var attempted = new ModInstallManifest
        {
            LoaderInstalledByZoomIN = true,
            Files = ["version.dll", s_loaderFile, s_mod],
            PreexistingPaths = ["Mods"],
        };

        var plan = ModRemovalPlan.ForRollback(attempted, previous: null, GameCatalog.Btd6);

        // MelonLoader never ran, so the files it generates on first start are not ours to delete.
        Assert.Equal(["version.dll", s_loaderFile, s_mod], plan.Files);
        Assert.Equal(["MelonLoader", s_own], plan.Folders);
        Assert.Equal(["Plugins", "UserLibs", "UserData"], plan.FoldersIfEmpty);
    }

    [Fact]
    public void WithoutEarlierInstall_AndAForeignLoader_KeepsTheirFolders()
    {
        var attempted = new ModInstallManifest { LoaderInstalledByZoomIN = false, Files = [s_mod] };

        var plan = ModRemovalPlan.ForRollback(attempted, previous: null, GameCatalog.Btd6);

        Assert.Equal([s_mod], plan.Files);
        Assert.Equal([s_own], plan.Folders);
        Assert.Empty(plan.FoldersIfEmpty);
    }

    [Fact]
    public void OverAnEarlierInstall_RemovesOnlyNewFiles_AndKeepsOurFolderAndTheMod()
    {
        var previous = new ModInstallManifest { LoaderInstalledByZoomIN = true, Files = ["version.dll", s_loaderFile, s_mod] };
        var newFile = Path.Combine("MelonLoader", "net6", "New.dll");
        var attempted = new ModInstallManifest { LoaderInstalledByZoomIN = false, Files = [s_loaderFile, newFile, s_mod] };

        var plan = ModRemovalPlan.ForRollback(attempted, previous, GameCatalog.Btd6);

        Assert.Equal([newFile], plan.Files);
        Assert.Empty(plan.Folders);
        Assert.Empty(plan.FoldersIfEmpty);
    }

    [Fact]
    public void OverAnUnreadableEarlierInstall_KeepsOurFolder()
    {
        var attempted = new ModInstallManifest { Files = [s_mod] };

        var plan = ModRemovalPlan.ForRollback(attempted, new ModInstallManifest(), GameCatalog.Btd6);

        Assert.Empty(plan.Files);
        Assert.Empty(plan.Folders);
    }
}
