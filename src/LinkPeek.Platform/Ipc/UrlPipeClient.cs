using System.IO.Pipes;
using System.Text;
using LinkPeek.Core.Urls;

namespace LinkPeek.Platform.Ipc;

/// <summary>
/// Sends a validated URL from a secondary LinkPeek invocation to the running primary instance.
/// </summary>
public static class UrlPipeClient
{
    public static async Task<bool> TrySendUrlAsync(string? rawUrl, CancellationToken cancellationToken = default)
    {
        if (!UrlValidator.TryValidate(rawUrl, out Uri? uri) || uri is null)
        {
            return false;
        }

        string pipeName = UrlPipeServer.GetCurrentUserPipeName();
        byte[] payload = Encoding.UTF8.GetBytes(uri.AbsoluteUri);
        if (payload.Length >= UrlValidator.MaxUrlLength * 4)
        {
            return false;
        }

        try
        {
            await using NamedPipeClientStream client = new(
                ".",
                pipeName,
                PipeDirection.Out,
                PipeOptions.Asynchronous);

            await client.ConnectAsync(timeout: 1500, cancellationToken).ConfigureAwait(false);
            await client.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
            await client.FlushAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
