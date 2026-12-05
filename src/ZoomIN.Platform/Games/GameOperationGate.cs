using ZoomIN.Core.Games;

namespace ZoomIN.Platform.Games;

/// <summary>
/// One install or removal per game at a time: a second caller gets <see cref="ModInstallResult.Busy"/>
/// at once instead of working on the same folder. The running operation stays visible
/// (<see cref="Pending"/>), so a settings page opened meanwhile can wait for it.
/// </summary>
internal sealed class GameOperationGate
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Task> _running = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Completes when the operation for this game ends; never fails. Null if none runs.</summary>
    public Task? Pending(string gameId)
    {
        lock (_gate)
        {
            return _running.GetValueOrDefault(gameId);
        }
    }

    public async Task<ModInstallResult> RunAsync(string gameId, Func<Task<ModInstallResult>> operation)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (!_running.TryAdd(gameId, done.Task))
            {
                return ModInstallResult.Busy;
            }
        }

        try
        {
            return await operation().ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                _running.Remove(gameId);
            }

            done.SetResult();
        }
    }
}
