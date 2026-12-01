using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MiniGameHub.Views;

public class InputDialog : Window
{
    private readonly TextBox _textBox;
    public string ResponseText => _textBox.Text;

    public InputDialog(string title, string prompt, string defaultValue = "")
    {
        Title = title;
        Width = 380;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(42, 20, 82));

        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock
        {
            Text = prompt,
            Foreground = Brushes.White,
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8)
        });

        _textBox = new TextBox
        {
            Text = defaultValue,
            Height = 34,
            FontSize = 14,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(8, 0, 8, 0)
        };
        panel.Children.Add(_textBox);

        var btnRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };

        var btnOk = new Button { Content = "Lưu", Width = 80, Height = 32, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        btnOk.Click += (_, _) => { DialogResult = true; Close(); };

        var btnCancel = new Button { Content = "Hủy", Width = 80, Height = 32, IsCancel = true };
        btnRow.Children.Add(btnOk);
        btnRow.Children.Add(btnCancel);

        panel.Children.Add(btnRow);
        Content = panel;
    }
}
