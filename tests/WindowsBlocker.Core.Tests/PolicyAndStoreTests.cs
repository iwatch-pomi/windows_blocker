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
            var loaded = BlocklistStore.Load(path);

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
        var data = BlocklistStore.Load(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid() + ".json"));
        Assert.Empty(data.Sites);
        Assert.Equal(60, data.UnblockWaitSeconds);
    }
}
