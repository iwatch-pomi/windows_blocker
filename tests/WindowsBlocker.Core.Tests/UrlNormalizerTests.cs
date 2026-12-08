using WindowsBlocker.Core;

namespace WindowsBlocker.Core.Tests;

public class UrlNormalizerTests
{
    [Theory]
    [InlineData("youtube.com", "youtube.com", "")]
    [InlineData("  YouTube.COM  ", "youtube.com", "")]
    [InlineData("https://www.youtube.com/", "youtube.com", "")]
    [InlineData("http://www.youtube.com/watch?v=abc#t=1", "youtube.com", "/watch")]
    [InlineData("https://www.youtube.com/shorts/", "youtube.com", "/shorts")]
    [InlineData("x.com/home", "x.com", "/home")]
    [InlineData("https://m.facebook.com", "m.facebook.com", "")]
    [InlineData("example.com.", "example.com", "")]
    [InlineData("https://example.com:8443/a", "example.com", "/a")]
    public void Normalizes(string input, string host, string path)
    {
        var entry = UrlNormalizer.Normalize(input);
        Assert.Equal(host, entry.Host);
        Assert.Equal(path, entry.Path);
    }

    [Fact]
    public void ConvertsInternationalDomainToPunycode()
    {
        var entry = UrlNormalizer.Normalize("https://日本語.jp/");
        Assert.Equal("xn--wgv71a119e.jp", entry.Host);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("youtube")]
    [InlineData("ftp://example.com")]
    [InlineData("192.168.0.1")]
    [InlineData("http://[::1]/")]
    [InlineData("http://")]
    public void RejectsInvalidInput(string? input)
    {
        Assert.Throws<ArgumentException>(() => UrlNormalizer.Normalize(input));
    }
}
