using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using KanoAyuAntigravitiBackup.ViewModels;

namespace KanoAyuAntigravitiBackup.Converters;

public class TabVisibilityConverter : IValueConverter
{
    public NavigationTab TargetTab { get; set; } = NavigationTab.Dashboard;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is NavigationTab currentTab && currentTab == TargetTab)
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
