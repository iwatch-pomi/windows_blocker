using System.Text;

namespace WindowsBlocker.Core;

/// <summary>hosts ファイル内の、このアプリが管理する区間を書き換える純関数群。</summary>
public static class HostsSection
{
    public const string StartMarker = "# >>> WindowsBlocker (managed section - do not edit)";
    public const string EndMarker = "# <<< WindowsBlocker";

    /// <summary>
    /// original から既存の管理区間を取り除き、hostNames が 1 つ以上あれば末尾に新しい管理区間を追加したテキストを返す。
    /// 管理区間の外側の行はそのまま保持する。
    /// </summary>
    public static string Apply(string original, IEnumerable<string> hostNames)
    {
        var newline = original.Contains("\r\n", StringComparison.Ordinal) || original.Length == 0 ? "\r\n" : "\n";
        var lines = SplitLines(original);

        var kept = new List<string>();
        var inSection = false;
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (!inSection && trimmed == StartMarker) { inSection = true; continue; }
            if (inSection)
            {
                if (trimmed == EndMarker) inSection = false;
                continue;
            }
            kept.Add(line);
        }

        // 管理区間の直前に入れていた空行を取り除いてから付け直す（繰り返し適用しても空行が増えないように）
        while (kept.Count > 0 && kept[^1].Trim().Length == 0)
            kept.RemoveAt(kept.Count - 1);

        var names = hostNames
            .Select(h => h.Trim().ToLowerInvariant())
            .Where(h => h.Length > 0)
            .Distinct()
            .ToList();

        var sb = new StringBuilder();
        foreach (var line in kept)
            sb.Append(line).Append(newline);

        if (names.Count > 0)
        {
            if (kept.Count > 0) sb.Append(newline);
            sb.Append(StartMarker).Append(newline);
            foreach (var name in names)
            {
                sb.Append("0.0.0.0 ").Append(name).Append(newline);
                sb.Append(":: ").Append(name).Append(newline);
            }
            sb.Append(EndMarker).Append(newline);
        }

        return sb.ToString();
    }

    private static List<string> SplitLines(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }
}
