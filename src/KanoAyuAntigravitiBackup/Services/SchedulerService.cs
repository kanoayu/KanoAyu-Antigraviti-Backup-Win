using System;
using System.Timers;
using KanoAyuAntigravitiBackup.Models;
using Timer = System.Timers.Timer;

namespace KanoAyuAntigravitiBackup.Services;

public class SchedulerService : IDisposable
{
    private readonly BackupEngine _backupEngine;
    private readonly ConfigService _configService;
    private Timer? _timer;

    public DateTime? NextBackupTime { get; private set; }

    public event Action<BackupResult>? BackupCompleted;

    public event Action<DateTime?>? ScheduleChanged;

    public SchedulerService(BackupEngine backupEngine, ConfigService configService)
    {
        _backupEngine = backupEngine;
        _configService = configService;
        UpdateSchedule();
    }

    public void UpdateSchedule()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;

        var intervalEnum = EnumExtensions.FromDescription(_configService.Config.BackupInterval, BackupInterval.Hours1);
        var intervalSpan = GetTimeSpanFromInterval(intervalEnum);

        if (intervalSpan == null)
        {
            NextBackupTime = null;
            ScheduleChanged?.Invoke(null);
            return;
        }

        NextBackupTime = DateTime.Now.Add(intervalSpan.Value);
        ScheduleChanged?.Invoke(NextBackupTime);

        _timer = new Timer(intervalSpan.Value.TotalMilliseconds)
        {
            AutoReset = true
        };

        _timer.Elapsed += OnTimerElapsed;
        _timer.Start();
    }

    private async void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        var result = await _backupEngine.ExecuteBackupAsync(BackupTriggerType.Scheduled);

        var intervalEnum = EnumExtensions.FromDescription(_configService.Config.BackupInterval, BackupInterval.Hours1);
        var intervalSpan = GetTimeSpanFromInterval(intervalEnum);

        if (intervalSpan != null)
        {
            NextBackupTime = DateTime.Now.Add(intervalSpan.Value);
            ScheduleChanged?.Invoke(NextBackupTime);
        }

        BackupCompleted?.Invoke(result);
    }

    private TimeSpan? GetTimeSpanFromInterval(BackupInterval interval)
    {
        return interval switch
        {
            BackupInterval.Minutes30 => TimeSpan.FromMinutes(30),
            BackupInterval.Hours1 => TimeSpan.FromHours(1),
            BackupInterval.Hours3 => TimeSpan.FromHours(3),
            BackupInterval.Hours6 => TimeSpan.FromHours(6),
            BackupInterval.Hours12 => TimeSpan.FromHours(12),
            BackupInterval.Hours24 => TimeSpan.FromHours(24),
            _ => null
        };
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
    }
}
