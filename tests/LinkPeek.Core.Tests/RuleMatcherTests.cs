using LinkPeek.Core.Routing;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class RuleMatcherTests
{
    [Fact]
    public void Match_DefaultsToOpenInPeek_WhenNoRulesMatch()
    {
        RoutingAction action = RuleMatcher.Match(
            new Uri("https://example.com/"),
            [new RoutingRule("other.com", RoutingAction.OpenInMainBrowser)]);

        Assert.Equal(RoutingAction.OpenInPeek, action);
    }

    [Fact]
    public void Match_FirstMatchWins_AndSkipsDisabledRules()
    {
        RoutingRule[] rules =
        [
            new("docs.example.com", RoutingAction.OpenInMainBrowser, Enabled: false),
            new("docs.example.com", RoutingAction.OpenInPeek, Enabled: true),
            new(".example.com", RoutingAction.OpenInMainBrowser, Enabled: true)
        ];

        RoutingAction action = RuleMatcher.Match(new Uri("https://docs.example.com/guide"), rules);

        Assert.Equal(RoutingAction.OpenInPeek, action);
    }

    [Theory]
    [InlineData("example.com", "https://EXAMPLE.COM/a", true)]
    [InlineData("example.com", "https://sub.example.com/a", false)]
    [InlineData(".example.com", "https://example.com/a", true)]
    [InlineData(".example.com", "https://sub.example.com/a", true)]
    [InlineData(".example.com", "https://a.b.example.com/a", true)]
    [InlineData(".example.com", "https://evil-example.com/a", false)]
    [InlineData("*.example.com", "https://sub.example.com/a", true)]
    [InlineData("*.example.com", "https://a.b.example.com/a", true)]
    [InlineData("*.example.com", "https://example.com/a", false)]
    [InlineData("*.example.com", "https://evil-example.com/a", false)]
    [InlineData("docs.*.example.com", "https://docs.eu.example.com/", true)]
    [InlineData("docs.*.example.com", "https://api.eu.example.com/", false)]
    public void IsHostMatch_HandlesExactSuffixAndWildcardPatterns(string pattern, string url, bool expected)
    {
        Uri uri = new(url);
        RoutingRule[] rules = [new RoutingRule(pattern, RoutingAction.OpenInMainBrowser)];

        RoutingAction action = RuleMatcher.Match(uri, rules);

        Assert.Equal(expected ? RoutingAction.OpenInMainBrowser : RoutingAction.OpenInPeek, action);
    }
}
