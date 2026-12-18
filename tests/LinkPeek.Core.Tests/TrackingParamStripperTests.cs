using LinkPeek.Core.Urls;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class TrackingParamStripperTests
{
    [Theory]
    [InlineData("https://example.com/article?utm_source=x&utm_medium=social&utm_campaign=launch", "https://example.com/article")]
    [InlineData("https://example.com/article?id=42&fbclid=IwAR123&sort=asc", "https://example.com/article?id=42&sort=asc")]
    [InlineData("https://example.com/watch?v=dQw4w9WgXcQ&si=abc123&t=30s", "https://example.com/watch?v=dQw4w9WgXcQ&t=30s")]
    [InlineData("https://example.com/page?gclid=123#section-2", "https://example.com/page#section-2")]
    [InlineData("https://example.com/page?UTM_CONTENT=hero&MSCLKID=999&q=hello%20world", "https://example.com/page?q=hello%20world")]
    public void Strip_RemovesTrackingParamsAndPreservesFunctionalOnes(string input, string expected)
    {
        Uri result = TrackingParamStripper.Strip(new Uri(input));

        Assert.Equal(expected, result.AbsoluteUri);
    }

    [Theory]
    [InlineData("https://github.com/org/repo/tree/main?ref=v1.0&tab=readme")]
    [InlineData("https://example.com/oauth/callback?code=abc&state=xyz&redirect_uri=https%3A%2F%2Fapp.test")]
    [InlineData("https://example.com/search?q=utm_source&source=docs&feature=share&id=99")]
    [InlineData("https://example.com/no-query#frag")]
    public void Strip_PreservesFunctionalAndEncodedParams(string input)
    {
        Uri original = new(input);
        Uri result = TrackingParamStripper.Strip(original);

        Assert.Same(original, result);
        Assert.Equal(input, result.AbsoluteUri);
    }

    [Fact]
    public void Strip_HandlesFlagParamsWithoutEquals()
    {
        Uri result = TrackingParamStripper.Strip(new Uri("https://example.com/path?flag&fbclid=123&other"));

        Assert.Equal("https://example.com/path?flag&other", result.AbsoluteUri);
    }
}
