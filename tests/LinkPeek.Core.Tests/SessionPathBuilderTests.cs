using LinkPeek.Core.Sessions;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class SessionPathBuilderTests
{
    [Fact]
    public void CreateSessionFolderPath_ReturnsUniquePathsUnderSessionsRoot()
    {
        string baseDir = Path.Combine("C:", "Users", "Test", "AppData", "Local");
        string first = SessionPathBuilder.CreateSessionFolderPath(baseDir);
        string second = SessionPathBuilder.CreateSessionFolderPath(baseDir);

        string expectedRoot = Path.Combine(baseDir, "LinkPeek", "sessions");
        Assert.StartsWith(expectedRoot + Path.DirectorySeparatorChar, first, StringComparison.Ordinal);
        Assert.StartsWith(expectedRoot + Path.DirectorySeparatorChar, second, StringComparison.Ordinal);
        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/path?a=1&b=2")]
    [InlineData("  https://example.org  ")]
    public void TryGetValidatedHttpUri_AcceptsValidHttpAndHttpsUrls(string rawUrl)
    {
        bool ok = SessionPathBuilder.TryGetValidatedHttpUri(rawUrl, out Uri? uri);

        Assert.True(ok);
        Assert.NotNull(uri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData("ms-settings:defaultapps")]
    [InlineData("https://example.com/\nfoo")]
    public void TryGetValidatedHttpUri_RejectsInvalidOrDangerousUrls(string? rawUrl)
    {
        bool ok = SessionPathBuilder.TryGetValidatedHttpUri(rawUrl, out Uri? uri);

        Assert.False(ok);
        Assert.Null(uri);
    }

    [Fact]
    public void TryGetValidatedHttpUri_RejectsOverlongUrl()
    {
        string overlong = "https://example.com/" + new string('a', SessionPathBuilder.MaxUrlLength);

        bool ok = SessionPathBuilder.TryGetValidatedHttpUri(overlong, out Uri? uri);

        Assert.False(ok);
        Assert.Null(uri);
    }
}
