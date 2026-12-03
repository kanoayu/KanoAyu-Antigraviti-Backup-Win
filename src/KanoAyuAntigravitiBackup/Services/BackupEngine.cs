using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KanoAyuAntigravitiBackup.Models;

namespace KanoAyuAntigravitiBackup.Services;

public class BackupResult
{
    public bool IsSuccess { get; set; }

    public string? SnapshotId { get; set; }

    public int FilesCount { get; set; }

    public long TotalSizeBytes { get; set; }

    public string? ErrorMessage { get; set; }
}

public class BackupEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly ConfigService _configService;

    public BackupEngine(ConfigService configService)
    {
        _configService = configService;
    }

    public async Task<BackupResult> ExecuteBackupAsync(BackupTriggerType triggerType, string? note = null)
    {
        return await Task.Run(() => ExecuteBackup(triggerType, note));
    }

    public BackupResult ExecuteBackup(BackupTriggerType triggerType, string? note = null)
    {
        var config = _configService.Config;
        var destinationRoot = config.DestinationDirectory;

        if (string.IsNullOrWhiteSpace(destinationRoot))
        {
            return new BackupResult { IsSuccess = false, ErrorMessage = "バックアップ先が設定されていません。" };
        }

        var sourceDirs = config.SourceDirectories
            .Where(Directory.Exists)
            .ToList();

        if (sourceDirs.Count == 0)
        {
            return new BackupResult { IsSuccess = false, ErrorMessage = "バックアップ対象フォルダが存在しません。" };
        }

        var now = DateTime.UtcNow;
        var dateFolder = now.ToString("yyyy-MM-dd");
        var baseSnapshotFolder = $"snapshot_{now:HHmmss}";
        var snapshotFolder = baseSnapshotFolder;
        var counter = 1;

        while (Directory.Exists(Path.Combine(destinationRoot, "snapshots", dateFolder, snapshotFolder)))
        {
            snapshotFolder = $"{baseSnapshotFolder}_{counter++}";
        }

        var snapshotId = $"{dateFolder}/{snapshotFolder}";
        var snapshotPath = Path.Combine(destinationRoot, "snapshots", dateFolder, snapshotFolder);
        var dataPath = Path.Combine(snapshotPath, "data");

        try
        {
            Directory.CreateDirectory(dataPath);
        }
        catch (Exception ex)
        {
            return new BackupResult { IsSuccess = false, ErrorMessage = $"保存先作成失敗: {ex.Message}" };
        }

        var collectedFiles = CollectTargetFiles(sourceDirs, config.TargetExtensions, config.ShouldIncludeSubdirectories);
        if (collectedFiles.Count == 0)
        {
            return new BackupResult { IsSuccess = false, ErrorMessage = "対象ファイルが見つかりませんでした。" };
        }

        var relativePaths = new List<string>();
        long totalBytes = 0;

        foreach (var (baseDir, filePath) in collectedFiles)
        {
            var relativePath = Path.GetRelativePath(baseDir, filePath);
            var normalizedRelative = relativePath.Replace('\\', '/');
            var destFilePath = Path.Combine(dataPath, relativePath);
            var destFileDir = Path.GetDirectoryName(destFilePath);

            if (!string.IsNullOrEmpty(destFileDir) && !Directory.Exists(destFileDir))
            {
                Directory.CreateDirectory(destFileDir);
            }

            File.Copy(filePath, destFilePath, true);
            var fileInfo = new FileInfo(destFilePath);

            totalBytes += fileInfo.Length;
            relativePaths.Add(normalizedRelative);
        }

        var metadata = new SnapshotMeta
        {
            Id = snapshotId,
            CreatedAt = now,
            TriggerType = triggerType.GetDescription(),
            FilesCount = relativePaths.Count,
            TotalSizeBytes = totalBytes,
            RelativeFilePaths = relativePaths,
            Note = note
        };

        SaveSnapshotMeta(snapshotPath, metadata);
        UpdateHistory(destinationRoot, metadata);
        PruneOldSnapshots(destinationRoot, config.MaxSnapshotsLimit);

        return new BackupResult
        {
            IsSuccess = true,
            SnapshotId = snapshotId,
            FilesCount = metadata.FilesCount,
            TotalSizeBytes = metadata.TotalSizeBytes
        };
    }

    public List<SnapshotMeta> LoadHistory(string destinationRoot)
    {
        var historyPath = Path.Combine(destinationRoot, "history.json");
        if (!File.Exists(historyPath))
        {
            return new List<SnapshotMeta>();
        }

        try
        {
            var json = File.ReadAllText(historyPath);
            var items = JsonSerializer.Deserialize<List<SnapshotMeta>>(json, JsonOptions);
            return items ?? new List<SnapshotMeta>();
        }
        catch
        {
            return new List<SnapshotMeta>();
        }
    }

    public void DeleteSnapshot(string destinationRoot, string snapshotId)
    {
        var snapshotPath = Path.Combine(destinationRoot, "snapshots", snapshotId.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(snapshotPath))
        {
            try
            {
                Directory.Delete(snapshotPath, true);
            }
            catch
            {
                // 削除失敗は無視
            }
        }

        var dateDir = Path.GetDirectoryName(snapshotPath);
        if (!string.IsNullOrEmpty(dateDir) && Directory.Exists(dateDir) && Directory.GetFileSystemEntries(dateDir).Length == 0)
        {
            try
            {
                Directory.Delete(dateDir, false);
            }
            catch
            {
                // 空日付フォルダ削除失敗は無視
            }
        }

        var history = LoadHistory(destinationRoot);
        history.RemoveAll(x => x.Id == snapshotId);

        var historyPath = Path.Combine(destinationRoot, "history.json");
        var json = JsonSerializer.Serialize(history, JsonOptions);
        File.WriteAllText(historyPath, json);
    }

    private List<(string BaseDir, string FilePath)> CollectTargetFiles(List<string> sourceDirs, List<string> extensions, bool includeSubDirs)
    {
        var result = new List<(string, string)>();
        var normalizedExtensions = extensions
            .Select(ext => ext.StartsWith('.') ? ext : "." + ext)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var searchOption = includeSubDirs ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var dir in sourceDirs)
        {
            try
            {
                var files = Directory.GetFiles(dir, "*.*", searchOption);
                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file);
                    if (normalizedExtensions.Contains(ext))
                    {
                        result.Add((dir, file));
                    }
                }
            }
            catch
            {
                // アクセス権限等によるエラーはスキップ
            }
        }

        return result;
    }

    private void SaveSnapshotMeta(string snapshotPath, SnapshotMeta meta)
    {
        var metaFile = Path.Combine(snapshotPath, "snapshot.json");
        var json = JsonSerializer.Serialize(meta, JsonOptions);
        File.WriteAllText(metaFile, json);
    }

    private void UpdateHistory(string destinationRoot, SnapshotMeta newMeta)
    {
        var history = LoadHistory(destinationRoot);
        history.RemoveAll(x => x.Id == newMeta.Id);
        history.Insert(0, newMeta);

        var historyPath = Path.Combine(destinationRoot, "history.json");
        var json = JsonSerializer.Serialize(history, JsonOptions);
        File.WriteAllText(historyPath, json);
    }

    private void PruneOldSnapshots(string destinationRoot, int maxLimit)
    {
        if (maxLimit <= 0)
        {
            return;
        }

        var history = LoadHistory(destinationRoot);
        if (history.Count <= maxLimit)
        {
            return;
        }

        var toRemove = history.Skip(maxLimit).ToList();
        foreach (var item in toRemove)
        {
            DeleteSnapshot(destinationRoot, item.Id);
        }
    }
}
