using System.Runtime.InteropServices;
using System.Text;
using WindowsBlocker.Core;

namespace WindowsBlocker;

internal static class HostsFileWriter
{
    public static string HostsPath =>
        Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");

    // Latin1 は全バイトをそのまま往復できるので、既存の行（他の文字コードのコメント等）を壊さない
    private static readonly Encoding FileEncoding = Encoding.Latin1;

    public static void Apply(IEnumerable<string> hostNames)
    {
        var path = HostsPath;
        var original = File.Exists(path) ? File.ReadAllText(path, FileEncoding) : "";
        var updated = HostsSection.Apply(original, hostNames);

        if (updated != original)
        {
            // 置き換えではなく上書きする（hosts のアクセス権を変えないため）。
            // ウイルス対策ソフトや DNS Client が一時的に掴んでいることがあるのでリトライする。
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    File.WriteAllText(path, updated, FileEncoding);
                    break;
                }
                catch (IOException) when (attempt < 5)
                {
                    Thread.Sleep(300 * attempt);
                }
            }
        }

        DnsFlushResolverCache();
    }

    [DllImport("dnsapi.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DnsFlushResolverCache();
}
