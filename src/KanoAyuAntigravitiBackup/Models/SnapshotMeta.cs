using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace KanoAyuAntigravitiBackup.Models;

public class SnapshotMeta
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("triggerType")]
    public string TriggerType { get; set; } = "手動";

    [JsonPropertyName("filesCount")]
    public int FilesCount { get; set; }

    [JsonPropertyName("totalSizeBytes")]
    public long TotalSizeBytes { get; set; }

    [JsonPropertyName("relativeFilePaths")]
    public List<string> RelativeFilePaths { get; set; } = new();

    [JsonPropertyName("note")]
    public string? Note { get; set; }

    [JsonIgnore]
    public string FormattedDate => CreatedAt.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss");

    [JsonIgnore]
    public string FormattedSize
    {
        get
        {
            if (TotalSizeBytes < 1024)
            {
                return $"{TotalSizeBytes} B";
            }

            if (TotalSizeBytes < 1024 * 1024)
            {
                return $"{TotalSizeBytes / 1024.0:F1} KB";
            }

            return $"{TotalSizeBytes / (1024.0 * 1024.0):F2} MB";
        }
    }
}
