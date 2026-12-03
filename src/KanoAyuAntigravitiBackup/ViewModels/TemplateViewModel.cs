using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using KanoAyuAntigravitiBackup.Models;
using KanoAyuAntigravitiBackup.Services;

namespace KanoAyuAntigravitiBackup.ViewModels;

public class TemplateViewModel : ViewModelBase
{
    private readonly TemplateService _templateService;
    private readonly ConfigService _configService;

    private PromptTemplate? _selectedTemplate;
    private string _editTitle = string.Empty;
    private string _editDescription = string.Empty;
    private string _editContent = string.Empty;
    private string _editKind = TemplateKind.CharacterPersonality.GetDescription();
    private string _editFileName = "GEMINI.md";
    private string _statusMessage = "テンプレートを選択してください。";

    public ObservableCollection<PromptTemplate> Templates { get; } = new();

    public ObservableCollection<string> AvailableKinds { get; } = new()
    {
        TemplateKind.CharacterPersonality.GetDescription(),
        TemplateKind.CodingSpecialized.GetDescription(),
        TemplateKind.SystemPrompt.GetDescription(),
        TemplateKind.Custom.GetDescription()
    };

    public PromptTemplate? SelectedTemplate
    {
        get => _selectedTemplate;
        set
        {
            if (SetProperty(ref _selectedTemplate, value))
            {
                LoadSelectedTemplateDetails();
            }
        }
    }

    public string EditTitle
    {
        get => _editTitle;
        set => SetProperty(ref _editTitle, value);
    }

    public string EditDescription
    {
        get => _editDescription;
        set => SetProperty(ref _editDescription, value);
    }

    public string EditContent
    {
        get => _editContent;
        set => SetProperty(ref _editContent, value);
    }

    public string EditKind
    {
        get => _editKind;
        set => SetProperty(ref _editKind, value);
    }

    public string EditFileName
    {
        get => _editFileName;
        set => SetProperty(ref _editFileName, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand CreateNewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand ApplyCommand { get; }

    public ICommand ImportCurrentCommand { get; }

    public TemplateViewModel(TemplateService templateService, ConfigService configService)
    {
        _templateService = templateService;
        _configService = configService;

        CreateNewCommand = new RelayCommand(CreateNewTemplate);
        SaveCommand = new RelayCommand(SaveCurrentTemplate, () => !string.IsNullOrWhiteSpace(EditTitle));
        DeleteCommand = new RelayCommand(DeleteCurrentTemplate, () => SelectedTemplate != null);
        ApplyCommand = new RelayCommand(ApplySelectedTemplate, () => SelectedTemplate != null);
        ImportCurrentCommand = new RelayCommand(ImportFromCurrentFile);

        RefreshTemplates();
    }

    public void RefreshTemplates()
    {
        _templateService.LoadTemplates();
        Templates.Clear();
        foreach (var t in _templateService.Templates)
        {
            Templates.Add(t);
        }

        SelectedTemplate = Templates.FirstOrDefault();
    }

    private void LoadSelectedTemplateDetails()
    {
        if (SelectedTemplate == null)
        {
            EditTitle = string.Empty;
            EditDescription = string.Empty;
            EditContent = string.Empty;
            EditKind = TemplateKind.Custom.GetDescription();
            EditFileName = "GEMINI.md";
            return;
        }

        EditTitle = SelectedTemplate.Title;
        EditDescription = SelectedTemplate.DescriptionText;
        EditContent = SelectedTemplate.PromptContent;
        EditKind = SelectedTemplate.Kind;
        EditFileName = SelectedTemplate.TargetFileName;
    }

    private void CreateNewTemplate()
    {
        var newTemplate = new PromptTemplate
        {
            Title = "新規テンプレート",
            DescriptionText = "新しいプロンプトテンプレートの説明です。",
            PromptContent = "# 新規プロンプト\n\nここにプロンプトを入力してください。",
            Kind = TemplateKind.Custom.GetDescription(),
            TargetFileName = "GEMINI.md",
            IsPresetTemplate = false
        };

        _templateService.AddTemplate(newTemplate);
        RefreshTemplates();
        SelectedTemplate = Templates.FirstOrDefault(t => t.Id == newTemplate.Id);
        StatusMessage = "新規テンプレートを作成しました。";
    }

    private void SaveCurrentTemplate()
    {
        if (SelectedTemplate == null)
        {
            return;
        }

        SelectedTemplate.Title = EditTitle;
        SelectedTemplate.DescriptionText = EditDescription;
        SelectedTemplate.PromptContent = EditContent;
        SelectedTemplate.Kind = EditKind;
        SelectedTemplate.TargetFileName = EditFileName;

        _templateService.UpdateTemplate(SelectedTemplate);
        RefreshTemplates();
        StatusMessage = $"テンプレート [{EditTitle}] を保存しました。";
    }

    private void DeleteCurrentTemplate()
    {
        if (SelectedTemplate == null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"テンプレート [{SelectedTemplate.Title}] を削除しますか？",
            "削除確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning
        );

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _templateService.DeleteTemplate(SelectedTemplate.Id);
        RefreshTemplates();
        StatusMessage = "テンプレートを削除しました。";
    }

    private void ApplySelectedTemplate()
    {
        if (SelectedTemplate == null)
        {
            return;
        }

        var targetDir = _configService.Config.SourceDirectories.FirstOrDefault()
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");

        var confirm = MessageBox.Show(
            $"テンプレート [{SelectedTemplate.Title}] を\n[{Path.Combine(targetDir, SelectedTemplate.TargetFileName)}]\nに上書き適用しますか？",
            "適用確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question
        );

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            _templateService.ApplyTemplate(SelectedTemplate, targetDir);
            StatusMessage = $"[{SelectedTemplate.Title}] を適用しました！";
            MessageBox.Show($"テンプレート [{SelectedTemplate.Title}] を正常に適用しました！", "適用完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusMessage = $"適用失敗: {ex.Message}";
            MessageBox.Show($"適用中にエラーが発生しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ImportFromCurrentFile()
    {
        var targetDir = _configService.Config.SourceDirectories.FirstOrDefault()
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");

        var template = _templateService.ImportFromCurrent(targetDir, "GEMINI.md");
        if (template == null)
        {
            MessageBox.Show($"対象ファイル [{Path.Combine(targetDir, "GEMINI.md")}] が見つかりませんでした。", "取込不可", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        RefreshTemplates();
        SelectedTemplate = Templates.FirstOrDefault(t => t.Id == template.Id);
        StatusMessage = "現在の GEMINI.md をテンプレートとして取り込みました。";
    }
}
