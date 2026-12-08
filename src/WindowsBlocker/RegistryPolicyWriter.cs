using Microsoft.Win32;

namespace WindowsBlocker;

/// <summary>HKLM\SOFTWARE\Policies 配下のリスト型ポリシー（値名 "1","2",… の REG_SZ）を読み書きする。</summary>
internal static class RegistryPolicyWriter
{
    public const string ChromeKey = @"SOFTWARE\Policies\Google\Chrome\URLBlocklist";
    public const string EdgeKey = @"SOFTWARE\Policies\Microsoft\Edge\URLBlocklist";
    public const string FirefoxKey = @"SOFTWARE\Policies\Mozilla\Firefox\WebsiteFilter\Block";

    private static RegistryKey OpenHklm() =>
        RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);

    public static List<string> ReadList(string keyPath)
    {
        using var hklm = OpenHklm();
        using var key = hklm.OpenSubKey(keyPath);
        if (key is null) return new List<string>();

        return key.GetValueNames()
            .Select(name => (ok: int.TryParse(name, out var n), n, name))
            .Where(x => x.ok)
            .OrderBy(x => x.n)
            .Select(x => key.GetValue(x.name) as string)
            .Where(v => !string.IsNullOrEmpty(v))
            .Select(v => v!)
            .ToList();
    }

    /// <summary>番号付きの値をすべて書き直す。空ならキーごと削除する。</summary>
    public static void WriteList(string keyPath, IReadOnlyList<string> values)
    {
        using var hklm = OpenHklm();
        if (values.Count == 0)
        {
            hklm.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
            return;
        }

        using var key = hklm.CreateSubKey(keyPath, writable: true);
        foreach (var name in key.GetValueNames().Where(n => int.TryParse(n, out _)))
            key.DeleteValue(name, throwOnMissingValue: false);

        for (var i = 0; i < values.Count; i++)
            key.SetValue((i + 1).ToString(), values[i], RegistryValueKind.String);
    }
}
