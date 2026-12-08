using WindowsBlocker.Core;

namespace WindowsBlocker;

internal sealed class MainForm : Form
{
    private readonly string _storePath = BlocklistStore.DefaultPath;
    private BlocklistData _data = new();

    private readonly TextBox _urlBox = new() { Dock = DockStyle.Fill, PlaceholderText = "例: youtube.com / https://www.youtube.com/shorts" };
    private readonly Button _addButton = new() { Text = "ブロック", AutoSize = true };
    private readonly ListView _list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
    };
    private readonly Button _removeButton = new() { Text = "選択したサイトを解除…", AutoSize = true, Enabled = false };
    private readonly Button _reapplyButton = new() { Text = "再適用", AutoSize = true };
    private readonly TextBox _statusBox = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
    };

    public MainForm()
    {
        Text = "WindowsBlocker - サイトブロッカー";
        Font = new Font("Yu Gothic UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(640, 520);
        MinimumSize = new Size(480, 400);
        StartPosition = FormStartPosition.CenterScreen;
        AcceptButton = _addButton;

        _list.Columns.Add("サイト", 300);
        _list.Columns.Add("ブロック範囲", 160);
        _list.Columns.Add("追加日時", 140);

        var inputRow = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Fill, AutoSize = true };
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputRow.Controls.Add(_urlBox, 0, 0);
        inputRow.Controls.Add(_addButton, 1, 0);

        var buttonRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttonRow.Controls.Add(_removeButton);
        buttonRow.Controls.Add(_reapplyButton);

        var layout = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // 説明
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // 入力
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 70));    // 一覧
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // ボタン
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 30));    // 状態
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "ブロックしたい URL かドメインを入力して「ブロック」を押してください。\r\n" +
                   "Chrome / Edge（全プロファイル）、Firefox、hosts ファイルに反映されます。",
            Margin = new Padding(3, 0, 3, 6),
        });
        layout.Controls.Add(inputRow);
        layout.Controls.Add(_list);
        layout.Controls.Add(buttonRow);
        layout.Controls.Add(_statusBox);
        Controls.Add(layout);

        _addButton.Click += (_, _) => AddFromInput();
        _removeButton.Click += (_, _) => RemoveSelected();
        _reapplyButton.Click += (_, _) => ApplyAndSave("再適用しました。");
        _list.SelectedIndexChanged += (_, _) => _removeButton.Enabled = _list.SelectedItems.Count > 0;
        Load += (_, _) => OnLoaded();
    }

    private void OnLoaded()
    {
        var storeDir = Path.GetDirectoryName(_storePath)!;
        try
        {
            // 読み込む前に、管理者と SYSTEM 以外が書き換えられないようにしておく
            StoreFolderSecurity.Harden(storeDir);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"設定フォルダーのアクセス権を設定できませんでした。\r\n{storeDir}\r\n\r\n{ex.Message}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            BeginInvoke(Close);
            return;
        }

        IReadOnlyList<string> rejected;
        try
        {
            (_data, rejected) = BlocklistStore.Load(_storePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"設定ファイルを読み込めませんでした。\r\n{_storePath}\r\n\r\n{ex.Message}\r\n\r\n" +
                "ファイルを修正するか削除してから、もう一度起動してください。",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            BeginInvoke(Close);
            return;
        }

        if (rejected.Count > 0)
        {
            MessageBox.Show(this,
                "設定ファイルに不正なエントリがあったため、無視しました（設定ファイルからも削除されます）。\r\n\r\n" +
                string.Join("\r\n", rejected.Take(20)) +
                (rejected.Count > 20 ? $"\r\n…ほか {rejected.Count - 20} 件" : ""),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        RefreshList();
        // 起動時にも反映し直して、手動変更などによるずれを修復する
        ApplyAndSave("起動時に現在のブロックリストを反映しました。");
    }

    private void AddFromInput()
    {
        BlockEntry entry;
        try
        {
            entry = UrlNormalizer.Normalize(_urlBox.Text);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_data.Contains(entry))
        {
            MessageBox.Show(this, $"「{entry.Key}」はすでにブロックされています。", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _data.Add(entry, DateTime.Now);
        _urlBox.Clear();
        RefreshList();
        ApplyAndSave($"「{entry.Key}」をブロックしました。開いているタブは再読み込みすると反映されます。");
    }

    private void RemoveSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not BlockEntry entry) return;

        using (var dialog = new UnblockDialog(entry.Key, _data.UnblockWaitSeconds))
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
        }

        _data.Remove(entry);
        RefreshList();
        ApplyAndSave($"「{entry.Key}」のブロックを解除しました。");
    }

    private void ApplyAndSave(string headline)
    {
        UseWaitCursor = true;
        try
        {
            var results = BlockApplier.Apply(_data);
            string saveError = "";
            try
            {
                BlocklistStore.Save(_storePath, _data);
            }
            catch (Exception ex)
            {
                saveError = $"\r\n[失敗] 設定ファイルの保存: {ex.Message}";
            }

            var lines = results.Select(r => r.Success
                ? $"[OK]   {r.Target}: {r.Message}"
                : $"[失敗] {r.Target}: {r.Message}");
            _statusBox.Text =
                $"{DateTime.Now:HH:mm:ss}  {headline}\r\n" +
                string.Join("\r\n", lines) + saveError + "\r\n" +
                "※ Firefox はブラウザの再起動後に反映されます。";
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void RefreshList()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var site in _data.Sites.OrderBy(s => s.Host).ThenBy(s => s.Path))
        {
            var entry = site.ToEntry();
            var scope = entry.IsWholeDomain ? "ドメイン全体" : "このパス以下（ブラウザのみ）";
            var item = new ListViewItem(new[] { entry.Key, scope, site.AddedAt.ToString("yyyy/MM/dd HH:mm") })
            {
                Tag = entry,
            };
            _list.Items.Add(item);
        }
        _list.EndUpdate();
        _removeButton.Enabled = _list.SelectedItems.Count > 0;
    }
}
