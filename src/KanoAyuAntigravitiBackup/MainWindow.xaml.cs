using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;
using KanoAyuAntigravitiBackup.ViewModels;
using Application = System.Windows.Application;
using ContextMenuStrip = System.Windows.Forms.ContextMenuStrip;
using MessageBox = System.Windows.MessageBox;
using ToolStripMenuItem = System.Windows.Forms.ToolStripMenuItem;
using ToolStripSeparator = System.Windows.Forms.ToolStripSeparator;

namespace KanoAyuAntigravitiBackup;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private NotifyIcon? _notifyIcon;
    private bool _isExplicitExit;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        var editionTitle = TemplateService.IsPersonalEdition 
            ? "KanoAyu Antigravity Backup (Personal Edition)" 
            : "KanoAyu Antigravity Backup";
        Title = editionTitle;

        InitializeTrayIcon();

        Loaded += OnWindowLoaded;
        Closing += OnWindowClosing;
        StateChanged += OnWindowStateChanged;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.SchedulerService.BackupCompleted += OnSchedulerBackupCompleted;
    }

    private void InitializeTrayIcon()
    {
        _notifyIcon = new NotifyIcon
        {
            Text = "KanoAyu Antigravity Backup",
            Visible = true,
            Icon = CreateAppIcon()
        };

        _notifyIcon.DoubleClick += (s, e) => ShowAndActivateWindow();
        UpdateTrayContextMenu();
    }

    private void UpdateTrayContextMenu()
    {
        if (_notifyIcon == null)
        {
            return;
        }

        var menu = new ContextMenuStrip();

        // ヘッダータイトル
        var headerItem = new ToolStripMenuItem("KanoAyu Antigravity Backup")
        {
            Enabled = false,
            Font = new Font(System.Drawing.SystemFonts.DefaultFont, System.Drawing.FontStyle.Bold)
        };
        menu.Items.Add(headerItem);

        // 最終バックアップ情報
        var latestDate = _viewModel.DashboardVM.LatestSnapshot?.FormattedDate ?? "未実行";
        var statusItem = new ToolStripMenuItem($"最終バックアップ: {latestDate}") { Enabled = false };
        menu.Items.Add(statusItem);

        // 次回自動予定
        var nextPlanItem = new ToolStripMenuItem($"次回予定: {_viewModel.DashboardVM.NextBackupText}") { Enabled = false };
        menu.Items.Add(nextPlanItem);

        menu.Items.Add(new ToolStripSeparator());

        // 今すぐバックアップ
        var backupNowItem = new ToolStripMenuItem("⚡ 今すぐバックアップを実行", null, async (s, e) =>
        {
            var result = await _viewModel.ExecuteTrayBackupAsync();
            if (result.IsSuccess)
            {
                ShowTrayNotification("バックアップ完了", $"バックアップが正常に完了しました ({result.FilesCount} 件)", ToolTipIcon.Info);
            }
            else
            {
                ShowTrayNotification("バックアップ失敗", result.ErrorMessage ?? "バックアップに失敗しました。", ToolTipIcon.Error);
            }
            UpdateTrayContextMenu();
        });
        menu.Items.Add(backupNowItem);

        // テンプレート適用サブメニュー
        var templateMenu = new ToolStripMenuItem("✨ プロンプトテンプレートを適用");
        foreach (var t in _viewModel.TemplateService.Templates)
        {
            var currentTemplate = t;
            var item = new ToolStripMenuItem(currentTemplate.Title, null, (s, e) =>
            {
                try
                {
                    _viewModel.ApplyTemplateFromTray(currentTemplate);
                    ShowTrayNotification("テンプレート適用完了", $"[{currentTemplate.Title}] を GEMINI.md に適用しました。", ToolTipIcon.Info);
                }
                catch (Exception ex)
                {
                    ShowTrayNotification("適用エラー", ex.Message, ToolTipIcon.Error);
                }
            });
            templateMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(templateMenu);

        menu.Items.Add(new ToolStripSeparator());

        // ダッシュボードを開く
        var openItem = new ToolStripMenuItem("📊 管理ダッシュボードを開く...", null, (s, e) => ShowAndActivateWindow());
        menu.Items.Add(openItem);

        menu.Items.Add(new ToolStripSeparator());

        // 終了
        var exitItem = new ToolStripMenuItem("✕ 終了", null, (s, e) =>
        {
            _isExplicitExit = true;
            Close();
        });
        menu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = menu;
    }

    private void ShowAndActivateWindow()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        UpdateTrayContextMenu();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_isExplicitExit)
        {
            e.Cancel = true;
            Hide();
            ShowTrayNotification("バックグラウンド常駐中", "KanoAyu Antigravity Backup はタスクトレイで動作を継続します。", ToolTipIcon.Info);
            return;
        }

        _notifyIcon?.Dispose();
        _viewModel.SchedulerService.Dispose();
    }

    private void OnSchedulerBackupCompleted(BackupResult result)
    {
        var modeEnum = EnumExtensions.FromDescription(_viewModel.ConfigService.Config.NotificationMode, NotificationMode.All);

        if (modeEnum == NotificationMode.None)
        {
            return;
        }

        if (result.IsSuccess)
        {
            if (modeEnum == NotificationMode.All)
            {
                ShowTrayNotification("定期バックアップ完了", $"スナップショットを正常に保存しました ({result.FilesCount} 件)", ToolTipIcon.Info);
            }
        }
        else
        {
            ShowTrayNotification("定期バックアップ失敗", result.ErrorMessage ?? "自動バックアップに失敗しました。", ToolTipIcon.Error);
        }

        UpdateTrayContextMenu();
    }

    private void ShowTrayNotification(string title, string text, ToolTipIcon icon)
    {
        _notifyIcon?.ShowBalloonTip(3000, title, text, icon);
    }

    private System.Drawing.Icon CreateAppIcon()
    {
        try
        {
            var exeDir = AppDomain.CurrentDomain.BaseDirectory;
            var icoPath = Path.Combine(exeDir, "Resources", "app.ico");
            if (File.Exists(icoPath))
            {
                return new System.Drawing.Icon(icoPath);
            }

            var resourceUri = new Uri("pack://application:,,,/Resources/app.ico");
            var streamInfo = System.Windows.Application.GetResourceStream(resourceUri);
            if (streamInfo != null)
            {
                return new System.Drawing.Icon(streamInfo.Stream);
            }
        }
        catch
        {
            // フォールバック
        }

        return System.Drawing.SystemIcons.Application;
    }
}
