using ZoomIN.Core.Games;

namespace ZoomIN.Core.Tests.Games;

public sealed class GameCatalogTests
{
    [Fact]
    public void Btd6_HasTheContractValues()
    {
        var game = GameCatalog.Btd6;

        Assert.Equal("btd6", game.Id);
        Assert.Equal("Bloons TD 6", game.Name);
        Assert.Equal(960090, game.SteamAppId);
        Assert.Equal("BloonsTD6.exe", game.Process);
        Assert.Equal("BloonsTD6", game.ProcessWithoutExtension);
        Assert.Equal("ZoomIN.Mods.Btd6.dll", game.ModFileName);
        Assert.Equal("btd6.json", game.ConfigFileName);
        Assert.Contains(game, GameCatalog.All);
    }

    [Fact]
    public void Lookups_IgnoreCase()
    {
        Assert.Same(GameCatalog.Btd6, GameCatalog.ById("BTD6"));
        Assert.Same(GameCatalog.Btd6, GameCatalog.ByProcess("bloonstd6.exe"));
        Assert.True(GameCatalog.IsGame("BLOONSTD6.EXE"));
    }

    [Fact]
    public void UnknownNames_FindNothing()
    {
        Assert.Null(GameCatalog.ById("btd5"));
        Assert.Null(GameCatalog.ByProcess("BloonsTD6"));
        Assert.False(GameCatalog.IsGame("notepad.exe"));
    }

    [Fact]
    public void Layout_PutsModAndConfigInTheirFolders()
    {
        Assert.Equal(Path.Combine("Mods", "ZoomIN.Mods.Btd6.dll"), ModFolderLayout.ModFile(GameCatalog.Btd6));
        Assert.Equal(Path.Combine("UserData", "ZoomIN", "btd6.json"), ModFolderLayout.ConfigFile(GameCatalog.Btd6));
        Assert.Equal(Path.Combine("UserData", "ZoomIN", "install.json"), ModFolderLayout.ManifestFile);
    }
}
