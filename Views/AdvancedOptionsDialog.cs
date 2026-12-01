using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiniGameHub.Models;

namespace MiniGameHub.Views;

public class AdvancedOptionsDialog : Window
{
    public AdvancedOptionsDialog(GameMode mode, AdvancedOptions options)
    {
        Title = "Tùy chọn nâng cao";
        Width = 400;
        Height = 260;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(42, 20, 82));

        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(new TextBlock
        {
            Text = $"⚙ Tùy chọn nâng cao - {mode}",
            Foreground = new SolidColorBrush(Color.FromRgb(255, 209, 59)),
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 14)
        });

        if (mode == GameMode.Quiz)
        {
            var chkQ = new CheckBox
            {
                Content = "Xáo trộn thứ tự câu hỏi",
                IsChecked = options.ShuffleQuestions,
                Foreground = Brushes.White,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 10)
            };
            var chkO = new CheckBox
            {
                Content = "Xáo trộn đáp án A, B, C, D",
                IsChecked = options.ShuffleOptions,
                Foreground = Brushes.White,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 10)
            };
            chkQ.Checked += (_, _) => options.ShuffleQuestions = true;
            chkQ.Unchecked += (_, _) => options.ShuffleQuestions = false;
            chkO.Checked += (_, _) => options.ShuffleOptions = true;
            chkO.Unchecked += (_, _) => options.ShuffleOptions = false;
            root.Children.Add(chkQ);
            root.Children.Add(chkO);
        }
        else if (mode == GameMode.RandomPicker)
        {
            var chk = new CheckBox
            {
                Content = "Tự động loại bỏ mục đã trúng sau khi quay",
                IsChecked = options.RemoveWinnerAfterPick,
                Foreground = Brushes.White,
                FontSize = 14
            };
            chk.Checked += (_, _) => options.RemoveWinnerAfterPick = true;
            chk.Unchecked += (_, _) => options.RemoveWinnerAfterPick = false;
            root.Children.Add(chk);
        }
        else if (mode == GameMode.DuckRace)
        {
            root.Children.Add(new TextBlock
            {
                Text = "Thời gian đua (chọn nhanh hoặc nhập số phút):",
                Foreground = Brushes.White,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var lbl = new TextBlock
            {
                Text = options.RaceDurationSeconds >= 60
                    ? $"Hiện tại: {options.RaceDurationSeconds / 60.0:0.#} phút ({options.RaceDurationSeconds} giây)"
                    : $"Hiện tại: {options.RaceDurationSeconds} giây",
                Foreground = new SolidColorBrush(Color.FromRgb(255, 209, 59)),
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            };

            var presetRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            void AddPreset(string text, int secs)
            {
                var b = new Button { Content = text, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 8, 0) };
                b.Click += (_, _) =>
                {
                    options.RaceDurationSeconds = secs;
                    lbl.Text = secs >= 60 ? $"Hiện tại: {secs / 60.0:0.#} phút ({secs} giây)" : $"Hiện tại: {secs} giây";
                };
                presetRow.Children.Add(b);
            }
            AddPreset("Nhanh (30s)", 30);
            AddPreset("10 phút", 600);
            AddPreset("15 phút", 900);

            var customRow = new StackPanel { Orientation = Orientation.Horizontal };
            var txtMin = new TextBox { Width = 80, Height = 28, Text = (options.RaceDurationSeconds / 60.0).ToString("0.#"), VerticalContentAlignment = VerticalAlignment.Center };
            var btnApply = new Button { Content = "Áp dụng (phút)", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(8, 0, 0, 0) };
            btnApply.Click += (_, _) =>
            {
                if (double.TryParse(txtMin.Text.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double mins) && mins > 0)
                {
                    options.RaceDurationSeconds = System.Math.Max(5, (int)(mins * 60));
                    lbl.Text = $"Hiện tại: {mins:0.#} phút ({options.RaceDurationSeconds} giây)";
                }
            };
            customRow.Children.Add(txtMin);
            customRow.Children.Add(btnApply);

            root.Children.Add(lbl);
            root.Children.Add(presetRow);
            root.Children.Add(customRow);
        }
        else if (mode == GameMode.Lottery)
        {
            var chk = new CheckBox
            {
                Content = "Cho phép quay trùng số đã trúng",
                IsChecked = options.AllowDuplicateLottery,
                Foreground = Brushes.White,
                FontSize = 14
            };
            chk.Checked += (_, _) => options.AllowDuplicateLottery = true;
            chk.Unchecked += (_, _) => options.AllowDuplicateLottery = false;
            root.Children.Add(chk);
        }

        var btnClose = new Button
        {
            Content = "Đóng",
            Width = 100,
            Height = 34,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 24, 0, 0),
            IsDefault = true
        };
        btnClose.Click += (_, _) => Close();
        root.Children.Add(btnClose);

        Content = root;
    }
}
