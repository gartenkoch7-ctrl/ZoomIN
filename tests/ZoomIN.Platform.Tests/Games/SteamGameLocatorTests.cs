using Microsoft.Extensions.Logging.Abstractions;
using ZoomIN.Core.Games;
using ZoomIN.Platform.Games;

namespace ZoomIN.Platform.Tests.Games;

public sealed class SteamGameLocatorTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ZoomIN-Steam-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Steam => Path.Combine(_root, "Steam");

    private string Library => Path.Combine(_root, "Library 2");

    [Fact]
    public void FindsTheGame_InASecondLibrary()
    {
        WriteLibraries();
        var game = InstallGame(Library, exe: true);

        Assert.Equal(game, Locator().FindFolder(GameCatalog.Btd6));
    }

    [Fact]
    public void FindsTheGame_InSteamsOwnFolder_WithoutLibraryList()
    {
        var game = InstallGame(Steam, exe: true);

        Assert.Equal(game, Locator().FindFolder(GameCatalog.Btd6));
    }

    [Fact]
    public void ManifestWithoutProgram_DoesNotCount()
    {
        WriteLibraries();
        InstallGame(Library, exe: false);

        Assert.Null(Locator().FindFolder(GameCatalog.Btd6));
    }

    [Fact]
    public void WithoutSteam_FindsNothing()
    {
        Assert.Null(new SteamGameLocator(NullLogger.Instance, () => null).FindFolder(GameCatalog.Btd6));
        Assert.Null(new SteamGameLocator(NullLogger.Instance, () => Path.Combine(_root, "missing")).FindFolder(GameCatalog.Btd6));
    }

    private SteamGameLocator Locator() => new(NullLogger.Instance, () => Steam.Replace('\\', '/'));

    private void WriteLibraries()
    {
        Directory.CreateDirectory(Path.Combine(Steam, "steamapps"));
        var escaped = Library.Replace(@"\", @"\\", StringComparison.Ordinal);
        File.WriteAllText(
            Path.Combine(Steam, "steamapps", "libraryfolders.vdf"),
            $$"""
            "libraryfolders"
            {
                "0" { "path" "{{Steam.Replace(@"\", @"\\", StringComparison.Ordinal)}}" }
                "1" { "path" "{{escaped}}" "apps" { "960090" "1" } }
            }
            """);
    }

    private static string InstallGame(string library, bool exe)
    {
        var apps = Path.Combine(library, "steamapps");
        var folder = Path.Combine(apps, "common", "BloonsTD6");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(apps, "appmanifest_960090.acf"), "\"AppState\" { \"appid\" \"960090\" \"installdir\" \"BloonsTD6\" }");
        if (exe)
        {
            File.WriteAllText(Path.Combine(folder, "BloonsTD6.exe"), "game");
        }

        return folder;
    }
}
