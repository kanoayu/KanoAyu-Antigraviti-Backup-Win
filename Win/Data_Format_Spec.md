# KanoAyu Antigravity Backup - データフォーマット共通仕様書

本ドキュメントは、Mac版およびWindows版「KanoAyu Antigraviti_Backup」が共通で使用するデータ構造・ファイル形式・JSONスキーマを定義します。
両プラットフォーム間で相互にバックアップデータの共有および復元が可能です。

---

## 1. バックアップ先ディレクトリ構造（日付別階層分類）

指定されたバックアップ保存先フォルダの配下に、実行日付（`YYYY-MM-DD`）ごとにフォルダが作成され、その中にスナップショット（`snapshot_HHmmss`）が整然と格納されます。

```text
<バックアップ保存先ルート>/
├── history.json                      # スナップショット履歴一覧メタデータ
└── snapshots/                        # スナップショット格納ルート
    ├── 2026-08-27/                   # 日付別フォルダ (YYYY-MM-DD)
    │   ├── snapshot_113000/          # スナップショット (HHmmss)
    │   │   ├── snapshot.json         # 当該スナップショットの詳細メタデータ
    │   │   └── data/                 # 実際のバックアップファイル（相対パス構造保持）
    │   │       ├── GEMINI.md
    │   │       ├── settings.json
    │   │       └── antigravity/
    │   │           ├── antigravity_state.pbtxt
    │   │           └── rules/
    │   │               └── custom_rule.md
    │   └── snapshot_120000/
    │       ├── snapshot.json
    │       └── data/
    │           └── ...
    └── 2026-08-28/
        └── snapshot_090000/
            └── ...
```

---

## 2. JSON スキーマ定義

### 2.1 スナップショットメタデータ (`snapshot.json`)
各スナップショットフォルダの直下に配置されます。

```json
{
  "id": "2026-08-27/snapshot_113000",
  "createdAt": "2026-08-27T11:30:00Z",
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

- **`id`**: `"YYYY-MM-DD/snapshot_HHmmss"` 形式
- **`triggerType`**: `"手動"` (manual), `"定期自動"` (scheduled), `"復元前自動退避"` (preRestoreSafety)
- **`createdAt`**: ISO 8601 形式のUTC日時文字列
- **`relativeFilePaths`**: `data/` フォルダ内における相対パス一覧（スラッシュ `/` 区切り）

---

### 2.2 履歴メタデータ (`history.json`)
バックアップ保存先ルート直下に配置され、スナップショット一覧を保持します。

```json
[
  {
    "id": "2026-08-27/snapshot_120000",
    "createdAt": "2026-08-27T12:00:00Z",
    "triggerType": "定期自動",
    "filesCount": 8,
    "totalSizeBytes": 1048576,
    "relativeFilePaths": ["GEMINI.md", "settings.json"],
    "note": null
  },
  {
    "id": "2026-08-27/snapshot_113000",
    "createdAt": "2026-08-27T11:30:00Z",
    "triggerType": "手動",
    "filesCount": 8,
    "totalSizeBytes": 1048576,
    "relativeFilePaths": ["GEMINI.md", "settings.json"],
    "note": null
  }
]
```

---

### 2.3 プロンプトテンプレート (`templates.json`)
ローカルアプリケーションサポートフォルダ（Mac: `~/Library/Application Support/KanoAyuAntigraviti_Backup/`, Win: `%APPDATA%\KanoAyuAntigraviti_Backup\`）に保存されます。

```json
[
  {
    "id": "A1B2C3D4-E5F6-7A8B-9C0D-1E2F3A4B5C6D",
    "title": "和泉妃愛（ひよりん）モード",
    "descriptionText": "お兄だいとぅきなひよりんになりきってフランクに開発をサポートするよ！",
    "promptContent": "## フランクでいてほしいな。あと君はGemini CLIではなくお兄だいとぅきなひよりんだ！\n...",
    "kind": "キャラクター / 人格",
    "targetFileName": "GEMINI.md",
    "isPresetTemplate": true,
    "createdAt": "2026-08-27T11:00:00Z",
    "updatedAt": "2026-08-27T11:00:00Z"
  }
]
```

---

### 2.4 アプリケーション設定 (`config.json`)

```json
{
  "sourceDirectories": [
    "/Users/kanoayu/.gemini"
  ],
  "destinationDirectory": "/Users/kanoayu/Documents/KanoAyuAntigraviti_Backups",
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
  "shouldIncludeSubdirectories": true
}
```
