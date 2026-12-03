using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace KanoAyuAntigravitiBackup.Models;

public class AppConfig
{
    [JsonPropertyName("sourceDirectories")]
    public List<string> SourceDirectories { get; set; } = new();

    [JsonPropertyName("destinationDirectory")]
    public string DestinationDirectory { get; set; } = string.Empty;

    [JsonPropertyName("targetExtensions")]
    public List<string> TargetExtensions { get; set; } = new();

    [JsonPropertyName("backupInterval")]
    public string BackupInterval { get; set; } = "1時間ごと";

    [JsonPropertyName("autoLaunchState")]
    public string AutoLaunchState { get; set; } = "無効";

    [JsonPropertyName("notificationMode")]
    public string NotificationMode { get; set; } = "すべて通知 (成功・失敗)";

    [JsonPropertyName("maxSnapshotsLimit")]
    public int MaxSnapshotsLimit { get; set; } = 30;

    [JsonPropertyName("shouldIncludeSubdirectories")]
    public bool ShouldIncludeSubdirectories { get; set; } = true;

    [JsonPropertyName("startMinimizedOnStartup")]
    public bool StartMinimizedOnStartup { get; set; } = true;
}
