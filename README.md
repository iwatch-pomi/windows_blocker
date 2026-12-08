# WindowsBlocker

URL を入力するだけで、Windows 上のブラウザ全体でそのサイトをブロックする個人用アプリです。

- **Chrome / Edge**: 全プロファイル（シークレット / InPrivate を含む）でブロック。ブラウザの設定画面からは解除できません。
- **Firefox**: ブロック（Firefox の再起動後に反映）
- **その他のブラウザ・アプリ**: hosts ファイルでドメインごとブロック
- 登録済みサイトの一覧表示と解除。解除には **待ち時間（既定 60 秒）＋サイト名の手入力** が必要で、衝動的な解除を防ぎます。

## 入手方法

### GitHub Actions でビルドされたものを使う
1. リポジトリの **Actions** タブ → 最新の `build` ワークフローを開く
2. 下部の **Artifacts** から `WindowsBlocker-win-x64` をダウンロードして展開
3. 展開したフォルダーの**中身をすべて** `C:\Program Files\WindowsBlocker\` にコピーする（.NET のインストールは不要）

`Program Files` に置くのは、管理者しか書き換えられない場所だからです。このアプリは管理者権限で動くので、
一般ユーザーが書き換えられる場所（デスクトップやダウンロードなど）に置くと、exe や DLL をすり替えられるおそれがあります。
同じ理由で、.NET の部品を実行時に一時フォルダー（`%TEMP%`）へ展開しない設定でビルドしています（圧縮もしていません）。

### 自分でビルドする（.NET 8 SDK が必要）
```powershell
dotnet publish src/WindowsBlocker/WindowsBlocker.csproj -c Release -o publish
```
`publish` フォルダーに必要なファイルがそろいます（発行の設定は `WindowsBlocker.csproj` にあります）。中身をすべて `C:\Program Files\WindowsBlocker\` にコピーしてください。

### 「スマート アプリ コントロールが…ブロックしました」と出る場合
Windows 11 のスマート アプリ コントロール（SAC）は、署名のない新しい exe を一律でブロックします（特定のアプリだけ許可する設定はありません。置き場所やビルドの設定を変えても、署名がない限り通りません）。
ブロック設定はアプリを閉じても残るので、**サイトを追加・解除するときだけ SAC をオフ**にします。

1. 「Windows セキュリティ」→「アプリとブラウザー コントロール」→「スマート アプリ コントロールの設定」→ **オフ**
2. `WindowsBlocker.exe` を起動してサイトを追加・解除し、アプリを閉じる
3. 同じ画面で SAC を **オン** に戻す

SAC をオフにしたあとオンに戻せるのは、2026 年 4 月以降の更新を適用した Windows 11 です（以前は再インストールが必要でした）。
オンに戻すスイッチがグレーアウトしている場合は、Windows Update で最新にしてください。

## 使い方
1. `WindowsBlocker.exe` をダブルクリック（管理者権限の確認が出るので「はい」）
2. 入力欄に URL かドメインを入れて **ブロック**
   - `youtube.com` … youtube.com とそのサブドメインすべて
   - `https://www.youtube.com/shorts` … そのパス以下だけ（ブラウザのポリシーでのみブロック。hosts には書きません）
3. 解除したいときは一覧で選んで **選択したサイトを解除…** → 待ち時間のあとサイト名を入力

開いているタブは再読み込みすると反映されます。Chrome / Edge は数秒〜数十秒で自動反映されます。
すぐ反映させたい場合は `chrome://policy` / `edge://policy` を開いて「ポリシーを再読み込み」を押してください。

## 仕組み
| 対象 | 書き込み先 |
|---|---|
| Chrome | `HKLM\SOFTWARE\Policies\Google\Chrome\URLBlocklist` |
| Edge | `HKLM\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist` |
| Firefox | `HKLM\SOFTWARE\Policies\Mozilla\Firefox\WebsiteFilter\Block` |
| hosts | `C:\Windows\System32\drivers\etc\hosts` の `# >>> WindowsBlocker` 〜 `# <<< WindowsBlocker` 区間 |

- ブロックリストの本体は `C:\ProgramData\WindowsBlocker\blocklist.json` です。
  起動のたびに、このフォルダーのアクセス権を「Administrators と SYSTEM はフルコントロール、Users は読み取りのみ」に設定し直します
  （ProgramData からの継承は切ります。中のファイルも所有者を Administrators にし、このフォルダーの権限を継承させます）。
  フォルダーやファイルがジャンクション / シンボリックリンクになっている場合は、別の場所の権限を書き換えないよう起動を中止します。
- 読み込み時に、各エントリを URL 入力時と同じルールでもう一度チェックします。不正なエントリ（改行の混入、IP アドレスなど）は
  警告を出して無視し、設定ファイルからも削除します。表記ゆれ（`WWW.Example.com/path/` など）は正規化して重複をまとめます。
- 他のソフトや自分で書いたポリシー値・hosts の行はそのまま残し、このアプリが書いた分だけを管理します。
- 起動時に毎回リストを反映し直すので、手で消してしまった場合も起動すれば元に戻ります。
- 解除の待ち時間は `blocklist.json` の `UnblockWaitSeconds` で変えられます（アプリ再起動後に有効）。

## 注意点
- ポリシーを使うため、Chrome / Edge に「このブラウザは組織によって管理されています」と表示されます（ブラウザの仕様です）。
- Windows Defender が、有名サイトの hosts 追記を「hosts の改ざん」として検出・元に戻すことがあります。
  その場合も Chrome / Edge / Firefox はポリシー側でブロックされ続けます。
- 衝動を抑えるための個人用ツールです。管理者権限を持つ本人がレジストリや hosts を直接編集すれば解除できます。

## 動作確認チェックリスト
1. exe を起動 → `youtube.com` を追加 → 状態欄がすべて `[OK]`
2. Chrome の複数プロファイルと Edge で youtube.com を開く → ブロック画面になる。`chrome://policy` に `URLBlocklist` が表示される
3. Firefox を再起動して開く → ブロックされる。`about:policies` に `WebsiteFilter` が表示される
4. コマンドプロンプトで `ping youtube.com` → `0.0.0.0`（または `::`）に解決される
5. 一覧から解除 → 待ち時間とサイト名入力のあと、各ブラウザで再び開ける・hosts の管理区間から消えている

## 完全に削除する（アンインストール）
アプリで全サイトを解除してから exe と `C:\ProgramData\WindowsBlocker` を削除するのが確実です。
手動で消す場合は、管理者として次を実行し、hosts の `# >>> WindowsBlocker` 〜 `# <<< WindowsBlocker` の区間を削除してください。
```powershell
reg delete "HKLM\SOFTWARE\Policies\Google\Chrome\URLBlocklist" /f
reg delete "HKLM\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist" /f
reg delete "HKLM\SOFTWARE\Policies\Mozilla\Firefox\WebsiteFilter\Block" /f
Remove-Item -Recurse "C:\ProgramData\WindowsBlocker"
```
（上の `reg delete` は、他のソフトが同じキーに書いた値も消します。）

## 開発
```
src/WindowsBlocker.Core/        URL の正規化、hosts 区間の書き換えなどの純ロジック（どの OS でもテスト可）
src/WindowsBlocker/             WinForms アプリ本体（レジストリ・hosts への書き込み、画面）
tests/WindowsBlocker.Core.Tests xUnit テスト
```
```bash
dotnet test tests/WindowsBlocker.Core.Tests
```
