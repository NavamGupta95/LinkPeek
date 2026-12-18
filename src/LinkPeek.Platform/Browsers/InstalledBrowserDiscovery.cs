using LinkPeek.Core.Browsers;
using Microsoft.Win32;

namespace LinkPeek.Platform.Browsers;

/// <summary>
/// Discovers installed web browsers from HKCU and HKLM StartMenuInternet registry keys, excluding LinkPeek itself.
/// </summary>
public static class InstalledBrowserDiscovery
{
    private const string StartMenuInternetKey = @"SOFTWARE\Clients\StartMenuInternet";

    public static IReadOnlyList<BrowserInfo> Discover(string? selfExecutablePath = null)
    {
        string? normalizedSelf = NormalizePath(selfExecutablePath ?? Environment.ProcessPath);
        List<BrowserInfo> results = [];
        HashSet<string> seenPaths = new(StringComparer.OrdinalIgnoreCase);

        ScanRoot(RegistryHive.CurrentUser, RegistryView.Default, normalizedSelf, seenPaths, results);
        ScanRoot(RegistryHive.LocalMachine, RegistryView.Registry64, normalizedSelf, seenPaths, results);
        ScanRoot(RegistryHive.LocalMachine, RegistryView.Registry32, normalizedSelf, seenPaths, results);

        return results;
    }

    private static void ScanRoot(
        RegistryHive hive,
        RegistryView view,
        string? normalizedSelf,
        HashSet<string> seenPaths,
        List<BrowserInfo> results)
    {
        try
        {
            using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view);
            using RegistryKey? internetKey = baseKey.OpenSubKey(StartMenuInternetKey, writable: false);
            if (internetKey is null)
            {
                return;
            }

            foreach (string subKeyName in internetKey.GetSubKeyNames())
            {
                if (string.Equals(subKeyName, "LinkPeek", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                using RegistryKey? browserKey = internetKey.OpenSubKey(subKeyName, writable: false);
                if (browserKey is null)
                {
                    continue;
                }

                string? displayName = browserKey.GetValue(null) as string;
                if (string.IsNullOrWhiteSpace(displayName))
                {
                    displayName = subKeyName;
                }

                using RegistryKey? commandKey = browserKey.OpenSubKey(@"shell\open\command", writable: false);
                string? rawCommand = commandKey?.GetValue(null) as string;
                string? exePath = ExtractExecutablePath(rawCommand);
                string? normalizedExe = NormalizePath(exePath);

                if (string.IsNullOrEmpty(normalizedExe) ||
                    string.Equals(normalizedExe, normalizedSelf, StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(normalizedExe) ||
                    !seenPaths.Add(normalizedExe))
                {
                    continue;
                }

                results.Add(new BrowserInfo(displayName.Trim(), normalizedExe));
            }
        }
        catch (System.Security.SecurityException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    internal static string? ExtractExecutablePath(string? rawCommand)
    {
        if (string.IsNullOrWhiteSpace(rawCommand))
        {
            return null;
        }

        ReadOnlySpan<char> span = rawCommand.AsSpan().Trim();
        if (span[0] == '"')
        {
            int endQuote = span[1..].IndexOf('"');
            return endQuote > 0 ? span.Slice(1, endQuote).ToString() : null;
        }

        int exeIndex = span.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeIndex >= 0)
        {
            return span[..(exeIndex + 4)].ToString();
        }

        int spaceIndex = span.IndexOf(' ');
        return spaceIndex > 0 ? span[..spaceIndex].ToString() : span.ToString();
    }

    private static string? NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim()));
        }
        catch (Exception)
        {
            return null;
        }
    }
}
