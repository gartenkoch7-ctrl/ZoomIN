using ZoomIN.Core.Games;

namespace ZoomIN.Core.Tests.Games;

public sealed class ModRemovalPlanTests
{
    private static readonly string s_mod = Path.Combine("Mods", "ZoomIN.Mods.Btd6.dll");
    private static readonly string s_loaderFile = Path.Combine("MelonLoader", "net6", "MelonLoader.dll");
    private static readonly string s_own = Path.Combine("UserData", "ZoomIN");

    [Fact]
    public void OwnLoader_RemovesLoaderAndOurFiles_AndTheLoaderFoldersOnlyIfEmpty()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest { LoaderInstalledByZoomIN = true, Files = ["version.dll", s_loaderFile, s_mod] });

        Assert.Equal(["version.dll", s_loaderFile, s_mod, Path.Combine("UserData", "MelonPreferences.cfg"), Path.Combine("UserData", "Loader.cfg")], plan.Files);
        Assert.Equal(["MelonLoader", s_own], plan.Folders);
        Assert.Equal(["Mods", "Plugins", "UserLibs", "UserData"], plan.FoldersIfEmpty);
    }

    [Fact]
    public void OwnLoader_AlwaysRemovesTheProxy_EvenIfTheManifestMissesIt()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest { LoaderInstalledByZoomIN = true, Files = [s_mod] });

        Assert.Contains("version.dll", plan.Files);
    }

    [Fact]
    public void ForeignLoader_RemovesOnlyOurModAndFolder_AndKeepsTheirFolders()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest { LoaderInstalledByZoomIN = false, Files = [s_mod] });

        Assert.Equal([s_mod], plan.Files);
        Assert.Equal([s_own], plan.Folders);
        Assert.Empty(plan.FoldersIfEmpty);
        Assert.DoesNotContain("version.dll", plan.Files);
        Assert.DoesNotContain("MelonLoader", plan.Folders);
    }

    [Fact]
    public void OwnLoader_KeepsWhatWasThereBeforeIt()
    {
        var preferences = Path.Combine("UserData", "MelonPreferences.cfg");
        var plan = ModRemovalPlan.For(new ModInstallManifest
        {
            LoaderInstalledByZoomIN = true,
            Files = ["version.dll", s_mod],
            PreexistingPaths = ["Mods", "UserData", preferences],
        });

        Assert.DoesNotContain(preferences, plan.Files);
        Assert.Contains(Path.Combine("UserData", "Loader.cfg"), plan.Files);
        Assert.Equal(["Plugins", "UserLibs"], plan.FoldersIfEmpty);
    }

    [Fact]
    public void OlderManifest_WithoutPreexistingPaths_KeepsNothingExtra()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest { LoaderInstalledByZoomIN = true, Files = [s_mod], PreexistingPaths = null! });

        Assert.Equal(["Mods", "Plugins", "UserLibs", "UserData"], plan.FoldersIfEmpty);
        Assert.Contains(Path.Combine("UserData", "MelonPreferences.cfg"), plan.Files);
    }

    [Fact]
    public void UnsafeEntries_OfAHandEditedManifest_AreDropped()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest
        {
            Files = [s_mod, @"..\..\Windows\notepad.exe", @"C:\Windows\win.ini", @"\boot.ini", "", "Mods/../../x.dll"],
        });

        Assert.Equal([s_mod], plan.Files);
    }

    [Fact]
    public void NullFiles_GiveAnEmptyList()
    {
        var plan = ModRemovalPlan.For(new ModInstallManifest { Files = null! });

        Assert.Empty(plan.Files);
    }

    [Theory]
    [InlineData("version.dll", true)]
    [InlineData(@"MelonLoader\net6\MelonLoader.dll", true)]
    [InlineData("MelonLoader/Dependencies/x.dll", true)]
    [InlineData("..", false)]
    [InlineData(@"Mods\..\..\x", false)]
    [InlineData(@"C:\x", false)]
    [InlineData("C:x", false)]
    [InlineData(@"\x", false)]
    [InlineData(@"\\server\share\x", false)]
    [InlineData("  ", false)]
    public void IsSafeRelative_StaysInsideTheGameFolder(string path, bool safe)
    {
        Assert.Equal(safe, ModFolderLayout.IsSafeRelative(path));
    }
}
