using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace MeetYourPassword.Desktop.Controls;

/// <summary>
/// Shows the encrypted text while locked. When the password arrives, the encrypted characters
/// turn into it from left to right.
/// </summary>
public sealed class DecodingText : TextBlock
{
    private const int StepCount = 24;

    public static readonly DependencyProperty CipherTextProperty = DependencyProperty.Register(
        nameof(CipherText), typeof(string), typeof(DecodingText), new PropertyMetadata(string.Empty, OnTextChanged));

    public static readonly DependencyProperty PlainTextProperty = DependencyProperty.Register(
        nameof(PlainText), typeof(string), typeof(DecodingText), new PropertyMetadata(null, OnTextChanged));

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(20) };
    private int _step;

    public DecodingText()
    {
        _timer.Tick += (_, _) => Advance();
        Unloaded += (_, _) => _timer.Stop();
    }

    public string CipherText
    {
        get => (string)GetValue(CipherTextProperty);
        set => SetValue(CipherTextProperty, value);
    }

    public string? PlainText
    {
        get => (string?)GetValue(PlainTextProperty);
        set => SetValue(PlainTextProperty, value);
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DecodingText)d).Restart();

    private void Restart()
    {
        _timer.Stop();
        _step = 0;

        if (PlainText is null)
        {
            Text = CipherText;
        }
        else if (!SystemParameters.ClientAreaAnimation || CipherText.Length == 0)
        {
            Text = PlainText;
        }
        else
        {
            _timer.Start();
        }
    }

    private void Advance()
    {
        _step++;

        if (PlainText is not { } plainText || _step >= StepCount)
        {
            _timer.Stop();
            Text = PlainText ?? CipherText;
            return;
        }

        // The encrypted tail also shrinks or grows until it reaches the password's length.
        var progress = (double)_step / StepCount;
        var decoded = (int)(plainText.Length * progress);
        var length = (int)(CipherText.Length + ((plainText.Length - CipherText.Length) * progress));
        var tail = Enumerable.Range(decoded, Math.Max(0, length - decoded))
            .Select(i => CipherText[(i + (_step * 7)) % CipherText.Length]);
        Text = plainText[..decoded] + string.Concat(tail);
    }
}
