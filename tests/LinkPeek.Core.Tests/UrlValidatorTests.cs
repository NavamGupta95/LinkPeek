using LinkPeek.Core.Urls;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class UrlValidatorTests
{
    [Theory]
    [InlineData("https://example.com", "https://example.com/")]
    [InlineData("HTTP://EXAMPLE.COM/Path?a=1#frag", "http://example.com/Path?a=1#frag")]
    [InlineData("  https://example.org:8443/test  ", "https://example.org:8443/test")]
    [InlineData("https://127.0.0.1:8080/health", "https://127.0.0.1:8080/health")]
    [InlineData("https://[::1]/status", "https://[::1]/status")]
    public void TryValidate_AcceptsAndNormalizesValidHttpAndHttpsUrls(string rawUrl, string expectedAbsoluteUri)
    {
        bool ok = UrlValidator.TryValidate(rawUrl, out Uri? uri, out UrlRejectionReason reason);

        Assert.True(ok);
        Assert.Equal(UrlRejectionReason.None, reason);
        Assert.NotNull(uri);
        Assert.Equal(expectedAbsoluteUri, uri.AbsoluteUri);
    }

    [Fact]
    public void TryValidate_AcceptsUnicodeHost()
    {
        bool ok = UrlValidator.TryValidate("https://münchen.de/info", out Uri? uri, out UrlRejectionReason reason);

        Assert.True(ok);
        Assert.Equal(UrlRejectionReason.None, reason);
        Assert.NotNull(uri);
        Assert.Equal("münchen.de", uri.Host);
    }

    [Theory]
    [InlineData(null, UrlRejectionReason.Empty)]
    [InlineData("", UrlRejectionReason.Empty)]
    [InlineData("   ", UrlRejectionReason.Empty)]
    [InlineData("https://example.com/\nfoo", UrlRejectionReason.ControlCharacters)]
    [InlineData("https://example.com/\r\n", UrlRejectionReason.ControlCharacters)]
    [InlineData("https://example.com/\0", UrlRejectionReason.ControlCharacters)]
    [InlineData("not a url", UrlRejectionReason.Malformed)]
    [InlineData("/relative/path", UrlRejectionReason.Malformed)]
    [InlineData("javascript:alert(1)", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("JAVASCRIPT:alert(1)", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("file:///C:/Windows/win.ini", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("ms-settings:defaultapps", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("data:text/html,<h1>hi</h1>", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("ftp://example.com/file", UrlRejectionReason.UnsupportedScheme)]
    [InlineData("http://good.com@evil.com/", UrlRejectionReason.UserInfoNotAllowed)]
    [InlineData("https://user:pass@example.com/", UrlRejectionReason.UserInfoNotAllowed)]
    [InlineData("https://@evil.com/", UrlRejectionReason.UserInfoNotAllowed)]
    public void TryValidate_RejectsInvalidAndHostileInputs(string? rawUrl, UrlRejectionReason expectedReason)
    {
        bool ok = UrlValidator.TryValidate(rawUrl, out Uri? uri, out UrlRejectionReason reason);

        Assert.False(ok);
        Assert.Null(uri);
        Assert.Equal(expectedReason, reason);
    }

    [Fact]
    public void TryValidate_AcceptsExactMaxLengthAndRejectsOverlong()
    {
        string prefix = "https://example.com/";
        string exact = prefix + new string('a', UrlValidator.MaxUrlLength - prefix.Length);
        string overlong = exact + "a";

        Assert.True(UrlValidator.TryValidate(exact, out Uri? okUri, out UrlRejectionReason okReason));
        Assert.Equal(UrlRejectionReason.None, okReason);
        Assert.NotNull(okUri);

        Assert.False(UrlValidator.TryValidate(overlong, out Uri? badUri, out UrlRejectionReason badReason));
        Assert.Equal(UrlRejectionReason.TooLong, badReason);
        Assert.Null(badUri);
    }
}
