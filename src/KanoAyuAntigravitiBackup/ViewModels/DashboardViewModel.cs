using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;

namespace KanoAyuAntigravitiBackup.ViewModels;

public class DashboardViewModel : ViewModelBase
{
    private readonly BackupEngine _backupEngine;
    private readonly ConfigService _configService;
    private readonly SchedulerService _schedulerService;

    private SnapshotMeta? _latestSnapshot;
    private string _nextBackupText = "未設定";
    private int _totalSnapshotsCount;
    private string _totalSizeFormatted = "0 B";
    private bool _isBusy;
    private string _statusMessage = "準備完了";

    public SnapshotMeta? LatestSnapshot
    {
        get => _latestSnapshot;
        set => SetProperty(ref _latestSnapshot, value);
    }

    public string NextBackupText
    {
        get => _nextBackupText;
        set => SetProperty(ref _nextBackupText, value);
    }

    public int TotalSnapshotsCount
    {
        get => _totalSnapshotsCount;
        set => SetProperty(ref _totalSnapshotsCount, value);
    }

    public string TotalSizeFormatted
    {
        get => _totalSizeFormatted;
        set => SetProperty(ref _totalSizeFormatted, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ObservableCollection<SnapshotMeta> RecentSnapshots { get; } = new();

    public ICommand BackupNowCommand { get; }

    public ICommand OpenBackupFolderCommand { get; }

    public ICommand OpenGeminiFolderCommand { get; }

    public event Action? BackupRequested;

    public DashboardViewModel(BackupEngine backupEngine, ConfigService configService, SchedulerService schedulerService)
    {
        _backupEngine = backupEngine;
        _configService = configService;
        _schedulerService = schedulerService;

        BackupNowCommand = new AsyncRelayCommand(ExecuteBackupNowAsync);
        OpenBackupFolderCommand = new RelayCommand(OpenBackupFolder);
        OpenGeminiFolderCommand = new RelayCommand(OpenGeminiFolder);

        _schedulerService.ScheduleChanged += OnScheduleChanged;
        _schedulerService.BackupCompleted += OnSchedulerBackupCompleted;

        RefreshData();
    }

    public void RefreshData()
    {
        var history = _backupEngine.LoadHistory(_configService.Config.DestinationDirectory);
        RecentSnapshots.Clear();

        foreach (var item in history.Take(5))
        {
            RecentSnapshots.Add(item);
        }

        LatestSnapshot = history.FirstOrDefault();
        TotalSnapshotsCount = history.Count;

        var totalBytes = history.Sum(x => x.TotalSizeBytes);
        TotalSizeFormatted = FormatBytes(totalBytes);

        UpdateNextBackupText(_schedulerService.NextBackupTime);
    }

    private async Task ExecuteBackupNowAsync()
    {
        IsBusy = true;
        StatusMessage = "バックアップを実行中...";

        try
        {
            var result = await _backupEngine.ExecuteBackupAsync(BackupTriggerType.Manual);
            if (result.IsSuccess)
            {
                StatusMessage = $"バックアップ完了 ({result.FilesCount} 件, {FormatBytes(result.TotalSizeBytes)})";
                RefreshData();
                BackupRequested?.Invoke();
            }
            else
            {
                StatusMessage = $"バックアップ失敗: {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"エラー: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OpenBackupFolder()
    {
        var path = _configService.Config.DestinationDirectory;
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    private void OpenGeminiFolder()
    {
        var path = _configService.Config.SourceDirectories.FirstOrDefault() 
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    private void OnScheduleChanged(DateTime? nextTime)
    {
        UpdateNextBackupText(nextTime);
    }

    private void OnSchedulerBackupCompleted(BackupResult result)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            RefreshData();
            if (result.IsSuccess)
            {
                StatusMessage = $"定期自動バックアップ完了 ({result.FilesCount} 件)";
            }
            else
            {
                StatusMessage = $"定期自動バックアップ失敗: {result.ErrorMessage}";
            }
        });
    }

    private void UpdateNextBackupText(DateTime? nextTime)
    {
        if (nextTime == null)
        {
            NextBackupText = "無効";
            return;
        }

        NextBackupText = nextTime.Value.ToString("yyyy/MM/dd HH:mm");
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:F1} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):F2} MB";
    }
}
