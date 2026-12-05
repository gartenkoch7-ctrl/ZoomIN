using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using ZoomIN.Core.Games;
using ZoomIN.Platform.Games;

namespace ZoomIN.Platform.Tests.Games;

/// <summary>
/// A fake game folder, a fake MelonLoader ZIP served by a fake server and a fake shipped mod, all in
/// a temp folder: the tests never touch a real game or the network.
/// </summary>
internal sealed class GameFolderRig : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ZoomIN-GameTests-").FullName;

    public GameFolderRig()
    {
        Directory.CreateDirectory(GameFolder);
        File.WriteAllText(Path.Combine(GameFolder, "BloonsTD6.exe"), "game");
        Directory.CreateDirectory(ModFolder);
        File.WriteAllText(Path.Combine(ModFolder, GameCatalog.Btd6.ModFileName), "mod v1");
        Zip = MakeZip();
    }

    public string GameFolder => Path.Combine(_root, "game");

    public string ModFolder => Path.Combine(_root, "GameMods");

    public string CacheFolder => Path.Combine(_root, "cache");

    public byte[] Zip { get; }

    public int Downloads { get; private set; }

    public bool Running { get; set; }

    /// <summary>The running check throws (e.g. no access to the process list).</summary>
    public bool RunningCheckFails { get; set; }

    /// <summary>Holds the download until set, to have an install in progress.</summary>
    public TaskCompletionSource? Hold { get; set; }

    /// <summary>Checksum the installer expects; the ZIP's own by default.</summary>
    public string Sha256 { get; set; } = string.Empty;

    public GameModInstaller Installer()
    {
        var sha = Sha256.Length > 0 ? Sha256 : Convert.ToHexStringLower(SHA256.HashData(Zip));
        var http = new HttpClient(new FakeServer(this));
        var loader = new MelonLoaderDownloader(NullLogger.Instance, http, CacheFolder, new Uri("https://example.invalid/MelonLoader.x64.zip"), sha);
        var config = new GameModConfigWriter(NullLogger<GameModConfigWriter>.Instance);
        return new GameModInstaller(NullLogger.Instance, loader, config, ModFolder, _ => RunningCheckFails ? throw new InvalidOperationException("no access") : Running);
    }

    /// <summary>Every file below the game folder, relative, sorted.</summary>
    public List<string> Files() => Directory.EnumerateFiles(GameFolder, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(GameFolder, file))
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public List<string> Folders() => Directory.EnumerateDirectories(GameFolder, "*", SearchOption.AllDirectories)
        .Select(folder => Path.GetRelativePath(GameFolder, folder))
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public string InGame(params string[] parts) => Path.Combine([GameFolder, .. parts]);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static byte[] MakeZip()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            Add(archive, "version.dll", "proxy");
            Add(archive, "MelonLoader/net6/MelonLoader.dll", "loader");
            Add(archive, "MelonLoader/Dependencies/Il2CppAssemblyGenerator/x.dll", "gen");
            Add(archive, "../escape.txt", "bad");
        }

        return stream.ToArray();
    }

    private static void Add(ZipArchive archive, string name, string text)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(text);
    }

    private sealed class FakeServer(GameFolderRig rig) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            rig.Downloads++;
            if (rig.Hold is { } hold)
            {
                await hold.Task;
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(rig.Zip) };
        }
    }
}
