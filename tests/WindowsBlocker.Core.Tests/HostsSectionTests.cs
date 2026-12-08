using WindowsBlocker.Core;

namespace WindowsBlocker.Core.Tests;

public class HostsSectionTests
{
    private const string Original =
        "# Copyright (c) Microsoft Corp.\r\n" +
        "#\r\n" +
        "127.0.0.1 my.local.dev\r\n";

    [Fact]
    public void AddsSectionAtEndAndKeepsExistingLines()
    {
        var result = HostsSection.Apply(Original, new[] { "youtube.com", "www.youtube.com" });

        Assert.StartsWith(Original, result);
        Assert.Contains("\r\n" + HostsSection.StartMarker + "\r\n", result);
        Assert.Contains("0.0.0.0 youtube.com\r\n", result);
        Assert.Contains(":: youtube.com\r\n", result);
        Assert.Contains("0.0.0.0 www.youtube.com\r\n", result);
        Assert.EndsWith(HostsSection.EndMarker + "\r\n", result);
    }

    [Fact]
    public void ReapplyingIsIdempotent()
    {
        var once = HostsSection.Apply(Original, new[] { "a.com" });
        var twice = HostsSection.Apply(once, new[] { "a.com" });
        Assert.Equal(once, twice);
    }

    [Fact]
    public void ReplacesPreviousSection()
    {
        var first = HostsSection.Apply(Original, new[] { "a.com", "b.com" });
        var second = HostsSection.Apply(first, new[] { "c.com" });

        Assert.DoesNotContain("a.com", second);
        Assert.DoesNotContain("b.com", second);
        Assert.Contains("0.0.0.0 c.com", second);
        Assert.Single(second.Split(HostsSection.StartMarker)[1..]);
    }

    [Fact]
    public void EmptyListRemovesSectionAndRestoresOriginal()
    {
        var withSection = HostsSection.Apply(Original, new[] { "a.com" });
        var restored = HostsSection.Apply(withSection, Array.Empty<string>());
        Assert.Equal(Original, restored);
    }

    [Fact]
    public void KeepsLinesAfterSection()
    {
        var withSection = HostsSection.Apply(Original, new[] { "a.com" }) + "10.0.0.1 added.later\r\n";
        var result = HostsSection.Apply(withSection, new[] { "b.com" });

        Assert.Contains("10.0.0.1 added.later", result);
        Assert.Contains("127.0.0.1 my.local.dev", result);
        Assert.DoesNotContain("a.com", result);
    }

    [Fact]
    public void PreservesLfNewlines()
    {
        var result = HostsSection.Apply("127.0.0.1 localhost\n", new[] { "a.com" });
        Assert.DoesNotContain("\r\n", result);
        Assert.Contains("\n0.0.0.0 a.com\n", result);
    }

    [Fact]
    public void WorksOnEmptyFile()
    {
        var result = HostsSection.Apply("", new[] { "a.com" });
        Assert.StartsWith(HostsSection.StartMarker, result);
        Assert.Equal("", HostsSection.Apply(result, Array.Empty<string>()));
    }
}
