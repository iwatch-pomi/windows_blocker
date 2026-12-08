namespace WindowsBlocker.Core;

public static class PolicyListMerger
{
    /// <summary>
    /// レジストリにある既存の値のうち、このアプリが前回書いたもの（previouslyManaged）以外は他者の設定として残し、
    /// その後ろに今回の値（desired）を並べたリストを返す。重複は除く。
    /// </summary>
    public static List<string> Merge(
        IEnumerable<string> existing,
        IEnumerable<string> previouslyManaged,
        IEnumerable<string> desired)
    {
        var managed = new HashSet<string>(previouslyManaged, StringComparer.OrdinalIgnoreCase);
        var desiredList = desired.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var desiredSet = new HashSet<string>(desiredList, StringComparer.OrdinalIgnoreCase);

        var result = existing
            .Where(v => !managed.Contains(v) && !desiredSet.Contains(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        result.AddRange(desiredList);
        return result;
    }
}
