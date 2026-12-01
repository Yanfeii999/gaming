using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiniGameHub.Models;
using MiniGameHub.Services;

namespace MiniGameHub.Views;

public partial class QuizView : UserControl
{
    private readonly List<QuizQuestion> _questions;
    private readonly bool _shuffleOptions;
    private readonly MainWindow _mainWindow;
    private int _currentIndex;
    private int _score;
    private bool _isLocked;
    private int _currentCorrectIdx;

    // True/False state
    private readonly bool?[] _tfChoices = new bool?[4];
    private readonly List<(Border RowBorder, Button BtnTrue, Button BtnFalse)> _tfRowControls = new();

    private static readonly Brush DefaultBg = new SolidColorBrush(Color.FromRgb(52, 27, 99));
    private static readonly Brush SelectedBg = new SolidColorBrush(Color.FromRgb(109, 40, 217));
    private static readonly Brush PendingBg = new SolidColorBrush(Color.FromRgb(217, 119, 6));
    private static readonly Brush CorrectBg = new SolidColorBrush(Color.FromRgb(22, 163, 74));
    private static readonly Brush WrongBg = new SolidColorBrush(Color.FromRgb(220, 38, 38));

    public QuizView(List<QuizQuestion> questions, bool shuffleOptions, MainWindow mainWindow)
    {
        InitializeComponent();
        _questions = questions;
        _shuffleOptions = shuffleOptions;
        _mainWindow = mainWindow;
        LoadQuestion(0);
    }

    private void LoadQuestion(int index)
    {
        if (index >= _questions.Count)
        {
            ShowSummary();
            return;
        }

        _currentIndex = index;
        _isLocked = false;
        var q = _questions[index];

        TxtProgress.Text = $"Câu {index + 1} / {_questions.Count}  {q.TypeBadge}";
        TxtScore.Text = $"Điểm: {_score}";
        TxtQuestion.Text = q.QuestionText;

        AbcdPanel.Visibility = Visibility.Collapsed;
        TrueFalsePanel.Visibility = Visibility.Collapsed;
        ShortAnswerPanel.Visibility = Visibility.Collapsed;

        if (q.QuestionType == QuizQuestionType.Abcd)
        {
            AbcdPanel.Visibility = Visibility.Visible;
            TxtStatus.Text = "Chọn một đáp án A, B, C hoặc D!";
            var opts = q.Options.Select((text, i) => (text, isCorrect: i == q.CorrectIndex)).ToList();
            if (_shuffleOptions) opts = opts.OrderBy(_ => Random.Shared.Next()).ToList();

            _currentCorrectIdx = opts.FindIndex(o => o.isCorrect);
            TxtA.Text = $"A. {opts[0].text}";
            TxtB.Text = $"B. {opts[1].text}";
            TxtC.Text = $"C. {opts[2].text}";
            TxtD.Text = $"D. {opts[3].text}";
            foreach (var btn in new[] { BtnA, BtnB, BtnC, BtnD }) btn.Background = DefaultBg;
        }
        else if (q.QuestionType == QuizQuestionType.TrueFalse)
        {
            TrueFalsePanel.Visibility = Visibility.Visible;
            TxtStatus.Text = "Chọn Đúng hoặc Sai cho cả 4 ý a, b, c, d rồi bấm CHỐT ĐÁP ÁN!";
            BuildTrueFalseRows(q);
        }
        else if (q.QuestionType == QuizQuestionType.ShortAnswer)
        {
            ShortAnswerPanel.Visibility = Visibility.Visible;
            TxtShortAnswer.Text = string.Empty;
            TxtShortAnswer.Background = new SolidColorBrush(Color.FromRgb(34, 16, 66));
            BtnSubmitSa.IsEnabled = true;
            TxtStatus.Text = "Nhập đáp án số rồi bấm CHỐT ĐÁP ÁN!";
        }
    }

