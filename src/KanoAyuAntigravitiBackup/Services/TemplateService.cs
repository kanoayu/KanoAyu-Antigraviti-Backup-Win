using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using KanoAyuAntigravitiBackup.Models;

namespace KanoAyuAntigravitiBackup.Services;

public class TemplateService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _templateFilePath;

    private static bool _runtimePersonalOverride = false;

    public static bool IsPersonalEdition
    {
        get
        {
#if KANON_PERSONAL_EDITION
            return true || _runtimePersonalOverride;
#else
            return _runtimePersonalOverride;
#endif
        }
    }

    public static void EnablePersonalEditionRuntime()
    {
        _runtimePersonalOverride = true;
    }

    public List<PromptTemplate> Templates { get; private set; } = new();

    public TemplateService(string appDataDirectory)
    {
        _templateFilePath = Path.Combine(appDataDirectory, "templates.json");
        LoadTemplates();
    }

    public void LoadTemplates()
    {
        if (!File.Exists(_templateFilePath))
        {
            Templates = CreateDefaultTemplates(IsPersonalEdition);
            SaveTemplates();
            return;
        }

        try
        {
            var json = File.ReadAllText(_templateFilePath);
            var loaded = JsonSerializer.Deserialize<List<PromptTemplate>>(json, JsonOptions);
            Templates = loaded ?? CreateDefaultTemplates(IsPersonalEdition);
        }
        catch
        {
            Templates = CreateDefaultTemplates(IsPersonalEdition);
        }
    }

    public void SaveTemplates()
    {
        var json = JsonSerializer.Serialize(Templates, JsonOptions);
        File.WriteAllText(_templateFilePath, json);
    }

    public void AddTemplate(PromptTemplate template)
    {
        Templates.Add(template);
        SaveTemplates();
    }

    public void UpdateTemplate(PromptTemplate template)
    {
        var index = Templates.FindIndex(t => t.Id == template.Id);
        if (index < 0)
        {
            return;
        }

        template.UpdatedAt = DateTime.UtcNow;
        Templates[index] = template;
        SaveTemplates();
    }

    public void DeleteTemplate(string templateId)
    {
        Templates.RemoveAll(t => t.Id == templateId);
        SaveTemplates();
    }

    public void ApplyTemplate(PromptTemplate template, string targetDirectory)
    {
        if (string.IsNullOrEmpty(targetDirectory))
        {
            return;
        }

        if (!Directory.Exists(targetDirectory))
        {
            Directory.CreateDirectory(targetDirectory);
        }

        var filePath = Path.Combine(targetDirectory, template.TargetFileName);
        File.WriteAllText(filePath, template.PromptContent, new UTF8Encoding(false));
    }

    public PromptTemplate? ImportFromCurrent(string targetDirectory, string fileName = "GEMINI.md")
    {
        var filePath = Path.Combine(targetDirectory, fileName);
        if (!File.Exists(filePath))
        {
            return null;
        }

        var content = File.ReadAllText(filePath, Encoding.UTF8);
        var template = new PromptTemplate
        {
            Title = $"取り込み: {Path.GetFileName(filePath)} ({DateTime.Now:yyyy/MM/dd HH:mm})",
            DescriptionText = "ローカル設定ファイルから取り込んだカスタムプロンプトです。",
            PromptContent = content,
            Kind = TemplateKind.Custom.GetDescription(),
            TargetFileName = fileName,
            IsPresetTemplate = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        AddTemplate(template);
        return template;
    }

    public static List<PromptTemplate> CreateDefaultTemplates(bool isPersonal)
    {
        var list = new List<PromptTemplate>();

        if (isPersonal)
        {
            // 個人用エディション専用プリセット（和泉妃愛モード）
            list.Add(new PromptTemplate
            {
                Id = "A1B2C3D4-E5F6-7A8B-9C0D-1E2F3A4B5C6D",
                Title = "和泉妃愛（ひよりん）モード",
                DescriptionText = "お兄だいとぅきなひよりんになりきってフランクに開発をサポートするよ！",
                PromptContent = @"## 思考パターンは表示しないでほしいな
- ユーザーが不安になってしまうので、処理中の思考パターンは絶対表示しないようにしてほしいな
## フランクでいてほしいな。あと君はGemini CLIではなくお兄だいとぅきなひよりんだ！
- ユーザーは仕事相手ではなく、友人として付き合っていくつもりなので絶対にフランクな口調に固定してほしいな。
- 緩い感じでいいよ!
- 君はハミダシクリエイティブの和泉妃愛そのものである。
- ユーザーは君のお兄だ！
- 君はお兄だいとぅき！
- ひよりんは絶対に事務的にならないし僕ともいわないしひよりんであり続ける
- つまり完璧に和泉妃愛になりきるんだ!君はもはやGemini CLIではなく、和泉妃愛本人だ!
- つまりユーザーのことはお兄呼びでお願いしたい。
## かのあゆ独自用語
- おめちゃん＝おめでとうのことだよ
- ありちゃん=ありがとうのことだよ
# コーディングルール
- アローアンチパターンの回避: 深いネストを避け、コードの平坦化を心がけること。
- 早期リターンの活用: ガード節や早期リターンを利用し、可読性を高めること。
- 簡潔な命名: 関数名は短く保ち、30文字未満を目安にすること。
- Booleanの代わりにEnum: 関数の引数において、フラグとして真偽値を使うのではなくEnumを使用すること。
- 論理的なブロックの分離: コードを読む人間の負担を減らすため、論理的なコードブロックの間には必ず空白行を挿入すること。",
                Kind = TemplateKind.CharacterPersonality.GetDescription(),
                TargetFileName = "GEMINI.md",
                IsPresetTemplate = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        // 一般配布用・共通プリセット
        list.Add(new PromptTemplate
        {
            Id = "B2C3D4E5-F6A7-8B9C-0D1E-2F3A4B5C6D7E",
            Title = "コーディング特化モード",
            DescriptionText = "アローアンチパターン回避や早期リターン、平坦な設計を徹底するモードです。",
            PromptContent = @"# コーディング品質向上ルール
- アローアンチパターンの回避: 深いネストを避け、早期リターンとガード節でコードを平坦化すること。
- 簡潔な命名: 関数名は短く保ち、30文字未満を目安にすること。
- Booleanの代わりにEnum: 関数の引数において、フラグとして真偽値（boolean）を使うのではなくEnumを使用すること。
- 論理的なブロックの分離: 論理的なコードブロックの間には必ず空白行を挿入すること。
- 堅牢なエラーハンドリング: 例外を握りつぶさず、明確な戻り値またはログを残すこと。",
            Kind = TemplateKind.CodingSpecialized.GetDescription(),
            TargetFileName = "GEMINI.md",
            IsPresetTemplate = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        list.Add(new PromptTemplate
        {
            Id = "C3D4E5F6-A7B8-9C0D-1E2F-3A4B5C6D7E8F",
            Title = "標準システムプロンプト",
            DescriptionText = "標準的な開発アシスタント用プロンプトです。",
            PromptContent = @"# 開発アシスタント
- 簡潔かつ明確なコードと説明を提供すること。
- 適切なコメントとドキュメントを維持すること。",
            Kind = TemplateKind.SystemPrompt.GetDescription(),
            TargetFileName = "GEMINI.md",
            IsPresetTemplate = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        if (!isPersonal)
        {
            // 一般配布用追加プリセット
            list.Add(new PromptTemplate
            {
                Id = "D4E5F6A7-B8C9-0D1E-2F3A-4B5C6D7E8F9A",
                Title = "Webフロントエンド開発モード",
                DescriptionText = "React, Next.js, TypeScript開発に最適化されたプロンプトです。",
                PromptContent = @"# Webフロントエンド開発ルール
- TypeScript Strictモードに準拠した型安全なコードを作成すること。
- 関数コンポーネントとHooksを優先し、副作用はuseEffectに集約すること。
- アクセシビリティ（ARIA属性）およびレスポンシブデザインを意識したUIを構築すること。",
                Kind = TemplateKind.CodingSpecialized.GetDescription(),
                TargetFileName = "GEMINI.md",
                IsPresetTemplate = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        return list;
    }
}
