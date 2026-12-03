using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;
using MessageBox = System.Windows.MessageBox;

namespace KanoAyuAntigravitiBackup.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    private readonly ConfigService _configService;
    private readonly StartupManager _startupManager;
    private readonly SchedulerService _schedulerService;

    private string _destinationDirectory = string.Empty;
    private string _targetExtensions = string.Empty;
    private string _selectedInterval = BackupInterval.Hours1.GetDescription();
    private string _selectedAutoLaunch = AutoLaunchState.Disabled.GetDescription();
    private string _selectedNotification = NotificationMode.All.GetDescription();
    private int _maxSnapshotsLimit = 30;
    private bool _shouldIncludeSubdirectories = true;
    private bool _startMinimizedOnStartup = true;
    private string _statusMessage = "設定を変更して保存できます。";

    public ObservableCollection<string> SourceDirectories { get; } = new();

    public ObservableCollection<string> AvailableIntervals { get; } = new()
    {
        BackupInterval.Disabled.GetDescription(),
        BackupInterval.Minutes30.GetDescription(),
        BackupInterval.Hours1.GetDescription(),
        BackupInterval.Hours3.GetDescription(),
        BackupInterval.Hours6.GetDescription(),
        BackupInterval.Hours12.GetDescription(),
        BackupInterval.Hours24.GetDescription()
    };

    public ObservableCollection<string> AvailableAutoLaunchOptions { get; } = new()
    {
        AutoLaunchState.Disabled.GetDescription(),
        AutoLaunchState.Enabled.GetDescription()
    };

    public ObservableCollection<string> AvailableNotificationModes { get; } = new()
    {
        NotificationMode.All.GetDescription(),
        NotificationMode.ErrorsOnly.GetDescription(),
        NotificationMode.None.GetDescription()
    };

    public string DestinationDirectory
    {
        get => _destinationDirectory;
        set => SetProperty(ref _destinationDirectory, value);
    }

    public string TargetExtensions
    {
        get => _targetExtensions;
        set => SetProperty(ref _targetExtensions, value);
    }

    public string SelectedInterval
    {
        get => _selectedInterval;
        set => SetProperty(ref _selectedInterval, value);
    }

    public string SelectedAutoLaunch
    {
        get => _selectedAutoLaunch;
        set => SetProperty(ref _selectedAutoLaunch, value);
    }

    public string SelectedNotification
    {
        get => _selectedNotification;
        set => SetProperty(ref _selectedNotification, value);
    }

    public int MaxSnapshotsLimit
    {
        get => _maxSnapshotsLimit;
        set => SetProperty(ref _maxSnapshotsLimit, value);
    }

    public bool ShouldIncludeSubdirectories
    {
        get => _shouldIncludeSubdirectories;
        set => SetProperty(ref _shouldIncludeSubdirectories, value);
    }

    public bool StartMinimizedOnStartup
    {
        get => _startMinimizedOnStartup;
        set => SetProperty(ref _startMinimizedOnStartup, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand BrowseDestinationCommand { get; }

    public ICommand AddSourceDirectoryCommand { get; }

    public ICommand RemoveSourceDirectoryCommand { get; }

    public ICommand SaveSettingsCommand { get; }

    public event Action? SettingsSaved;

    public SettingsViewModel(ConfigService configService, StartupManager startupManager, SchedulerService schedulerService)
    {
        _configService = configService;
        _startupManager = startupManager;
        _schedulerService = schedulerService;

        BrowseDestinationCommand = new RelayCommand(BrowseDestination);
        AddSourceDirectoryCommand = new RelayCommand(AddSourceDirectory);
        RemoveSourceDirectoryCommand = new RelayCommand<string>(RemoveSourceDirectory);
        SaveSettingsCommand = new RelayCommand(SaveSettings);

        LoadSettings();
    }

    public void LoadSettings()
    {
        var config = _configService.Config;

        SourceDirectories.Clear();
        foreach (var dir in config.SourceDirectories)
        {
            SourceDirectories.Add(dir);
        }

        DestinationDirectory = config.DestinationDirectory;
        TargetExtensions = string.Join(", ", config.TargetExtensions);
        SelectedInterval = config.BackupInterval;
        SelectedNotification = config.NotificationMode;
        MaxSnapshotsLimit = config.MaxSnapshotsLimit;
        ShouldIncludeSubdirectories = config.ShouldIncludeSubdirectories;
        StartMinimizedOnStartup = config.StartMinimizedOnStartup;

        var actualLaunchState = _startupManager.GetLaunchState();
        SelectedAutoLaunch = actualLaunchState.GetDescription();
    }

    private void BrowseDestination()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "バックアップ保存先フォルダを選択してください",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(DestinationDirectory) ? DestinationDirectory : string.Empty
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            DestinationDirectory = dialog.SelectedPath;
        }
    }

    private void AddSourceDirectory()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "バックアップ対象フォルダを選択してください",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            if (!SourceDirectories.Contains(dialog.SelectedPath))
            {
                SourceDirectories.Add(dialog.SelectedPath);
            }
        }
    }

    private void RemoveSourceDirectory(string? dir)
    {
        if (!string.IsNullOrEmpty(dir))
        {
            SourceDirectories.Remove(dir);
        }
    }

    private void SaveSettings()
    {
        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            MessageBox.Show("バックアップ保存先フォルダを指定してください。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SourceDirectories.Count == 0)
        {
            MessageBox.Show("バックアップ対象フォルダを1つ以上指定してください。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var extensions = TargetExtensions
            .Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().TrimStart('.'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var config = new AppConfig
        {
            SourceDirectories = SourceDirectories.ToList(),
            DestinationDirectory = DestinationDirectory,
            TargetExtensions = extensions,
            BackupInterval = SelectedInterval,
            AutoLaunchState = SelectedAutoLaunch,
            NotificationMode = SelectedNotification,
            MaxSnapshotsLimit = MaxSnapshotsLimit,
            ShouldIncludeSubdirectories = ShouldIncludeSubdirectories,
            StartMinimizedOnStartup = StartMinimizedOnStartup
        };

        _configService.SaveConfig(config);

        var autoLaunchEnum = EnumExtensions.FromDescription(SelectedAutoLaunch, AutoLaunchState.Disabled);
        _startupManager.SetLaunchState(autoLaunchEnum, StartMinimizedOnStartup);

        _schedulerService.UpdateSchedule();

        StatusMessage = "設定を保存しました。";
        MessageBox.Show("設定を保存しました！", "保存完了", MessageBoxButton.OK, MessageBoxImage.Information);

        SettingsSaved?.Invoke();
    }
}
