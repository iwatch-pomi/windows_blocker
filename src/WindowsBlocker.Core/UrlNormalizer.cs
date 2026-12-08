namespace WindowsBlocker.Core;

public static class UrlNormalizer
{
    /// <summary>
    /// ユーザー入力（"https://www.YouTube.com/shorts?x=1"、"youtube.com" など）を BlockEntry に変換する。
    /// クエリ・フラグメントは捨てる。不正な入力は ArgumentException。
    /// </summary>
    public static BlockEntry Normalize(string? input)
    {
        var text = (input ?? "").Trim();
        if (text.Length == 0)
            throw new ArgumentException("URL またはドメインを入力してください。");

        if (!text.Contains("://", StringComparison.Ordinal))
            text = "http://" + text;

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
            throw new ArgumentException($"URL として解釈できません: {input}");

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("http / https の URL かドメインを入力してください。");

        if (uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6)
            throw new ArgumentException("IP アドレスは指定できません。ドメイン名を入力してください。");

        var host = uri.IdnHost.ToLowerInvariant().TrimEnd('.');
        if (host.StartsWith("www.", StringComparison.Ordinal))
            host = host.Substring(4);

        if (!host.Contains('.') || host.StartsWith('.') || host.Contains(".."))
            throw new ArgumentException($"ドメイン名が正しくありません: {input}");

        var path = uri.AbsolutePath.TrimEnd('/');

        return new BlockEntry(host, path);
    }
}
