using System;
using System.Text.Json.Serialization;

namespace KanoAyuAntigravitiBackup.Models;

public class PromptTemplate
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("descriptionText")]
    public string DescriptionText { get; set; } = string.Empty;

    [JsonPropertyName("promptContent")]
    public string PromptContent { get; set; } = string.Empty;

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "カスタム";

    [JsonPropertyName("targetFileName")]
    public string TargetFileName { get; set; } = "GEMINI.md";

    [JsonPropertyName("isPresetTemplate")]
    public bool IsPresetTemplate { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
