# KanoAyu Antigravity Backup - Windows版 移植仕様書

本書は、macOS向けに開発された「KanoAyu Antigraviti_Backup」をWindows環境（C# .NET 8 / WPF または WinUI 3）へ移植・実装するための完全仕様書です。
Mac版とのデータ互換性を維持し、Windowsの作法（タスクトレイ常駐、レジストリ自動起動など）に準拠した設計を定義します。

---

## 1. システム要件 & 推奨技術スタック

- **対象OS**: Windows 10 (Build 19041以上) / Windows 11
- **フレームワーク**: .NET 8.0 (または .NET 9.0)
- **UIフレームワーク**: WPF (Windows Presentation Foundation) + ModernWpfUI / MaterialDesignThemes または WinUI 3 (Windows App SDK)
- **常駐方式**: `System.Windows.Forms.NotifyIcon` または `H.NotifyIcon.Wpf` (WPF用タスクトレイ常駐ライブラリ)
- **パッケージング**: 単一実行可能ファイル (Single-file self-contained publish)

---

## 2. Windows 環境におけるパス構成

| 項目 | Mac版パス | Windows版パス |
| :--- | :--- | :--- |
| **デフォルトAntigravity設定** | `~/.gemini` | `%USERPROFILE%\.gemini` |
| **アプリ設定保存先** | `~/Library/Application Support/KanoAyuAntigraviti_Backup/config.json` | `%APPDATA%\KanoAyuAntigraviti_Backup\config.json` |
| **テンプレート保存先** | `~/Library/Application Support/KanoAyuAntigraviti_Backup/templates.json` | `%APPDATA%\KanoAyuAntigraviti_Backup\templates.json` |
| **デフォルトバックアップ保存先** | `~/Documents/KanoAyuAntigraviti_Backups` | `%USERPROFILE%\Documents\KanoAyuAntigraviti_Backups` |

---

## 3. 主要機能の移植設計

### 3.1 タスクトレイ常駐 (NotifyIcon / Taskbar Tray)
- アプリ起動時、タスクトレイ（通知領域）にアイコンを表示。
- ウィンドウを「✕」ボタンで閉じてもアプリは終了せず、タスクトレイに最小化・常駐。
- **タスクトレイ右クリックメニュー**:
  - `KanoAyu Antigravity Backup` (ヘッダー・無効化項目)
  - `最終バックアップ: YYYY/MM/DD HH:mm` (ステータス表示)
  - `次回予定: HH:mm` (自動実行時のみ)
  - `--- (セパレーター) ---`
  - `今すぐバックアップを実行`
  - `プロンプトテンプレートを適用 >` (サブメニュー: ひよりんモード / コーディング特化 / カスタム...)
  - `--- (セパレーター) ---`
  - `管理ダッシュボードを開く...`
  - `--- (セパレーター) ---`
  - `終了`
- **タスクトレイアイコンのダブルクリック**: メインダッシュボード画面を開く。

### 3.2 ログイン時自動起動 (Launch at Startup)
- Windows ではレジストリ `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` を利用。
- **有効化**:
  ```csharp
  using Microsoft.Win32;
  
  public static void SetStartup(bool enable) {
      string runKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
      using (RegistryKey key = Registry.CurrentUser.OpenSubKey(runKey, true)) {
          if (enable) {
              string appPath = Process.GetCurrentProcess().MainModule.FileName;
              key.SetValue("KanoAyuAntigravitiBackup", $"\"{appPath}\" --minimized");
          } else {
              key.DeleteValue("KanoAyuAntigravitiBackup", false);
          }
      }
  }
  ```

### 3.3 バックアップエンジン (BackupService)
- `System.IO` を使用し、対象フォルダ（`%USERPROFILE%\.gemini`）から対象拡張子（`.md`, `.json`, `.pbtxt` 等）を再帰探索。
- バックアップ先（`%USERPROFILE%\Documents\KanoAyuAntigraviti_Backups\snapshots\snapshot_YYYYMMDD_HHmmss\data`）へディレクトリ構造を保持してコピー。
- メタデータ `snapshot.json` およびルートの `history.json` を JSON シリアライズ（`System.Text.Json`）。
- 最大保持世代数を超えたスナップショットの自動削除。

### 3.4 復元エンジン (RestoreService)
- 復元実行前に自動で `BackupTriggerType.PreRestoreSafety`（復元前自動退避）スナップショットを作成。
- スナップショット内の `data\` フォルダから `%USERPROFILE%\.gemini\` へファイルを復元。
- 復元スコープ（すべて / Markdownのみ / 設定ファイルのみ）に応じたフィルタリング。

### 3.5 プロンプトテンプレート管理 (TemplateService)
- `%APPDATA%\KanoAyuAntigraviti_Backup\templates.json` でテンプレートを管理。
- 初回起動時にプリセット（和泉妃愛モード、コーディング特化モード等）を自動生成。
- テンプレート選択時、`%USERPROFILE%\.gemini\GEMINI.md` に UTF-8 で上書き保存。
- 現在の `GEMINI.md` からの取り込み機能。

### 3.6 定期タイマー (AutoBackupManager)
- `System.Timers.Timer` または `System.Threading.PeriodicTimer` を使用。
- 設定されたインターバル（30分 / 1時間 / 3時間 / 6時間 / 12時間 / 24時間）ごとにバックグラウンドスレッドでバックアップを実行。

---

## 4. UI 画面構成 (WPF / XAML)

1. **DashboardView (ダッシュボード)**:
   - 最終バックアップ情報、次回自動実行日時、スナップショット総数カード
   - 「今すぐバックアップ」ボタン
   - クイックリンク（保存先フォルダを開く、設定フォルダを開く）
   - 最近のスナップショットリスト
2. **BackupHistoryView (履歴・復元)**:
   - 左ペイン: スナップショット一覧（日時・トリガー・ファイル数・サイズ）
   - 右ペイン: 含まれるファイル一覧、復元スコープ選択ラジオ、復元実行ボタン、スナップショット削除ボタン
3. **TemplateManagerView (プロンプト管理)**:
   - 左ペイン: テンプレート一覧、新規作成ボタン、GEMINI.md取込ボタン
   - 右ペイン: タイトル、種別コンボ、対象ファイル名、説明、Markdownエディタ（AvalonEdit または TextBox）、適用ボタン、保存ボタン
4. **SettingsView (環境設定)**:
   - バックアップ対象フォルダパス（フォルダ選択ダイアログ）
   - バックアップ保存先フォルダパス
   - 対象ファイル拡張子一覧
   - 定期バックアップ間隔
   - Windows起動時の自動起動
   - 最大保持世代数

---

## 5. データ形式共通仕様
Mac版とWindows版は同一のJSON形式・ディレクトリ構造を採用しているため、バックアップデータフォルダ（外付けドライブやOneDrive/Google Drive/Dropbox等のクラウドストレージ）を介して Mac ↔ Windows 間でバックアップ・復元・同期が可能です。
詳細は `Win/Data_Format_Spec.md` を参照してください。
