using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace MeetYourPassword.Desktop.Services;

/// <summary>Follows the Windows mode until the user picks one, which is kept in a small text file.</summary>
public sealed class WindowsTheme(string settingFilePath) : ITheme
{
    private const string Dark = "dark";
    private const string Light = "light";

    public bool IsDark { get; private set; }

    /// <summary>Applies the remembered mode. Call before showing a window.</summary>
    public void Load() => Apply(ReadChoice() switch
    {
        Dark => true,
        Light => false,
        _ => IsWindowsDark(),
    });

    public void SetDark(bool isDark)
    {
        Apply(isDark);

        try
        {
            File.WriteAllText(settingFilePath, isDark ? Dark : Light);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The mode still changes. It is only forgotten when the application closes.
        }
    }

    private void Apply(bool isDark)
    {
        IsDark = isDark;
        var assembly = typeof(WindowsTheme).Assembly.GetName().Name;
        var palette = new Uri($"/{assembly};component/Palette.{(isDark ? "Dark" : "Light")}.xaml", UriKind.Relative);

        // App.xaml keeps the palette first.
        System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary { Source = palette };
    }

    private string? ReadChoice()
    {
        try
        {
            return File.Exists(settingFilePath) ? File.ReadAllText(settingFilePath).Trim() : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsWindowsDark() => Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;
}
