namespace WindowsBlocker;

/// <summary>
/// 解除の確認ダイアログ。衝動的な解除を防ぐため、待ち時間が終わるまで入力できず、
/// さらにサイト名を正確に打ち込まないと解除ボタンが押せない。
/// </summary>
internal sealed class UnblockDialog : Form
{
    private readonly string _key;
    private readonly Label _countdownLabel = new() { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont!.FontFamily, 14f, FontStyle.Bold) };
    private readonly TextBox _confirmBox = new() { Dock = DockStyle.Fill, Enabled = false };
    private readonly Button _unblockButton = new() { Text = "解除する", AutoSize = true, Enabled = false, DialogResult = DialogResult.OK };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private int _remaining;

    public UnblockDialog(string key, int waitSeconds)
    {
        _key = key;
        _remaining = Math.Max(0, waitSeconds);

        Text = "ブロックの解除";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(12);

        var cancelButton = new Button { Text = "やめる", AutoSize = true, DialogResult = DialogResult.Cancel };
        CancelButton = cancelButton;
        AcceptButton = _unblockButton;

        var layout = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            Text = $"「{key}」のブロックを解除しようとしています。\r\n\r\n" +
                   "本当に必要ですか？ 少し待ってから、もう一度考えてみてください。",
        });
        layout.Controls.Add(_countdownLabel);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = $"解除するには、下の欄に次の文字をそのまま入力してください:\r\n{key}",
            Margin = new Padding(3, 12, 3, 3),
        });
        layout.Controls.Add(_confirmBox);

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(_unblockButton);
        layout.Controls.Add(buttons);
        Controls.Add(layout);

        _confirmBox.TextChanged += (_, _) => UpdateButton();
        _timer.Tick += (_, _) => Tick();
        Load += (_, _) =>
        {
            UpdateCountdown();
            if (_remaining > 0) _timer.Start();
        };
        FormClosed += (_, _) => _timer.Dispose();
    }

    private void Tick()
    {
        _remaining--;
        UpdateCountdown();
        if (_remaining <= 0) _timer.Stop();
    }

    private void UpdateCountdown()
    {
        if (_remaining > 0)
        {
            _countdownLabel.Text = $"あと {_remaining} 秒お待ちください…";
            _confirmBox.Enabled = false;
        }
        else
        {
            _countdownLabel.Text = "入力できます。";
            _confirmBox.Enabled = true;
            _confirmBox.Focus();
        }
        UpdateButton();
    }

    private void UpdateButton() =>
        _unblockButton.Enabled = _remaining <= 0 &&
                                 string.Equals(_confirmBox.Text.Trim(), _key, StringComparison.Ordinal);
}
