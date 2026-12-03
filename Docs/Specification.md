# KanoAyu Antigravity Backup (Windows版) 仕様書

## 1. データ構造仕様 (Mac版完全互換)

### 1.1 バックアップ先ディレクトリ構造
```text
<バックアップ保存先ルート>/
├── history.json                      # スナップショット履歴一覧メタデータ
└── snapshots/                        # スナップショット格納ルート
    ├── YYYY-MM-DD/                   # 日付別フォルダ
    │   ├── snapshot_HHmmss/          # スナップショットフォルダ
    │   │   ├── snapshot.json         # 当該スナップショットの詳細メタデータ
    │   │   └── data/                 # バックアップ対象ファイル実体群
    │   └── snapshot_HHmmss_1/        # 同秒重複時の自動連番フォルダ
```

### 1.2 メタデータ仕様

#### `snapshot.json`
```json
{
  "id": "2026-08-28/snapshot_184500",
  "createdAt": "2026-08-28T09:45:00Z",
  "triggerType": "手動",
  "filesCount": 8,
  "totalSizeBytes": 1048576,
  "relativeFilePaths": [
    "GEMINI.md",
    "settings.json",
    "antigravity/antigravity_state.pbtxt"
  ],
  "note": null
}
```

#### `history.json`
各スナップショットの `snapshot.json` と同等のメタデータオブジェクトを降順（最新が先頭）の配列で保持。

#### `config.json`（保存先: `%APPDATA%\KanoAyuAntigraviti_Backup\config.json`）
```json
{
  "sourceDirectories": [
    "C:\\Users\\username\\.gemini"
  ],
  "destinationDirectory": "C:\\Users\\username\\Documents\\KanoAyuAntigraviti_Backups",
  "targetExtensions": [
    "md",
    "json",
    "pbtxt",
    "yaml",
    "yml",
    "txt",
    "proto",
    "pb"
  ],
  "backupInterval": "1時間ごと",
  "autoLaunchState": "無効",
  "notificationMode": "すべて通知 (成功・失敗)",
  "maxSnapshotsLimit": 30,
  "shouldIncludeSubdirectories": true,
  "startMinimizedOnStartup": true
}
```

---

## 2. エディション別仕様

| 項目 | かのあゆ個人用 (Personal) | 一般配布用 (Public) |
| :--- | :--- | :--- |
| **出力フォルダ** | `publish\Personal\` | `publish\Public\` |
| **タイトルバー** | `KanoAyu Antigravity Backup (Personal Edition)` | `KanoAyu Antigravity Backup` |
| **内蔵プリセット** | ・和泉妃愛（ひよりん）モード<br>・コーディング特化モード<br>・標準システムプロンプト | ・コーディング特化モード<br>・標準システムプロンプト<br>・Webフロントエンド開発モード |
| **起動引数** | 通常起動 または `--personal` | 通常起動 |

---

## 3. 起動 & 常駐シーケンス

```mermaid
sequenceDiagram
    participant User as ユーザー / Windows
    participant App as App.xaml.cs
    participant MainWin as MainWindow
    participant Tray as NotifyIcon

    User->>App: 起動 (引数チェック)
    alt 引数に --minimized あり (スタートアップ時)
        App->>MainWin: インスタンス化 (非表示)
        MainWin->>Tray: 常駐アイコン表示
    else 引数なし (通常手動起動)
        App->>MainWin: インスタンス化 & Show()
        MainWin->>User: メイン画面表示 (アクティブ化)
        MainWin->>Tray: 常駐アイコン表示
    end
```
