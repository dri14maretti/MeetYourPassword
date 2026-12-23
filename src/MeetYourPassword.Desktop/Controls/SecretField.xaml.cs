using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace MeetYourPassword.Desktop.Controls;

/// <summary>A masked field with a button to show what was typed.</summary>
public partial class SecretField : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(SecretField),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(
        nameof(FieldName), typeof(string), typeof(SecretField), new PropertyMetadata(string.Empty));

    public SecretField()
    {
        InitializeComponent();
        ShowToggleState();
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Name read by screen readers.</summary>
    public string FieldName
    {
        get => (string)GetValue(FieldNameProperty);
        set => SetValue(FieldNameProperty, value);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var field = (SecretField)d;
        var value = (string?)e.NewValue ?? string.Empty;

        if (field.HiddenBox.Password != value)
        {
            field.HiddenBox.Password = value;
        }
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e) => SetCurrentValue(ValueProperty, HiddenBox.Password);

    private void OnVisibilityChanged(object sender, RoutedEventArgs e)
    {
        ShowToggleState();

        if (VisibleBox.IsVisible)
        {
            VisibleBox.Focus();
            VisibleBox.CaretIndex = VisibleBox.Text.Length;
        }
        else
        {
            HiddenBox.Focus();
        }
    }

    private void ShowToggleState()
    {
        var isVisible = VisibilityToggle.IsChecked == true;
        var name = isVisible ? "Esconder o que digitei" : "Mostrar o que digitei";
        VisibilityToggle.Content = isVisible ? "" : "";
        VisibilityToggle.ToolTip = name;
        AutomationProperties.SetName(VisibilityToggle, name);
        VisibleBox.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
        HiddenBox.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;
    }
}
