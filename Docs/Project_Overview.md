# KanoAyu Antigravity Backup (Windows版) プロジェクト概要

## 1. プロジェクト名
**KanoAyu Antigravity Backup for Windows**

---

## 2. プロジェクトの背景・目的
AI コーディングアシスタント「Google Antigravity / Gemini CLI」の設定ファイル群（`GEMINI.md`, `settings.json`, `antigravity_state.pbtxt`, カスタムルール等）を安全にバックアップ・復元し、Mac版とWindows版の間で設定環境をシームレスに同期・共有することを目的として開発されました。

一般配布用（Public）と個人用（Personal）を分離し、個人用では和泉妃愛モードを内蔵、一般配布用では著作権に配慮した汎用プリセットを提供します。

---

## 3. ディレクトリ構成
```text
d:\Org_Apps\KanoAyu Antigraviti Backup for Windows\
├── KanoAyuAntigravitiBackup.sln
├── src\
│   └── KanoAyuAntigravitiBackup\
│       ├── KanoAyuAntigravitiBackup.csproj   # WPF + .NET 8 (Personal/Publicビルド定義)
│       ├── App.xaml / App.xaml.cs            # 二重起動防止・起動引数制御(--minimized, --personal)
│       ├── MainWindow.xaml / .cs             # ナビゲーション・ContentControl画面切替・タスクトレイ制御
│       ├── app.manifest                      # アプリケーションマニフェスト
│       ├── Models\
│       │   ├── Enums.cs                      # 各種Enum定義・拡張
│       │   ├── AppConfig.cs                  # アプリ設定 (StartMinimizedOnStartup対応)
│       │   ├── SnapshotMeta.cs               # スナップショットメタ (snapshot.json)
│       │   └── PromptTemplate.cs             # プロンプトテンプレート (templates.json)
│       ├── Services\
│       │   ├── ConfigService.cs              # 設定読み書き (%APPDATA%)
│       │   ├── BackupEngine.cs               # バックアップ・世代管理・同秒重複回避
│       │   ├── RestoreEngine.cs              # 安全退避・スコープ別復元
│       │   ├── TemplateService.cs            # 個人用/一般用プリセット分離・GEMINI.md適用/取込
│       │   ├── StartupManager.cs             # スタートアップ最小化制御
│       │   └── SchedulerService.cs           # 定期バックグラウンドタイマー
│       ├── ViewModels\
│       │   ├── ViewModelBase.cs / RelayCommand.cs
│       │   ├── MainViewModel.cs              # CurrentViewModel動的切り替え
│       │   ├── DashboardViewModel.cs
│       │   ├── HistoryViewModel.cs
│       │   ├── TemplateViewModel.cs
│       │   └── SettingsViewModel.cs
│       ├── Views\
│       │   ├── DashboardView.xaml / .cs      # ダッシュボード画面
│       │   ├── HistoryView.xaml / .cs        # 履歴 & 復元画面
│       │   ├── TemplateView.xaml / .cs       # テンプレート管理画面
│       │   └── SettingsView.xaml / .cs       # 環境設定画面 (スタートアップ最小化設定)
│       ├── Converters\                       # XAMLバインディングコンバーター群
│       └── Resources\
│           ├── app.ico                       # アプリアイコン
│           └── Styles.xaml                   # モダンテーマスタイル定義
├── tests\
│   └── KanoAyuAntigravitiBackup.Tests\       # xUnit 自動テストプロジェクト (6/6 PASS)
├── publish\
│   ├── Personal\                             # かのあゆ個人用ビルド (ひよりんモード入り)
│   └── Public\                               # 一般配布用ビルド (ひよりんモードなし)
└── Docs\                                     # ドキュメント一式
    ├── Requirements.md                       # 要件定義書
    ├── Project_Overview.md                   # 本ドキュメント
    ├── Specification.md                      # 仕様書
    ├── Status.md                             # 作業ステータス
    └── Readme.txt                            # 配布用Readme
```

---

## 4. 主な技術スタック
- **言語**: C# 12 (.NET 8.0-windows)
- **UI フレームワーク**: WPF (Windows Presentation Foundation)
- **UI設計**: MVVM + `ContentControl` DataTemplate 動的ビューバインディング
- **テストフレームワーク**: xUnit, Microsoft.NET.Test.Sdk
- **データ形式**: JSON (`System.Text.Json`), UTF-8
