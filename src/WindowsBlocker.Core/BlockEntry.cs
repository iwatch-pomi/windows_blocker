namespace WindowsBlocker.Core;

/// <summary>
/// 正規化済みのブロック対象。Host は小文字・punycode・先頭の "www." を除いたもの。
/// Path は空文字（ドメイン全体）か、"/" で始まり末尾の "/" を含まないパス。
/// </summary>
public sealed record BlockEntry(string Host, string Path)
{
    /// <summary>ドメイン全体をブロックするか（パス指定なし）。</summary>
    public bool IsWholeDomain => Path.Length == 0;

    /// <summary>一覧表示・重複判定・解除確認に使うキー（例: "youtube.com/shorts"）。</summary>
    public string Key => Host + Path;

    /// <summary>
    /// Chrome / Edge の URLBlocklist 用の値。
    /// "example.com" はサブドメインも含めてブロックされ、"example.com/path" はそのパス以下をブロックする。
    /// </summary>
    public string ChromiumPattern => Host + Path;

    /// <summary>Firefox の WebsiteFilter 用マッチパターン（"*.example.com" は example.com 自体にも一致）。</summary>
    public string FirefoxPattern => IsWholeDomain
        ? $"*://*.{Host}/*"
        : $"*://*.{Host}{Path}*";

    /// <summary>hosts ファイルに書くホスト名。パス指定の場合は書かない（ドメイン全体が止まってしまうため）。</summary>
    public IReadOnlyList<string> HostsNames => IsWholeDomain
        ? new[] { Host, "www." + Host }
        : Array.Empty<string>();
}