    private void BuildTrueFalseRows(QuizQuestion q)
    {
        TfRowsContainer.Children.Clear();
        _tfRowControls.Clear();
        Array.Clear(_tfChoices, 0, 4);
        BtnSubmitTf.IsEnabled = true;

        string[] labels = { "a", "b", "c", "d" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var rowBorder = new Border
            {
                Background = DefaultBg,
                BorderBrush = new SolidColorBrush(Color.FromRgb(140, 82, 255)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 0, 6)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tb = new TextBlock
            {
                Text = $"{labels[i]}. {q.Options[i]}",
                Foreground = Brushes.White,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, 0);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) };
            var btnTrue = new Button { Content = "Đúng", Width = 64, Height = 28, Margin = new Thickness(0, 0, 6, 0), Background = DefaultBg, Foreground = Brushes.White };
            var btnFalse = new Button { Content = "Sai", Width = 64, Height = 28, Background = DefaultBg, Foreground = Brushes.White };

            btnTrue.Click += (_, _) =>
            {
                if (_isLocked) return;
                SoundService.PlayClick();
                _tfChoices[idx] = true;
                btnTrue.Background = SelectedBg;
                btnFalse.Background = DefaultBg;
            };
            btnFalse.Click += (_, _) =>
            {
                if (_isLocked) return;
                SoundService.PlayClick();
                _tfChoices[idx] = false;
                btnFalse.Background = SelectedBg;
                btnTrue.Background = DefaultBg;
            };

            btnPanel.Children.Add(btnTrue);
            btnPanel.Children.Add(btnFalse);
            Grid.SetColumn(btnPanel, 1);

            grid.Children.Add(tb);
            grid.Children.Add(btnPanel);
            rowBorder.Child = grid;
            TfRowsContainer.Children.Add(rowBorder);
            _tfRowControls.Add((rowBorder, btnTrue, btnFalse));
        }
    }

    private async void Answer_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked) return;
        if (sender is not Button clickedBtn || !int.TryParse(clickedBtn.Tag?.ToString(), out int chosenIdx)) return;

        _isLocked = true;
        SoundService.PlayLockIn();
        clickedBtn.Background = PendingBg;
        TxtStatus.Text = "Đang chốt đáp án...";
        await Task.Delay(650);

        var buttons = new[] { BtnA, BtnB, BtnC, BtnD };
        if (chosenIdx == _currentCorrectIdx)
        {
            _score++;
            clickedBtn.Background = CorrectBg;
            TxtScore.Text = $"Điểm: {_score}";
            TxtStatus.Text = "🎉 Chính xác!";
            SoundService.PlayCorrect();
        }
        else
        {
            clickedBtn.Background = WrongBg;
            buttons[_currentCorrectIdx].Background = CorrectBg;
            TxtStatus.Text = $"❌ Rất tiếc! Đáp án đúng là {(char)('A' + _currentCorrectIdx)}.";
            SoundService.PlayWrong();
        }

        await Task.Delay(1300);
        LoadQuestion(_currentIndex + 1);
    }

    private async void BtnSubmitTf_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked) return;
        if (_tfChoices.Any(c => c == null))
        {
            MessageBox.Show("Vui lòng chọn Đúng hoặc Sai cho cả 4 ý!", "Thiếu lựa chọn", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _isLocked = true;
        BtnSubmitTf.IsEnabled = false;
        SoundService.PlayClick();
        await Task.Delay(500);

        var q = _questions[_currentIndex];
        int correctCount = 0;
        for (int i = 0; i < 4; i++)
        {
            bool isCorrect = _tfChoices[i] == q.TrueFalseAnswers[i];
            if (isCorrect) correctCount++;
            _tfRowControls[i].RowBorder.Background = isCorrect ? CorrectBg : WrongBg;
        }

        if (correctCount == 4)
        {
            _score++;
            TxtScore.Text = $"Điểm: {_score}";
            TxtStatus.Text = "🎉 Chính xác cả 4 ý!";
            SoundService.PlayCorrect();
        }
        else
        {
            TxtStatus.Text = $"Bạn đúng {correctCount}/4 ý!";
            SoundService.PlayWrong();
        }

        await Task.Delay(1600);
        LoadQuestion(_currentIndex + 1);
    }

    private async void BtnSubmitSa_Click(object sender, RoutedEventArgs e)
    {
        if (_isLocked) return;
        string raw = TxtShortAnswer.Text.Trim().Replace(',', '.');
        if (!double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double userVal))
        {
            MessageBox.Show("Vui lòng nhập một số hợp lệ!", "Sai định dạng", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _isLocked = true;
        BtnSubmitSa.IsEnabled = false;
        SoundService.PlayClick();
        await Task.Delay(500);

        var q = _questions[_currentIndex];
        string expectedRaw = q.ShortAnswerText.Trim().Replace(',', '.');
        bool isCorrect = double.TryParse(expectedRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out double expectedVal)
                         && Math.Abs(userVal - expectedVal) < 1e-6;

        if (isCorrect)
        {
            _score++;
            TxtShortAnswer.Background = CorrectBg;
            TxtScore.Text = $"Điểm: {_score}";
            TxtStatus.Text = "🎉 Chính xác!";
            SoundService.PlayCorrect();
        }
        else
        {
            TxtShortAnswer.Background = WrongBg;
            TxtStatus.Text = $"❌ Sai rồi! Đáp án đúng là: {q.ShortAnswerText}";
            SoundService.PlayWrong();
        }

        await Task.Delay(1500);
        LoadQuestion(_currentIndex + 1);
    }

    private void ShowSummary()
    {
        QuizPlayArea.Visibility = Visibility.Collapsed;
        SummaryArea.Visibility = Visibility.Visible;
        TxtSummary.Text = $"Bạn trả lời đúng {_score} / {_questions.Count} câu!";
        TxtStatus.Text = "Trò chơi kết thúc!";
        SoundService.PlayWin();
    }

    private void BtnReplay_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _score = 0;
        SummaryArea.Visibility = Visibility.Collapsed;
        QuizPlayArea.Visibility = Visibility.Visible;
        LoadQuestion(0);
    }

    private void BtnLobby_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenLobby(GameMode.Quiz);
    }

    private void BtnRoom_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenRoom();
    }
}
