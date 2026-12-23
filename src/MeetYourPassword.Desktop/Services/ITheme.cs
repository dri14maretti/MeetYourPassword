namespace MeetYourPassword.Desktop.Services;

/// <summary>Light or dark mode.</summary>
public interface ITheme
{
    bool IsDark { get; }

    /// <summary>Changes the colors at once and remembers the choice.</summary>
    void SetDark(bool isDark);
}
