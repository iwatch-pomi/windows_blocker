using System.Security.Principal;

namespace WindowsBlocker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Global\WindowsBlocker.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("WindowsBlocker はすでに起動しています。", "WindowsBlocker",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();

        if (!IsAdministrator())
        {
            MessageBox.Show("管理者として実行してください（hosts ファイルとブラウザのポリシーを書き換えるため）。",
                "WindowsBlocker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new MainForm());
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
