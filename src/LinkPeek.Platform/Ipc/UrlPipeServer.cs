using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using LinkPeek.Core.Urls;

namespace LinkPeek.Platform.Ipc;

/// <summary>
/// Per-user named-pipe server that receives validated HTTP/HTTPS URLs from secondary LinkPeek invocations.
/// </summary>
public sealed class UrlPipeServer : IAsyncDisposable
{
    private const int MaxPayloadBytes = UrlValidator.MaxUrlLength * 4;

    private readonly string _pipeName;
    private readonly PipeSecurity _pipeSecurity;
    private readonly Action<Uri> _onUrlReceived;
    private readonly CancellationTokenSource _cts = new();
    private Task? _listenTask;

    public UrlPipeServer(Action<Uri> onUrlReceived)
    {
        _onUrlReceived = onUrlReceived ?? throw new ArgumentNullException(nameof(onUrlReceived));

        SecurityIdentifier currentUser = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("Unable to resolve current user SID.");

        _pipeName = "LinkPeek.Url." + currentUser.Value;
        _pipeSecurity = new PipeSecurity();
        _pipeSecurity.AddAccessRule(new PipeAccessRule(
            currentUser,
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
    }

    public static string GetCurrentUserPipeName()
    {
        SecurityIdentifier currentUser = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("Unable to resolve current user SID.");
        return "LinkPeek.Url." + currentUser.Value;
    }

    public void Start()
    {
        if (_listenTask is not null)
        {
            return;
        }

        _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token));
    }

    private async Task ListenLoopAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[MaxPayloadBytes];

        while (!cancellationToken.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = NamedPipeServerStreamAcl.Create(
                    _pipeName,
                    PipeDirection.In,
                    maxNumberOfServerInstances: 1,
                    PipeTransmissionMode.Message,
                    PipeOptions.Asynchronous,
                    inBufferSize: MaxPayloadBytes,
                    outBufferSize: 0,
                    _pipeSecurity);

                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

                int totalRead = 0;
                while (totalRead < buffer.Length)
                {
                    int read = await server.ReadAsync(
                        buffer.AsMemory(totalRead, buffer.Length - totalRead),
                        cancellationToken).ConfigureAwait(false);

                    if (read == 0)
                    {
                        break;
                    }

                    totalRead += read;
                }

                if (totalRead > 0 && totalRead < buffer.Length)
                {
                    string rawUrl = Encoding.UTF8.GetString(buffer, 0, totalRead);
                    if (UrlValidator.TryValidate(rawUrl, out Uri? uri) && uri is not null)
                    {
                        _onUrlReceived(uri);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (IOException)
            {
            }
            finally
            {
                if (server is not null)
                {
                    await server.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync().ConfigureAwait(false);
        if (_listenTask is not null)
        {
            try
            {
                await _listenTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _cts.Dispose();
    }
}
