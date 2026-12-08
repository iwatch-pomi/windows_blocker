using WindowsBlocker.Core;

namespace WindowsBlocker.Core.Tests;

public class PolicyListMergerTests
{
    [Fact]
    public void KeepsForeignValuesAndReplacesManagedOnes()
    {
        var existing = new[] { "corp-blocked.com", "old.com", "keep.com" };
        var previouslyManaged = new[] { "old.com", "keep.com" };
        var desired = new[] { "keep.com", "new.com" };

        var result = PolicyListMerger.Merge(existing, previouslyManaged, desired);

        Assert.Equal(new[] { "corp-blocked.com", "keep.com", "new.com" }, result);
    }

    [Fact]
    public void EmptyDesiredRemovesOnlyManagedValues()
    {
        var result = PolicyListMerger.Merge(new[] { "a.com", "b.com" }, new[] { "b.com" }, Array.Empty<string>());
        Assert.Equal(new[] { "a.com" }, result);
    }

    [Fact]
    public void DoesNotDuplicateWhenSameValueAlreadyExists()
    {
        var result = PolicyListMerger.Merge(new[] { "a.com" }, Array.Empty<string>(), new[] { "a.com" });
        Assert.Equal(new[] { "a.com" }, result);
    }
}

public class BlocklistStoreTests
{
    [Fact]
    public void SaveAndLoadRoundTrip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wb-test-" + Guid.NewGuid());
        var path = Path.Combine(dir, "blocklist.json");
        try
        {
            var data = new BlocklistData { UnblockWaitSeconds = 30 };
            data.Add(new BlockEntry("youtube.com", ""), new DateTime(2026, 1, 2, 3, 4, 5));
            data.Add(new BlockEntry("youtube.com", ""), DateTime.Now); // 重複は無視
            data.Add(new BlockEntry("x.com", "/home"), DateTime.Now);
            data.AppliedPolicyValues["Chrome"] = new() { "youtube.com" };

            BlocklistStore.Save(path, data);
            var result = BlocklistStore.Load(path);
            var loaded = result.Data;

            Assert.Empty(result.Rejected);
            Assert.Equal(30, loaded.UnblockWaitSeconds);
            Assert.Equal(new[] { "youtube.com", "x.com/home" }, loaded.Entries.Select(e => e.Key));
            Assert.Equal(new[] { "youtube.com" }, loaded.AppliedPolicyValues["Chrome"]);

            Assert.True(loaded.Remove(new BlockEntry("YOUTUBE.com", "")));
            Assert.Equal(new[] { "x.com/home" }, loaded.Entries.Select(e => e.Key));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void MissingFileGivesEmptyData()
    {
        var result = BlocklistStore.Load(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid() + ".json"));
        var data = result.Data;
        Assert.Empty(data.Sites);
        Assert.Empty(result.Rejected);
        Assert.Equal(60, data.UnblockWaitSeconds);
    }

    [Fact]
    public void LoadRevalidatesEntriesAndDropsInvalidOnes()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wb-test-" + Guid.NewGuid());
        var path = Path.Combine(dir, "blocklist.json");
        try
        {
            Directory.CreateDirectory(dir);
            // 手で編集された想定: 正規化されていない値、改行の混入、IP、重複、null
            File.WriteAllText(path, """
                {
                  "Sites": [
                    { "Host": "WWW.YouTube.com", "Path": "/shorts/", "AddedAt": "2026-01-01T00:00:00" },
                    { "Host": "a.com\r\n1.2.3.4 bank.example", "Path": "", "AddedAt": "2026-01-01T00:00:00" },
                    { "Host": "192.168.0.1", "Path": "", "AddedAt": "2026-01-01T00:00:00" },
                    { "Host": "youtube.com", "Path": "/shorts", "AddedAt": "2026-02-01T00:00:00" },
                    { "Host": null, "Path": null, "AddedAt": "2026-01-01T00:00:00" },
                    { "Host": "x.com", "Path": "", "AddedAt": "2026-03-01T00:00:00" }
                  ],
                  "UnblockWaitSeconds": -5
                }
                """);

            var result = BlocklistStore.Load(path);

            Assert.Equal(new[] { "youtube.com/shorts", "x.com" }, result.Data.Entries.Select(e => e.Key));
            Assert.Equal(new DateTime(2026, 1, 1), result.Data.Sites[0].AddedAt);
            Assert.Equal(3, result.Rejected.Count);
            Assert.All(result.Rejected, r => Assert.DoesNotContain("\n", r));
            Assert.Equal(0, result.Data.UnblockWaitSeconds);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Theory]
    [InlineData("youtube.com", "")]
    [InlineData("youtube.com", "/shorts")]
    [InlineData("xn--wgv71a119e.jp", "/a%20b")]
    public void NormalizationIsIdempotentForSavedEntries(string host, string path)
    {
        var data = new BlocklistData();
        data.Add(new BlockEntry(host, path), DateTime.Now);
        Assert.Empty(data.NormalizeSites());
        Assert.Equal(host + path, Assert.Single(data.Entries).Key);
    }
}
