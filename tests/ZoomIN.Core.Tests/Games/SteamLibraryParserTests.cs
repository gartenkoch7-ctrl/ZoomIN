using ZoomIN.Core.Games;

namespace ZoomIN.Core.Tests.Games;

public sealed class SteamLibraryParserTests
{
    // Shape of a real libraryfolders.vdf (Steam 2024+): two libraries, escaped backslashes.
    private const string LibraryFolders = """
        "libraryfolders"
        {
        	"0"
        	{
        		"path"		"C:\\Program Files (x86)\\Steam"
        		"label"		""
        		"contentid"		"123456789"
        		"apps"
        		{
        			"228980"		"345678"
        		}
        	}
        	"1"
        	{
        		"path"		"D:\\SteamLibrary"
        		"label"		"Spiele"
        		"apps"
        		{
        			"960090"		"4567890123"
        		}
        	}
        }
        """;

    private const string AppManifest = """
        "AppState"
        {
        	"appid"		"960090"
        	"name"		"Bloons TD 6"
        	"installdir"		"BloonsTD6"
        	"StateFlags"		"4"
        }
        """;

    [Fact]
    public void LibraryPaths_ReadsEveryLibrary_WithUnescapedBackslashes()
    {
        Assert.Equal([@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"], SteamLibraryParser.LibraryPaths(LibraryFolders));
    }

    [Fact]
    public void LibraryPaths_SkipsDuplicatesAndComments_AndIgnoresOtherKeys()
    {
        const string text = """
            // written by hand
            "libraryfolders" { "0" { "path" "E:\\Games" "label" "path" } "1" { "PATH" "e:\\games" } }
            """;

        Assert.Equal([@"E:\Games"], SteamLibraryParser.LibraryPaths(text));
    }

    [Fact]
    public void LibraryPaths_EmptyOrBrokenText_GivesNothing()
    {
        Assert.Empty(SteamLibraryParser.LibraryPaths(string.Empty));
        Assert.Empty(SteamLibraryParser.LibraryPaths("\"libraryfolders\" { \"0\" { \"path\""));
    }

    [Fact]
    public void InstallDir_ReadsTheFolderName()
    {
        Assert.Equal("BloonsTD6", SteamLibraryParser.InstallDir(AppManifest));
    }

    [Theory]
    [InlineData("\"AppState\" { \"appid\" \"960090\" }")]
    [InlineData("\"AppState\" { \"installdir\" \"..\" }")]
    [InlineData("\"AppState\" { \"installdir\" \"..\\\\Windows\" }")]
    [InlineData("\"AppState\" { \"installdir\" \"C:/Windows\" }")]
    [InlineData("\"AppState\" { \"installdir\" \" \" }")]
    public void InstallDir_MissingOrNotAPlainFolder_IsNull(string manifest)
    {
        Assert.Null(SteamLibraryParser.InstallDir(manifest));
    }
}
