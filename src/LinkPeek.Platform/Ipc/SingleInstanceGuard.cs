namespace LinkPeek.Platform.Ipc;

/// <summary>
/// Ensures only a single LinkPeek tray/host instance runs per user session.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\LinkPeek.SingleInstance";
    private readonly Mutex _mutex;
    private bool _disposed;

    public bool IsPrimaryInstance { get; }

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
        IsPrimaryInstance = createdNew;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (IsPrimaryInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
        }

        _mutex.Dispose();
    }
}
