using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;

namespace KanoAyuAntigravitiBackup.ViewModels;

public enum NavigationTab
{
    Dashboard,
    History,
    Templates,
    Settings
}

public class MainViewModel : ViewModelBase
{
    private readonly ConfigService _configService;
    private readonly BackupEngine _backupEngine;
    private readonly RestoreEngine _restoreEngine;
    private readonly TemplateService _templateService;
    private readonly StartupManager _startupManager;
    private readonly SchedulerService _schedulerService;

    private NavigationTab _currentTab = NavigationTab.Dashboard;
    private ViewModelBase _currentViewModel;

    public NavigationTab CurrentTab
    {
        get => _currentTab;
        set
        {
            if (SetProperty(ref _currentTab, value))
            {
                OnTabChanged();
            }
        }
    }

    public ViewModelBase CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public DashboardViewModel DashboardVM { get; }

    public HistoryViewModel HistoryVM { get; }

    public TemplateViewModel TemplateVM { get; }

    public SettingsViewModel SettingsVM { get; }

    public ICommand SwitchTabCommand { get; }

    public ICommand QuickBackupCommand { get; }

    public TemplateService TemplateService => _templateService;

    public ConfigService ConfigService => _configService;

    public SchedulerService SchedulerService => _schedulerService;

    public MainViewModel()
    {
        _configService = new ConfigService();
        _backupEngine = new BackupEngine(_configService);
        _restoreEngine = new RestoreEngine(_backupEngine, _configService);
        _templateService = new TemplateService(_configService.AppDataDirectory);
        _startupManager = new StartupManager();
        _schedulerService = new SchedulerService(_backupEngine, _configService);

        DashboardVM = new DashboardViewModel(_backupEngine, _configService, _schedulerService);
        HistoryVM = new HistoryViewModel(_backupEngine, _restoreEngine, _configService);
        TemplateVM = new TemplateViewModel(_templateService, _configService);
        SettingsVM = new SettingsViewModel(_configService, _startupManager, _schedulerService);

        _currentViewModel = DashboardVM;

        DashboardVM.BackupRequested += () => HistoryVM.RefreshHistory();
        HistoryVM.HistoryChanged += () => DashboardVM.RefreshData();
        SettingsVM.SettingsSaved += () =>
        {
            DashboardVM.RefreshData();
            HistoryVM.RefreshHistory();
        };

        SwitchTabCommand = new RelayCommand<NavigationTab>(tab => CurrentTab = tab);
        QuickBackupCommand = DashboardVM.BackupNowCommand;
    }

    public async Task<BackupResult> ExecuteTrayBackupAsync()
    {
        var result = await _backupEngine.ExecuteBackupAsync(BackupTriggerType.Manual);
        DashboardVM.RefreshData();
        HistoryVM.RefreshHistory();
        return result;
    }

    public void ApplyTemplateFromTray(PromptTemplate template)
    {
        var targetDir = _configService.Config.SourceDirectories.FirstOrDefault()
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");

        _templateService.ApplyTemplate(template, targetDir);
    }

    private void OnTabChanged()
    {
        switch (CurrentTab)
        {
            case NavigationTab.Dashboard:
                DashboardVM.RefreshData();
                CurrentViewModel = DashboardVM;
                break;
            case NavigationTab.History:
                HistoryVM.RefreshHistory();
                CurrentViewModel = HistoryVM;
                break;
            case NavigationTab.Templates:
                TemplateVM.RefreshTemplates();
                CurrentViewModel = TemplateVM;
                break;
            case NavigationTab.Settings:
                SettingsVM.LoadSettings();
                CurrentViewModel = SettingsVM;
                break;
        }
    }
}
