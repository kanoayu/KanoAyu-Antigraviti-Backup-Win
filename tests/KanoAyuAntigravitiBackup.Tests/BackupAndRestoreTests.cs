using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;
using Xunit;

namespace KanoAyuAntigravitiBackup.Tests;

public class BackupAndRestoreTests : IDisposable
{
    private readonly string _testRoot;
    private readonly string _sourceDir;
    private readonly string _destDir;
    private readonly string _appDataDir;
    private readonly ConfigService _configService;
    private readonly BackupEngine _backupEngine;
    private readonly RestoreEngine _restoreEngine;
    private readonly TemplateService _templateService;

    public BackupAndRestoreTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), "KanoAyuBackupTests_" + Guid.NewGuid().ToString("N"));
        _sourceDir = Path.Combine(_testRoot, "Source_Gemini");
        _destDir = Path.Combine(_testRoot, "Backups");
        _appDataDir = Path.Combine(_testRoot, "AppData");

        Directory.CreateDirectory(_sourceDir);
        Directory.CreateDirectory(_destDir);
        Directory.CreateDirectory(_appDataDir);

        _configService = new ConfigService();
        _configService.Config.SourceDirectories = new List<string> { _sourceDir };
        _configService.Config.DestinationDirectory = _destDir;
        _configService.Config.TargetExtensions = new List<string> { "md", "json", "pbtxt", "txt" };
        _configService.Config.MaxSnapshotsLimit = 3;
        _configService.Config.ShouldIncludeSubdirectories = true;

        _backupEngine = new BackupEngine(_configService);
        _restoreEngine = new RestoreEngine(_backupEngine, _configService);
        _templateService = new TemplateService(_appDataDir);
    }

    [Fact]
    public void BackupEngine_ExecuteBackup_CreatesValidSnapshotAndHistory()
    {
        // 準備: テスト用ファイルの配置
        File.WriteAllText(Path.Combine(_sourceDir, "GEMINI.md"), "# Test Gemini Prompt");
        File.WriteAllText(Path.Combine(_sourceDir, "settings.json"), "{\"theme\":\"dark\"}");

        var subDir = Path.Combine(_sourceDir, "rules");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(subDir, "rule1.md"), "Rule 1 content");

        // バックアップ実行
        var result = _backupEngine.ExecuteBackup(BackupTriggerType.Manual, "テスト実行");

        // 検証
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.FilesCount);
        Assert.NotNull(result.SnapshotId);

        // history.json の存在と構造確認
        var history = _backupEngine.LoadHistory(_destDir);
        Assert.Single(history);
        Assert.Equal(result.SnapshotId, history[0].Id);
        Assert.Equal("手動", history[0].TriggerType);
        Assert.Equal(3, history[0].FilesCount);

        // snapshot.json の存在と構造確認
        var snapshotDir = Path.Combine(_destDir, "snapshots", result.SnapshotId.Replace('/', Path.DirectorySeparatorChar));
        var snapshotJsonPath = Path.Combine(snapshotDir, "snapshot.json");
        Assert.True(File.Exists(snapshotJsonPath));

        var meta = JsonSerializer.Deserialize<SnapshotMeta>(File.ReadAllText(snapshotJsonPath));
        Assert.NotNull(meta);
        Assert.Equal(result.SnapshotId, meta.Id);
        Assert.Contains("GEMINI.md", meta.RelativeFilePaths);
        Assert.Contains("rules/rule1.md", meta.RelativeFilePaths);

        // data フォルダ内の実体ファイル確認
        Assert.True(File.Exists(Path.Combine(snapshotDir, "data", "GEMINI.md")));
        Assert.True(File.Exists(Path.Combine(snapshotDir, "data", "rules", "rule1.md")));
    }

    [Fact]
    public void RestoreEngine_ExecuteRestore_RestoresFilesAndCreatesSafetyBackup()
    {
        // 準備: 初期状態バックアップ
        var geminiFile = Path.Combine(_sourceDir, "GEMINI.md");
        File.WriteAllText(geminiFile, "# Original Content");

        var backupResult = _backupEngine.ExecuteBackup(BackupTriggerType.Manual);
        Assert.True(backupResult.IsSuccess);

        // ソースファイルを変更
        File.WriteAllText(geminiFile, "# Modified Corrupted Content");

        // 復元実行
        var restoreResult = _restoreEngine.RestoreSnapshot(backupResult.SnapshotId!, RestoreScope.AllFiles);

        // 検証
        Assert.True(restoreResult.IsSuccess);
        Assert.Equal(1, restoreResult.RestoredFilesCount);
        Assert.NotNull(restoreResult.SafetySnapshotId);

        // 元の内容に戻っているか確認
        var restoredContent = File.ReadAllText(geminiFile);
        Assert.Equal("# Original Content", restoredContent);

        // 復元前安全退避スナップショットが履歴に追加されているか確認
        var history = _backupEngine.LoadHistory(_destDir);
        Assert.Equal(2, history.Count);
        Assert.Equal("復元前自動退避", history[0].TriggerType);
    }

    [Fact]
    public void RestoreEngine_ScopedRestore_RestoresOnlyTargetScope()
    {
        var mdFile = Path.Combine(_sourceDir, "GEMINI.md");
        var jsonFile = Path.Combine(_sourceDir, "config.json");

        File.WriteAllText(mdFile, "# MD Original");
        File.WriteAllText(jsonFile, "{\"original\":true}");

        var backupResult = _backupEngine.ExecuteBackup(BackupTriggerType.Manual);

        // 両方書き換え
        File.WriteAllText(mdFile, "# MD Modified");
        File.WriteAllText(jsonFile, "{\"modified\":true}");

        // Markdownのみ復元
        var restoreResult = _restoreEngine.RestoreSnapshot(backupResult.SnapshotId!, RestoreScope.MarkdownOnly);

        Assert.True(restoreResult.IsSuccess);
        Assert.Equal(1, restoreResult.RestoredFilesCount);
        Assert.Equal("# MD Original", File.ReadAllText(mdFile));
        Assert.Equal("{\"modified\":true}", File.ReadAllText(jsonFile)); // JSONはそのまま
    }

    [Fact]
    public void TemplateService_PersonalAndPublicSeparation_WorksCorrectly()
    {
        // 個人用プリセットの検証
        var personalTemplates = TemplateService.CreateDefaultTemplates(isPersonal: true);
        Assert.Contains(personalTemplates, t => t.Title.Contains("ひよりん"));

        // 一般配布用プリセットの検証 (ひよりんモードは含まれない)
        var publicTemplates = TemplateService.CreateDefaultTemplates(isPersonal: false);
        Assert.DoesNotContain(publicTemplates, t => t.Title.Contains("ひよりん"));
        Assert.Contains(publicTemplates, t => t.Title.Contains("コーディング特化"));
        Assert.Contains(publicTemplates, t => t.Title.Contains("Webフロントエンド"));
    }

    [Fact]
    public void TemplateService_ApplyAndImport_WorksCorrectly()
    {
        var personalTemplates = TemplateService.CreateDefaultTemplates(isPersonal: true);
        var hiyoriTemplate = personalTemplates.First(t => t.Title.Contains("ひよりん"));

        // テンプレート適用
        _templateService.ApplyTemplate(hiyoriTemplate, _sourceDir);

        var geminiFile = Path.Combine(_sourceDir, "GEMINI.md");
        Assert.True(File.Exists(geminiFile));
        var content = File.ReadAllText(geminiFile);
        Assert.Contains("和泉妃愛", content);

        // 取込
        var imported = _templateService.ImportFromCurrent(_sourceDir, "GEMINI.md");
        Assert.NotNull(imported);
        Assert.Contains("和泉妃愛", imported.PromptContent);
    }

    [Fact]
    public void PruneOldSnapshots_PrunesBeyondLimit()
    {
        File.WriteAllText(Path.Combine(_sourceDir, "test.txt"), "data");

        // 世代制限は 3 に設定
        _configService.Config.MaxSnapshotsLimit = 2;

        // 3回バックアップ実行
        _backupEngine.ExecuteBackup(BackupTriggerType.Manual);
        System.Threading.Thread.Sleep(100);
        _backupEngine.ExecuteBackup(BackupTriggerType.Manual);
        System.Threading.Thread.Sleep(100);
        _backupEngine.ExecuteBackup(BackupTriggerType.Manual);

        var history = _backupEngine.LoadHistory(_destDir);
        Assert.True(history.Count <= 2);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_testRoot))
            {
                Directory.Delete(_testRoot, true);
            }
        }
        catch
        {
            // クリーンアップエラーは無視
        }
    }
}
