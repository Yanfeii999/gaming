using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiniGameHub.Services;

namespace MiniGameHub.Views;

public class McpConfigDialog : Window
{
    private readonly TextBox _txtJson;
    private readonly TextBlock _txtCopyStatus;

    public McpConfigDialog()
    {
        Title = "Tích hợp MCP Server (AI Agent)";
        Width = 660;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(34, 16, 66));

        var root = new Grid { Margin = new Thickness(22) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Title
        var title = new TextBlock
        {
            Text = "🔌 KẾT NỐI AI AGENT QUA MCP SERVER",
            Foreground = new SolidColorBrush(Color.FromRgb(255, 209, 59)),
            FontSize = 18,
            FontWeight = FontWeights.ExtraBold,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(title, 0);
        root.Children.Add(title);

        // Section 1: JSON Config
        var jsonPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        jsonPanel.Children.Add(new TextBlock
        {
            Text = "1. Source cấu hình MCP (đã điền sẵn đường dẫn .exe thực tế):",
            Foreground = Brushes.White,
            FontWeight = FontWeights.Bold,
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 6)
        });

        string json = McpServerService.GetMcpConfigJson();
        SaveMcpConfigFile(json);

        _txtJson = new TextBox
        {
            Text = json,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 140,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12.5,
            Background = new SolidColorBrush(Color.FromRgb(20, 9, 41)),
            Foreground = new SolidColorBrush(Color.FromRgb(134, 239, 172)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(140, 82, 255)),
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(10),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        jsonPanel.Children.Add(_txtJson);

        var copyRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var btnCopy = new Button
        {
            Content = "📋 Copy JSON",
            Padding = new Thickness(14, 6, 14, 6),
            Background = new SolidColorBrush(Color.FromRgb(255, 209, 59)),
            Foreground = new SolidColorBrush(Color.FromRgb(34, 16, 66)),
            FontWeight = FontWeights.Bold,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        _txtCopyStatus = new TextBlock
        {
            Text = "",
            Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0)
        };
        btnCopy.Click += (_, _) =>
        {
            SoundService.PlayClick();
            Clipboard.SetText(_txtJson.Text);
            SaveMcpConfigFile(_txtJson.Text);
            _txtCopyStatus.Text = "✔ Đã copy! (Đã lưu mcp_config.json cạnh .exe)";
        };
        copyRow.Children.Add(btnCopy);
        copyRow.Children.Add(_txtCopyStatus);
        jsonPanel.Children.Add(copyRow);

        Grid.SetRow(jsonPanel, 1);
        root.Children.Add(jsonPanel);

        // Section 2: Guide
        var guideBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(49, 24, 94)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(110, 68, 196)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14)
        };
        var guideScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        guideScroll.Content = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.FromRgb(235, 226, 255)),
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20,
            Text =
                "2. Hướng dẫn tích hợp nhanh cho Giáo viên:\n" +
                "• Bước 1: Bấm nút [📋 Copy JSON] ở trên.\n" +
                "• Bước 2: Mở cài đặt MCP của AI Agent (Antigravity / Claude Desktop / Cursor / Codex...) và dán đoạn JSON vào file cấu hình MCP.\n" +
                "• Bước 3: Restart / Reload MCP trên AI Agent để kết nối tới MiniGameHub.exe --mcp.\n" +
                "• Bước 4: Ra lệnh cho AI Agent tạo đề -> File .docx sẽ tự động lưu vào DeTracNghiem và cập nhật ngay lên app!\n\n" +
                "Các MCP Tools hỗ trợ:\n" +
                "  - create_abcd_quiz_docx (Trắc nghiệm 4 lựa chọn A, B, C, D)\n" +
                "  - create_true_false_quiz_docx (Đúng / Sai 4 ý a, b, c, d)\n" +
                "  - create_short_answer_quiz_docx (Trả lời ngắn đáp án SỐ)\n" +
                "  - list_quiz_files (Xem danh sách file đề hiện có)\n\n" +
                "Câu lệnh mẫu: \"Hãy dùng MCP minigame-quiz-hub tạo 5 câu trắc nghiệm ABCD môn Tin học lớp 12.\""
        };
        guideBorder.Child = guideScroll;
        Grid.SetRow(guideBorder, 2);
        root.Children.Add(guideBorder);

        // Close Button
        var btnClose = new Button
        {
            Content = "Đóng",
            Width = 100,
            Height = 34,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
            IsDefault = true
        };
        btnClose.Click += (_, _) => Close();
        Grid.SetRow(btnClose, 3);
        root.Children.Add(btnClose);

        Content = root;
    }

    private static void SaveMcpConfigFile(string json)
    {
        try
        {
            string path = Path.Combine(System.AppContext.BaseDirectory, "mcp_config.json");
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }
        catch
        {
            // Ignore IO errors
        }
    }
}
