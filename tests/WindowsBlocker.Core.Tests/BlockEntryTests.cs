using WindowsBlocker.Core;

namespace WindowsBlocker.Core.Tests;

public class BlockEntryTests
{
    [Fact]
    public void WholeDomainPatterns()
    {
        var e = new BlockEntry("youtube.com", "");
        Assert.True(e.IsWholeDomain);
        Assert.Equal("youtube.com", e.Key);
        Assert.Equal("youtube.com", e.ChromiumPattern);
        Assert.Equal("*://*.youtube.com/*", e.FirefoxPattern);
        Assert.Equal(new[] { "youtube.com", "www.youtube.com" }, e.HostsNames);
    }

    [Fact]
    public void PathPatternsDoNotTouchHosts()
    {
        var e = new BlockEntry("youtube.com", "/shorts");
        Assert.False(e.IsWholeDomain);
        Assert.Equal("youtube.com/shorts", e.Key);
        Assert.Equal("youtube.com/shorts", e.ChromiumPattern);
        Assert.Equal("*://*.youtube.com/shorts*", e.FirefoxPattern);
        Assert.Empty(e.HostsNames);
    }
}
