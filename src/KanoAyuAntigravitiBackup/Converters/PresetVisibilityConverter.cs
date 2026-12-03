using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace KanoAyuAntigravitiBackup.Converters;

public class PresetVisibilityConverter : IValueConverter
{
    public static PresetVisibilityConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isPreset && isPreset)
        {
            return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
