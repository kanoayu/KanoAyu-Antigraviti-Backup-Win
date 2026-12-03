using System;
using System.Diagnostics;
using KanoAyuAntigravitiBackup.Models;
using Microsoft.Win32;

namespace KanoAyuAntigravitiBackup.Services;

public class StartupManager
{
    private const string RunRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppRegistryName = "KanoAyuAntigravitiBackup";

    public AutoLaunchState GetLaunchState()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, false);
            var value = key?.GetValue(AppRegistryName);
            return value != null ? AutoLaunchState.Enabled : AutoLaunchState.Disabled;
        }
        catch
        {
            return AutoLaunchState.Disabled;
        }
    }

    public bool IsRegisteredWithMinimized()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, false);
            var value = key?.GetValue(AppRegistryName) as string;
            return value != null && value.Contains("--minimized", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }

    public void SetLaunchState(AutoLaunchState state, bool startMinimized)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, true);
            if (key == null)
            {
                return;
            }

            if (state == AutoLaunchState.Enabled)
            {
                var exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrEmpty(exePath))
                {
                    return;
                }

                var commandValue = startMinimized ? $"\"{exePath}\" --minimized" : $"\"{exePath}\"";
                key.SetValue(AppRegistryName, commandValue);
            }
            else
            {
                key.DeleteValue(AppRegistryName, false);
            }
        }
        catch
        {
            // レジストリ書き込み失敗時は無視
        }
    }
}
