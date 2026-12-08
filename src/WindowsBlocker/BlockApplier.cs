using WindowsBlocker.Core;

namespace WindowsBlocker;

internal sealed record ApplyResult(string Target, bool Success, string Message);

/// <summary>ブロックリストを Chrome / Edge / Firefox のポリシーと hosts ファイルに反映する。</summary>
internal static class BlockApplier
{
    private static readonly (string Name, string Key, Func<BlockEntry, string> Pattern)[] PolicyTargets =
    {
        ("Chrome", RegistryPolicyWriter.ChromeKey, e => e.ChromiumPattern),
        ("Edge", RegistryPolicyWriter.EdgeKey, e => e.ChromiumPattern),
        ("Firefox", RegistryPolicyWriter.FirefoxKey, e => e.FirefoxPattern),
    };

    /// <summary>
    /// 反映する。成功した対象については data.AppliedPolicyValues を更新するので、呼び出し後に保存すること。
    /// 1 つの対象が失敗しても他の対象は続けて処理する。
    /// </summary>
    public static List<ApplyResult> Apply(BlocklistData data)
    {
        var entries = data.Entries.ToList();
        var results = new List<ApplyResult>();

        foreach (var (name, key, pattern) in PolicyTargets)
        {
            try
            {
                var desired = entries.Select(pattern).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var previous = data.AppliedPolicyValues.TryGetValue(name, out var p) ? p : new List<string>();
                var merged = PolicyListMerger.Merge(RegistryPolicyWriter.ReadList(key), previous, desired);

                RegistryPolicyWriter.WriteList(key, merged);
                data.AppliedPolicyValues[name] = desired;
                results.Add(new ApplyResult(name, true, $"{desired.Count} 件"));
            }
            catch (Exception ex)
            {
                results.Add(new ApplyResult(name, false, ex.Message));
            }
        }

        try
        {
            var names = entries.SelectMany(e => e.HostsNames).ToList();
            HostsFileWriter.Apply(names);
            results.Add(new ApplyResult("hosts", true, $"{names.Count} ホスト名"));
        }
        catch (Exception ex)
        {
            results.Add(new ApplyResult("hosts", false, ex.Message));
        }

        return results;
    }
}
