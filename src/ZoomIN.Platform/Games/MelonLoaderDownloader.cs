using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// Fetches the pinned MelonLoader ZIP (<see cref="MelonLoaderRelease"/>) into ZoomIN's own folder
/// and checks its SHA-256 before anyone extracts it. A file that does not match is deleted, so it
/// can never be picked up later; a matching cached file is used again without downloading.
/// </summary>
internal sealed class MelonLoaderDownloader
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromMinutes(3);
    private readonly ILogger _log;
    private readonly HttpClient _http;
    private readonly string _cacheFolder;
    private readonly Uri _source;
    private readonly byte[] _sha256;

    public MelonLoaderDownloader(ILogger log, HttpClient http, string cacheFolder)
        : this(log, http, cacheFolder, MelonLoaderRelease.Download, MelonLoaderRelease.Sha256)
    {
    }

    /// <summary>For tests: another source and checksum.</summary>
    internal MelonLoaderDownloader(ILogger log, HttpClient http, string cacheFolder, Uri source, string sha256Hex)
    {
        _log = log;
        _http = http;
        _cacheFolder = cacheFolder;
        _source = source;
        _sha256 = Convert.FromHexString(sha256Hex);
    }

    /// <summary>The checked ZIP, or the reason why there is none.</summary>
    public async Task<(ModInstallResult Result, string? Zip)> GetAsync(CancellationToken cancellationToken)
    {
        var target = Path.Combine(_cacheFolder, MelonLoaderRelease.CacheFileName);
        var partial = target + ".partial";
        try
        {
            if (File.Exists(target) && await MatchesAsync(target, cancellationToken).ConfigureAwait(false))
            {
                _log.LoaderReady(MelonLoaderRelease.Version, "cache");
                return (ModInstallResult.Ok, target);
            }

            Directory.CreateDirectory(_cacheFolder);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(s_timeout);
            using (var response = await _http.GetAsync(_source, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                await using var file = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await response.Content.CopyToAsync(file, timeout.Token).ConfigureAwait(false);
            }

            if (!await MatchesAsync(partial, cancellationToken).ConfigureAwait(false))
            {
                File.Delete(partial);
                _log.LoaderChecksumMismatch(MelonLoaderRelease.Version);
                return (ModInstallResult.ChecksumMismatch, null);
            }

            File.Move(partial, target, overwrite: true);
            _log.LoaderReady(MelonLoaderRelease.Version, "download");
            return (ModInstallResult.Ok, target);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            TryDelete(partial);
            _log.LoaderNotDownloaded(MelonLoaderRelease.Version, ex.GetType().Name);
            if (ex is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return (ModInstallResult.DownloadFailed, null);
        }
    }

    private async Task<bool> MatchesAsync(string path, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        var actual = await SHA256.HashDataAsync(file, cancellationToken).ConfigureAwait(false);
        return CryptographicOperations.FixedTimeEquals(actual, _sha256);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The ".partial" name keeps it from being used; the next download overwrites it.
        }
    }
}
