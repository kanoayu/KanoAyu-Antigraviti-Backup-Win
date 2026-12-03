using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;

namespace KanoAyuAntigravitiBackup.ViewModels;

public class HistoryViewModel : ViewModelBase
{
    private readonly BackupEngine _backupEngine;
    private readonly RestoreEngine _restoreEngine;
    private readonly ConfigService _configService;

    private SnapshotMeta? _selectedSnapshot;
    private RestoreScope _selectedScope = RestoreScope.AllFiles;
    private bool _isBusy;
    private string _statusMessage = "履歴を選択してください。";

    public ObservableCollection<SnapshotMeta> Snapshots { get; } = new();

    public SnapshotMeta? SelectedSnapshot
    {
        get => _selectedSnapshot;
        set => SetProperty(ref _selectedSnapshot, value);
    }

    public RestoreScope SelectedScope
    {
        get => _selectedScope;
        set => SetProperty(ref _selectedScope, value);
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

    public ICommand RefreshCommand { get; }

    public ICommand RestoreCommand { get; }

    public ICommand DeleteCommand { get; }

    public event Action? HistoryChanged;

    public HistoryViewModel(BackupEngine backupEngine, RestoreEngine restoreEngine, ConfigService configService)
    {
        _backupEngine = backupEngine;
        _restoreEngine = restoreEngine;
        _configService = configService;

        RefreshCommand = new RelayCommand(RefreshHistory);
        RestoreCommand = new AsyncRelayCommand(ExecuteRestoreAsync, () => SelectedSnapshot != null && !IsBusy);
        DeleteCommand = new RelayCommand(ExecuteDelete, () => SelectedSnapshot != null && !IsBusy);

        RefreshHistory();
    }

    public void RefreshHistory()
    {
        var history = _backupEngine.LoadHistory(_configService.Config.DestinationDirectory);
        var currentSelectedId = SelectedSnapshot?.Id;

        Snapshots.Clear();
        foreach (var item in history)
        {
            Snapshots.Add(item);
        }

        if (currentSelectedId != null)
        {
            SelectedSnapshot = Snapshots.FirstOrDefault(x => x.Id == currentSelectedId);
        }

        SelectedSnapshot ??= Snapshots.FirstOrDefault();
    }

    private async Task ExecuteRestoreAsync()
    {
        if (SelectedSnapshot == null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"スナップショット [{SelectedSnapshot.FormattedDate}] を復元しますか？\n\n※復元前に現在の設定が自動で安全退避されます。",
            "復元の確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question
        );

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "復元中 (安全退避スナップショット作成中)...";

        try
        {
            var result = await _restoreEngine.RestoreSnapshotAsync(SelectedSnapshot.Id, SelectedScope);
            if (result.IsSuccess)
            {
                StatusMessage = $"復元完了 ({result.RestoredFilesCount} 件)。退避スナップショット作成済: {result.SafetySnapshotId}";
                MessageBox.Show(
                    $"設定の復元が完了しました！\n復元ファイル数: {result.RestoredFilesCount} 件\n\n念のため復元前の状態をスナップショット [{result.SafetySnapshotId}] に退避しました。",
                    "復元完了",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
                RefreshHistory();
                HistoryChanged?.Invoke();
            }
            else
            {
                StatusMessage = $"復元失敗: {result.ErrorMessage}";
                MessageBox.Show($"復元に失敗しました:\n{result.ErrorMessage}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"エラー: {ex.Message}";
            MessageBox.Show($"エラーが発生しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ExecuteDelete()
    {
        if (SelectedSnapshot == null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"スナップショット [{SelectedSnapshot.FormattedDate}] を削除してもよろしいですか？",
            "削除の確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning
        );

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _backupEngine.DeleteSnapshot(_configService.Config.DestinationDirectory, SelectedSnapshot.Id);
        RefreshHistory();
        HistoryChanged?.Invoke();
        StatusMessage = "スナップショットを削除しました。";
    }
}
