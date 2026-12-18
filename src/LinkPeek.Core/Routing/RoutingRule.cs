namespace LinkPeek.Core.Routing;

/// <summary>
/// Target action for a matched routing rule.
/// </summary>
public enum RoutingAction
{
    OpenInPeek = 0,
    OpenInMainBrowser = 1
}

/// <summary>
/// A user-configured domain routing rule.
/// </summary>
/// <param name="Pattern">Domain pattern (exact host, leading-dot suffix like <c>.example.com</c>, or wildcard like <c>*.example.com</c>).</param>
/// <param name="Action">The action to take when the host matches.</param>
/// <param name="Enabled">Whether the rule is active.</param>
public sealed record RoutingRule(string Pattern, RoutingAction Action, bool Enabled = true);
