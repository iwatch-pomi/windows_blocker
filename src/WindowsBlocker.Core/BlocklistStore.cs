using System.Text.Json;

namespace WindowsBlocker.Core;

public sealed class BlockedSite
{
    public string Host { get; set; } = "";
    public string Path { get; set; } = "";
    public DateTime AddedAt { get; set; }

    public BlockEntry ToEntry() => new(Host, Path);
}

public sealed class BlocklistData
{
    public List<BlockedSite> Sites { get; set; } = new();

    /// <summary>解除時に待たされる秒数（衝動的な解除の防止）。</summary>
    public int UnblockWaitSeconds { get; set; } = 60;

    /// <summary>
    /// 対象（"Chrome" / "Edge" / "Firefox"）ごとに、このアプリが前回レジストリに書いた値。
    /// 他者が書いたポリシー値と区別するために使う。
    /// </summary>
    public Dictionary<string, List<string>> AppliedPolicyValues { get; set; } = new();

    public IEnumerable<BlockEntry> Entries => Sites.Select(s => s.ToEntry());

    public bool Contains(BlockEntry entry) =>
        Sites.Any(s => string.Equals(s.ToEntry().Key, entry.Key, StringComparison.OrdinalIgnoreCase));

    public void Add(BlockEntry entry, DateTime addedAt)
    {
        if (Contains(entry)) return;
        Sites.Add(new BlockedSite { Host = entry.Host, Path = entry.Path, AddedAt = addedAt });
    }

    public bool Remove(BlockEntry entry) =>
        Sites.RemoveAll(s => string.Equals(s.ToEntry().Key, entry.Key, StringComparison.OrdinalIgnoreCase)) > 0;
}

public static class BlocklistStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "WindowsBlocker",
        "blocklist.json");

    /// <summary>ファイルが無ければ空のデータを返す。壊れている場合は例外（空で上書きしてブロックが消えないように）。</summary>
    public static BlocklistData Load(string path)
    {
        if (!File.Exists(path)) return new BlocklistData();
        var json = File.ReadAllText(path);
        var data = JsonSerializer.Deserialize<BlocklistData>(json, Options)
                   ?? throw new InvalidDataException($"設定ファイルを読み込めません: {path}");
        data.Sites ??= new();
        data.AppliedPolicyValues ??= new();
        if (data.UnblockWaitSeconds < 0) data.UnblockWaitSeconds = 0;
        return data;
    }

    /// <summary>一時ファイルに書いてから置き換える（書込中に落ちても壊れないように）。</summary>
    public static void Save(string path, BlocklistData data)
    {
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data, Options));
        File.Move(tmp, path, overwrite: true);
    }
}
