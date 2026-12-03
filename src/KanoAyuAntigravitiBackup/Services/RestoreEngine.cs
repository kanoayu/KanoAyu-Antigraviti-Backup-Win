using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KanoAyuAntigravitiBackup.Models;

namespace KanoAyuAntigravitiBackup.Services;

public class RestoreResult
{
    public bool IsSuccess { get; set; }

    public int RestoredFilesCount { get; set; }

    public string? SafetySnapshotId { get; set; }

    public string? ErrorMessage { get; set; }
}

public class RestoreEngine
{
    private readonly BackupEngine _backupEngine;
    private readonly ConfigService _configService;

    public RestoreEngine(BackupEngine backupEngine, ConfigService configService)
    {
        _backupEngine = backupEngine;
        _configService = configService;
    }

    public async Task<RestoreResult> RestoreSnapshotAsync(string snapshotId, RestoreScope scope)
    {
        return await Task.Run(() => RestoreSnapshot(snapshotId, scope));
    }

    public RestoreResult RestoreSnapshot(string snapshotId, RestoreScope scope)
    {
        var config = _configService.Config;
        var destinationRoot = config.DestinationDirectory;
        var targetRoot = config.SourceDirectories.FirstOrDefault() 
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");

        var snapshotDataPath = Path.Combine(
            destinationRoot,
            "snapshots",
            snapshotId.Replace('/', Path.DirectorySeparatorChar),
            "data"
        );

        if (!Directory.Exists(snapshotDataPath))
        {
            return new RestoreResult { IsSuccess = false, ErrorMessage = "スナップショットのデータフォルダが存在しません。" };
        }

        // 復元前自動安全退避
        var safetyBackup = _backupEngine.ExecuteBackup(BackupTriggerType.PreRestoreSafety, $"復元前自動退避 ({snapshotId})");

        var allFiles = Directory.GetFiles(snapshotDataPath, "*.*", SearchOption.AllDirectories);
        var targetFiles = FilterFilesByScope(allFiles, scope);

        if (targetFiles.Count == 0)
        {
            return new RestoreResult
            {
                IsSuccess = false,
                ErrorMessage = "指定されたスコープに該当するファイルがスナップショット内にありませんでした。",
                SafetySnapshotId = safetyBackup.SnapshotId
            };
        }

        int restoredCount = 0;
        foreach (var sourceFile in targetFiles)
        {
            var relativePath = Path.GetRelativePath(snapshotDataPath, sourceFile);
            var destFilePath = Path.Combine(targetRoot, relativePath);
            var destDir = Path.GetDirectoryName(destFilePath);

            if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            File.Copy(sourceFile, destFilePath, true);
            restoredCount++;
        }

        return new RestoreResult
        {
            IsSuccess = true,
            RestoredFilesCount = restoredCount,
            SafetySnapshotId = safetyBackup.SnapshotId
        };
    }

    private List<string> FilterFilesByScope(string[] files, RestoreScope scope)
    {
        if (scope == RestoreScope.AllFiles)
        {
            return files.ToList();
        }

        if (scope == RestoreScope.MarkdownOnly)
        {
            return files.Where(f => Path.GetExtension(f).Equals(".md", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (scope == RestoreScope.ConfigsOnly)
        {
            return files.Where(f => !Path.GetExtension(f).Equals(".md", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return files.ToList();
    }
}
