namespace LinkPeek.Core.Sessions;

/// <summary>
/// Builds temporary per-window session folder paths and performs baseline HTTP/HTTPS URI validation.
/// </summary>
public static class SessionPathBuilder
{
    /// <summary>
    /// Maximum accepted length for an external URL.
    /// </summary>
    public const int MaxUrlLength = 8192;

    /// <summary>
    /// Returns the root directory under which per-window session folders are created.
    /// </summary>
    /// <param name="localAppDataPath">The user's LocalAppData directory path.</param>
    /// <returns>The full path to the LinkPeek sessions root directory.</returns>
    public static string GetSessionsRoot(string localAppDataPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localAppDataPath);
        return Path.Combine(localAppDataPath, "LinkPeek", "sessions");
    }

    /// <summary>
    /// Generates a unique temporary directory path for a single peek window session.
    /// </summary>
    /// <param name="localAppDataPath">The user's LocalAppData directory path.</param>
    /// <returns>A unique session directory path.</returns>
    public static string CreateSessionFolderPath(string localAppDataPath)
    {
        string root = GetSessionsRoot(localAppDataPath);
        return Path.Combine(root, Guid.NewGuid().ToString("N"));
    }

    /// <summary>
    /// Validates that <paramref name="rawUrl"/> is an absolute HTTP or HTTPS URI within the length limit.
    /// </summary>
    /// <param name="rawUrl">The raw URL string.</param>
    /// <param name="uri">The parsed <see cref="Uri"/> when valid; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if valid; otherwise <see langword="false"/>.</returns>
    public static bool TryGetValidatedHttpUri(string? rawUrl, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return false;
        }

        string trimmed = rawUrl.Trim();
        if (trimmed.Length > MaxUrlLength)
        {
            return false;
        }

        foreach (char c in trimmed)
        {
            if (char.IsControl(c))
            {
                return false;
            }
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? parsed))
        {
            return false;
        }

        if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        uri = parsed;
        return true;
    }
}
