namespace LinkPeek.Core.Urls;

/// <summary>
/// Reason a candidate URL was rejected by <see cref="UrlValidator"/>.
/// </summary>
public enum UrlRejectionReason
{
    None = 0,
    Empty = 1,
    TooLong = 2,
    ControlCharacters = 3,
    Malformed = 4,
    UnsupportedScheme = 5,
    UserInfoNotAllowed = 6,
    InvalidHost = 7
}

/// <summary>
/// Validates and normalizes external URLs before navigation or forwarding.
/// </summary>
public static class UrlValidator
{
    /// <summary>
    /// Maximum accepted length for an external URL.
    /// </summary>
    public const int MaxUrlLength = 8192;

    /// <summary>
    /// Validates that <paramref name="rawUrl"/> is an absolute HTTP or HTTPS URI without userinfo or control characters.
    /// </summary>
    /// <param name="rawUrl">The untrusted input string.</param>
    /// <param name="uri">The validated, normalized <see cref="Uri"/> if valid; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if valid; otherwise <see langword="false"/>.</returns>
    public static bool TryValidate(string? rawUrl, out Uri? uri)
        => TryValidate(rawUrl, out uri, out _);

    /// <summary>
    /// Validates that <paramref name="rawUrl"/> is an absolute HTTP or HTTPS URI without userinfo or control characters.
    /// </summary>
    /// <param name="rawUrl">The untrusted input string.</param>
    /// <param name="uri">The validated, normalized <see cref="Uri"/> if valid; otherwise <see langword="null"/>.</param>
    /// <param name="reason">The rejection reason when validation fails.</param>
    /// <returns><see langword="true"/> if valid; otherwise <see langword="false"/>.</returns>
    public static bool TryValidate(string? rawUrl, out Uri? uri, out UrlRejectionReason reason)
    {
        uri = null;

        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            reason = UrlRejectionReason.Empty;
            return false;
        }

        if (rawUrl.Length > MaxUrlLength)
        {
            reason = UrlRejectionReason.TooLong;
            return false;
        }

        foreach (char c in rawUrl)
        {
            if (char.IsControl(c))
            {
                reason = UrlRejectionReason.ControlCharacters;
                return false;
            }
        }

        string trimmed = rawUrl.Trim();

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? parsed))
        {
            reason = UrlRejectionReason.Malformed;
            return false;
        }

        if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            reason = UrlRejectionReason.UnsupportedScheme;
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.UserInfo) || HasAuthorityAtSign(trimmed))
        {
            reason = UrlRejectionReason.UserInfoNotAllowed;
            return false;
        }

        if (string.IsNullOrWhiteSpace(parsed.Host) || parsed.HostNameType == UriHostNameType.Unknown)
        {
            reason = UrlRejectionReason.InvalidHost;
            return false;
        }

        uri = parsed;
        reason = UrlRejectionReason.None;
        return true;
    }

    private static bool HasAuthorityAtSign(ReadOnlySpan<char> url)
    {
        int schemeSep = url.IndexOf("://", StringComparison.Ordinal);
        if (schemeSep < 0)
        {
            return false;
        }

        ReadOnlySpan<char> afterScheme = url[(schemeSep + 3)..];
        int authorityEnd = afterScheme.IndexOfAny('/', '?', '#');
        ReadOnlySpan<char> authority = authorityEnd >= 0 ? afterScheme[..authorityEnd] : afterScheme;
        return authority.Contains('@');
    }
}
