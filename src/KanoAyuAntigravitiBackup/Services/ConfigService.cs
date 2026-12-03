using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using KanoAyuAntigravitiBackup.Models;

namespace KanoAyuAntigravitiBackup.Services;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string AppDataDirectory { get; }

    public string ConfigFilePath { get; }

    public AppConfig Config { get; private set; }

    public ConfigService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        AppDataDirectory = Path.Combine(appData, "KanoAyuAntigraviti_Backup");
        ConfigFilePath = Path.Combine(AppDataDirectory, "config.json");
        Config = LoadOrCreateConfig();
    }

    public AppConfig LoadOrCreateConfig()
    {
        if (!Directory.Exists(AppDataDirectory))
        {
            Directory.CreateDirectory(AppDataDirectory);
        }

        if (!File.Exists(ConfigFilePath))
        {
            var defaultConfig = CreateDefaultConfig();
            SaveConfig(defaultConfig);
            return defaultConfig;
        }

        try
        {
            var json = File.ReadAllText(ConfigFilePath);
            var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
            return loaded ?? CreateDefaultConfig();
        }
        catch
        {
            return CreateDefaultConfig();
        }
    }

    public void SaveConfig(AppConfig config)
    {
        Config = config;
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigFilePath, json);
    }

    private AppConfig CreateDefaultConfig()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        return new AppConfig
        {
            SourceDirectories = new List<string> { Path.Combine(userProfile, ".gemini") },
            DestinationDirectory = Path.Combine(documents, "KanoAyuAntigraviti_Backups"),
            TargetExtensions = new List<string> { "md", "json", "pbtxt", "yaml", "yml", "txt", "proto", "pb" },
            BackupInterval = BackupInterval.Hours1.GetDescription(),
            AutoLaunchState = AutoLaunchState.Disabled.GetDescription(),
            NotificationMode = NotificationMode.All.GetDescription(),
            MaxSnapshotsLimit = 30,
            ShouldIncludeSubdirectories = true
        };
    }
}
