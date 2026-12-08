using System.Security.AccessControl;
using System.Security.Principal;

namespace WindowsBlocker;

/// <summary>
/// ブロックリストを置くフォルダー（C:\ProgramData\WindowsBlocker）のアクセス権を
/// 「Administrators と SYSTEM だけが書き込める（Users は読み取りのみ）」に絞る。
/// 既定の ProgramData の継承権限では一般ユーザーがファイルを作成・変更できてしまうため。
/// </summary>
internal static class StoreFolderSecurity
{
    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier LocalSystem = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);

    private const InheritanceFlags Inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

    /// <summary>
    /// フォルダーが無ければ作り、アクセス権と所有者を設定し直す。中のファイルも親の権限を継承するように戻す。
    /// フォルダーや中身がジャンクション / シンボリックリンクの場合は、別の場所の権限を書き換えないよう例外にする。
    /// </summary>
    public static void Harden(string directory)
    {
        var dir = new DirectoryInfo(directory);
        if (!dir.Exists) dir.Create();
        dir.Refresh();
        ThrowIfReparsePoint(dir);

        var security = new DirectorySecurity();
        security.SetOwner(Administrators);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false); // ProgramData からの継承を切る
        security.AddAccessRule(new FileSystemAccessRule(Administrators, FileSystemRights.FullControl, Inherit, PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(LocalSystem, FileSystemRights.FullControl, Inherit, PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.ReadAndExecute, Inherit, PropagationFlags.None, AccessControlType.Allow));
        dir.SetAccessControl(security);

        // 既存のファイル（以前のバージョンや一般ユーザーが作ったもの）も、個別の権限を消して親から継承させる
        foreach (var entry in dir.EnumerateFileSystemInfos("*", SearchOption.TopDirectoryOnly))
        {
            ThrowIfReparsePoint(entry);
            switch (entry)
            {
                case FileInfo file:
                    var fileSecurity = new FileSecurity();
                    fileSecurity.SetOwner(Administrators);
                    fileSecurity.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
                    file.SetAccessControl(fileSecurity);
                    break;
                case DirectoryInfo sub:
                    var subSecurity = new DirectorySecurity();
                    subSecurity.SetOwner(Administrators);
                    subSecurity.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
                    sub.SetAccessControl(subSecurity);
                    break;
            }
        }
    }

    private static void ThrowIfReparsePoint(FileSystemInfo info)
    {
        if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException($"リンク（ジャンクション / シンボリックリンク）になっているため使用できません: {info.FullName}");
    }
}
