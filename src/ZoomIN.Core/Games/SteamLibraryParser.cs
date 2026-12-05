namespace ZoomIN.Core.Games;

/// <summary>
/// Reads Steam's text files in the KeyValues ("VDF") format: libraryfolders.vdf lists the
/// libraries, appmanifest_&lt;id&gt;.acf names the game's folder below steamapps\common. Pure: the
/// caller reads the files. Only quoted tokens matter; braces and comments are skipped.
/// </summary>
public static class SteamLibraryParser
{
    /// <summary>Every "path" value of libraryfolders.vdf, in file order, without duplicates.</summary>
    public static IReadOnlyList<string> LibraryPaths(string libraryFolders)
    {
        ArgumentNullException.ThrowIfNull(libraryFolders);
        var paths = new List<string>();
        foreach (var value in ValuesOf(libraryFolders, "path"))
        {
            if (value.Length > 0 && !paths.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                paths.Add(value);
            }
        }

        return paths;
    }

    /// <summary>The "installdir" of an app manifest, or null if missing or not a plain folder name.</summary>
    public static string? InstallDir(string appManifest)
    {
        ArgumentNullException.ThrowIfNull(appManifest);
        var dir = ValuesOf(appManifest, "installdir").FirstOrDefault();

        // A folder name only: a manifest must never lead ZoomIN outside steamapps\common.
        return string.IsNullOrWhiteSpace(dir) || dir.IndexOfAny(['\\', '/', ':']) >= 0 || dir is "." or ".."
            ? null
            : dir;
    }

    // Values that directly follow the key (key and value are both quoted strings).
    private static IEnumerable<string> ValuesOf(string text, string key)
    {
        var tokens = Tokens(text);
        for (var i = 0; i + 1 < tokens.Count; i++)
        {
            if (tokens[i].Quoted && tokens[i + 1].Quoted && string.Equals(tokens[i].Value, key, StringComparison.OrdinalIgnoreCase))
            {
                yield return tokens[i + 1].Value;
                i++;
            }
        }
    }

    private static List<(string Value, bool Quoted)> Tokens(string text)
    {
        var tokens = new List<(string, bool)>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '"')
            {
                tokens.Add((ReadQuoted(text, ref i), true));
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                // Comment to the end of the line.
                while (i < text.Length && text[i] != '\n')
                {
                    i++;
                }
            }
            else
            {
                if (c is '{' or '}')
                {
                    tokens.Add((c.ToString(), false));
                }

                i++;
            }
        }

        return tokens;
    }

    // Steam escapes backslashes in paths (D:\\SteamLibrary); \" and \n occur in other values.
    private static string ReadQuoted(string text, ref int i)
    {
        var value = new System.Text.StringBuilder();
        i++;
        while (i < text.Length && text[i] != '"')
        {
            if (text[i] == '\\' && i + 1 < text.Length)
            {
                i++;
                value.Append(text[i] switch { 'n' => '\n', 't' => '\t', var other => other });
            }
            else
            {
                value.Append(text[i]);
            }

            i++;
        }

        i++;
        return value.ToString();
    }
}
