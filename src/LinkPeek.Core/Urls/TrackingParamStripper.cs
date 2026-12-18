using System.Collections.Frozen;
using System.Text;

namespace LinkPeek.Core.Urls;

/// <summary>
/// Strips known tracking query parameters from validated URIs while preserving functional parameters.
/// </summary>
public static class TrackingParamStripper
{
    private static readonly FrozenSet<string> KnownTrackingParams = FrozenSet.ToFrozenSet(
        [
            "fbclid",
            "gclid",
            "gbraid",
            "wbraid",
            "dclid",
            "msclkid",
            "yclid",
            "twclid",
            "ttclid",
            "li_fat_id",
            "mc_cid",
            "mc_eid",
            "igshid",
            "igsh",
            "si",
            "ref_src",
            "ref_url",
            "spm",
            "vero_id",
            "vero_conv",
            "oly_enc_id",
            "oly_anon_id",
            "_hsenc",
            "_hsmi",
            "mkt_tok",
            "wickedid",
            "rb_clickid",
            "s_kwcid"
        ],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns a <see cref="Uri"/> with known tracking query parameters removed.
    /// </summary>
    /// <param name="uri">The validated input URI.</param>
    /// <returns>The original <see cref="Uri"/> if no parameters were stripped; otherwise a new cleaned <see cref="Uri"/>.</returns>
    public static Uri Strip(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        string query = uri.Query;
        if (string.IsNullOrEmpty(query) || query.Length <= 1)
        {
            return uri;
        }

        ReadOnlySpan<char> querySpan = query.AsSpan(1);
        StringBuilder? kept = null;
        int segmentStart = 0;
        bool strippedAny = false;

        for (int i = 0; i <= querySpan.Length; i++)
        {
            if (i < querySpan.Length && querySpan[i] != '&')
            {
                continue;
            }

            ReadOnlySpan<char> segment = querySpan[segmentStart..i];
            segmentStart = i + 1;

            if (segment.IsEmpty)
            {
                continue;
            }

            int eqIndex = segment.IndexOf('=');
            ReadOnlySpan<char> paramName = eqIndex >= 0 ? segment[..eqIndex] : segment;

            if (IsTrackingParam(paramName))
            {
                if (!strippedAny)
                {
                    kept = new StringBuilder(query.Length);
                    // Copy everything before this first stripped segment.
                    int prefixEnd = i - segment.Length - 1;
                    if (prefixEnd > 0)
                    {
                        kept.Append(querySpan[..prefixEnd]);
                    }

                    strippedAny = true;
                }

                continue;
            }

            if (strippedAny && kept is not null)
            {
                if (kept.Length > 0)
                {
                    kept.Append('&');
                }

                kept.Append(segment);
            }
        }

        if (!strippedAny)
        {
            return uri;
        }

        string basePart = uri.GetLeftPart(UriPartial.Path);
        string fragment = uri.Fragment;

        StringBuilder rebuilt = new(basePart.Length + (kept?.Length ?? 0) + fragment.Length + 1);
        rebuilt.Append(basePart);
        if (kept is not null && kept.Length > 0)
        {
            rebuilt.Append('?');
            rebuilt.Append(kept);
        }

        if (!string.IsNullOrEmpty(fragment))
        {
            rebuilt.Append(fragment);
        }

        return new Uri(rebuilt.ToString(), UriKind.Absolute);
    }

    private static bool IsTrackingParam(ReadOnlySpan<char> paramName)
    {
        if (paramName.IsEmpty)
        {
            return false;
        }

        if (paramName.StartsWith("utm_", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return KnownTrackingParams.GetAlternateLookup<ReadOnlySpan<char>>().Contains(paramName);
    }
}
