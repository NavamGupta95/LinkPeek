using System.Diagnostics;

namespace LinkPeek.Platform.Browsers;

/// <summary>
/// Launches a validated HTTP/HTTPS URL directly in the user's chosen main browser executable without shell-executing the URL.
/// </summary>
public static class MainBrowserLauncher
{
    public static bool TryLaunch(string browserExecutablePath, Uri validatedUri)
    {
        ArgumentNullException.ThrowIfNull(validatedUri);

        if (string.IsNullOrWhiteSpace(browserExecutablePath) || !File.Exists(browserExecutablePath))
        {
            return false;
        }

        string? selfPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(selfPath) &&
            string.Equals(Path.GetFullPath(browserExecutablePath), Path.GetFullPath(selfPath), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        ProcessStartInfo psi = new()
        {
            FileName = browserExecutablePath,
            UseShellExecute = false
        };
        psi.ArgumentList.Add(validatedUri.AbsoluteUri);

        Process.Start(psi);
        return true;
    }
}
