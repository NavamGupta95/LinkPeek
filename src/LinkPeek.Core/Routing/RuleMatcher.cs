namespace LinkPeek.Core.Routing;

/// <summary>
/// Evaluates ordered <see cref="RoutingRule"/> entries against a validated URI (first-match wins).
/// </summary>
public static class RuleMatcher
{
    /// <summary>
    /// Evaluates <paramref name="rules"/> in order and returns the <see cref="RoutingAction"/> of the first matching enabled rule,
    /// or <see cref="RoutingAction.OpenInPeek"/> if no rule matches.
    /// </summary>
    /// <param name="uri">The validated URI to route.</param>
    /// <param name="rules">Ordered routing rules.</param>
    /// <returns>The selected <see cref="RoutingAction"/>.</returns>
    public static RoutingAction Match(Uri uri, IReadOnlyList<RoutingRule> rules)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(rules);

        if (rules.Count == 0)
        {
            return RoutingAction.OpenInPeek;
        }

        ReadOnlySpan<char> host = uri.Host.AsSpan().TrimEnd('.');
        if (host.IsEmpty)
        {
            return RoutingAction.OpenInPeek;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            RoutingRule rule = rules[i];
            if (!rule.Enabled || string.IsNullOrWhiteSpace(rule.Pattern))
            {
                continue;
            }

            if (IsHostMatch(host, rule.Pattern.AsSpan().Trim().TrimEnd('.')))
            {
                return rule.Action;
            }
        }

        return RoutingAction.OpenInPeek;
    }

    internal static bool IsHostMatch(ReadOnlySpan<char> host, ReadOnlySpan<char> pattern)
    {
        if (pattern.IsEmpty || host.IsEmpty)
        {
            return false;
        }

        // Leading dot: ".example.com" matches "example.com" and "*.example.com"
        if (pattern[0] == '.')
        {
            ReadOnlySpan<char> suffix = pattern[1..];
            if (suffix.IsEmpty)
            {
                return false;
            }

            return host.Equals(suffix, StringComparison.OrdinalIgnoreCase) ||
                   (host.Length > pattern.Length && host.EndsWith(pattern, StringComparison.OrdinalIgnoreCase));
        }

        // Leading "*." : "*.example.com" matches "sub.example.com" (requires at least one subdomain label)
        if (pattern.StartsWith("*.", StringComparison.Ordinal))
        {
            ReadOnlySpan<char> dotSuffix = pattern[1..]; // ".example.com"
            if (dotSuffix.Length <= 1)
            {
                return false;
            }

            if (pattern[2..].IndexOf('*') < 0)
            {
                return host.Length > dotSuffix.Length && host.EndsWith(dotSuffix, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (pattern.Contains('*'))
        {
            return WildcardMatch(host, pattern);
        }

        return host.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }

    private static bool WildcardMatch(ReadOnlySpan<char> text, ReadOnlySpan<char> pattern)
    {
        int t = 0;
        int p = 0;
        int starIdx = -1;
        int matchIdx = 0;

        while (t < text.Length)
        {
            if (p < pattern.Length && char.ToUpperInvariant(pattern[p]) == char.ToUpperInvariant(text[t]))
            {
                t++;
                p++;
            }
            else if (p < pattern.Length && pattern[p] == '*')
            {
                starIdx = p;
                matchIdx = t;
                p++;
            }
            else if (starIdx != -1)
            {
                p = starIdx + 1;
                matchIdx++;
                t = matchIdx;
            }
            else
            {
                return false;
            }
        }

        while (p < pattern.Length && pattern[p] == '*')
        {
            p++;
        }

        return p == pattern.Length;
    }
}
