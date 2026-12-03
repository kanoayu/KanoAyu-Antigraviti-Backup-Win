using System;
using System.ComponentModel;

namespace KanoAyuAntigravitiBackup.Models;

public enum BackupTriggerType
{
    [Description("手動")]
    Manual,

    [Description("定期自動")]
    Scheduled,

    [Description("復元前自動退避")]
    PreRestoreSafety
}

public enum RestoreScope
{
    [Description("すべてのファイル")]
    AllFiles,

    [Description("Markdownのみ (.md)")]
    MarkdownOnly,

    [Description("設定・データファイルのみ")]
    ConfigsOnly
}

public enum BackupInterval
{
    [Description("無効")]
    Disabled,

    [Description("30分ごと")]
    Minutes30,

    [Description("1時間ごと")]
    Hours1,

    [Description("3時間ごと")]
    Hours3,

    [Description("6時間ごと")]
    Hours6,

    [Description("12時間ごと")]
    Hours12,

    [Description("24時間ごと")]
    Hours24
}

public enum AutoLaunchState
{
    [Description("無効")]
    Disabled,

    [Description("有効")]
    Enabled
}

public enum NotificationMode
{
    [Description("すべて通知 (成功・失敗)")]
    All,

    [Description("失敗のみ通知")]
    ErrorsOnly,

    [Description("通知しない")]
    None
}

public enum TemplateKind
{
    [Description("キャラクター / 人格")]
    CharacterPersonality,

    [Description("コーディング特化")]
    CodingSpecialized,

    [Description("システム設定")]
    SystemPrompt,

    [Description("カスタム")]
    Custom
}

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field == null)
        {
            return value.ToString();
        }

        var attributes = (DescriptionAttribute[])field.GetCustomAttributes(typeof(DescriptionAttribute), false);
        return attributes.Length > 0 ? attributes[0].Description : value.ToString();
    }

    public static T FromDescription<T>(string description, T defaultValue) where T : struct, Enum
    {
        foreach (var field in typeof(T).GetFields())
        {
            if (Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) is DescriptionAttribute attribute)
            {
                if (attribute.Description.Equals(description, StringComparison.OrdinalIgnoreCase))
                {
                    return (T)field.GetValue(null)!;
                }
            }
            else if (field.Name.Equals(description, StringComparison.OrdinalIgnoreCase))
            {
                return (T)field.GetValue(null)!;
            }
        }

        return defaultValue;
    }
}
