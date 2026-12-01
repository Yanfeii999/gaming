using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using MiniGameHub.Models;
using MiniGameHub.Services;
using MiniGameHub.Views;

namespace MiniGameHub;

public partial class MainWindow : Window
{
    private GameMode _currentMode = GameMode.Quiz;
    private AppTheme _currentTheme = AppTheme.Default;
    private bool _isUpdatingModeCombo;

    private readonly string[] _characters =
    {
        "🎅 Ông già Noel",
        "🦆 Vịt Vàng",
        "🧙 Pháp sư Tím",
        "🤖 Robot Thông minh"
    };
    private int _charIndex;

    private readonly Dictionary<GameMode, string> _modeInputs = new()
    {
        [GameMode.Quiz] = "",
        [GameMode.RandomPicker] = "",
        [GameMode.DuckRace] = "",
        [GameMode.Lottery] = ""
    };

    private readonly Dictionary<GameMode, string> _customTitles = new()
    {
        [GameMode.Quiz] = "TRẮC NGHIỆM",
        [GameMode.RandomPicker] = "QUAY RANDOM",
        [GameMode.DuckRace] = "ĐUA VỊT",
        [GameMode.Lottery] = "XỔ SỐ"
    };

    private readonly ObservableCollection<QuizQuestion> _parsedQuestions = new();
    private readonly AdvancedOptions _advancedOptions = new();
    private FileSystemWatcher? _quizWatcher;
    private string? _pendingUpdateUrl;

    public MainWindow()
    {
        InitializeComponent();
        LstQuizPreview.ItemsSource = _parsedQuestions;
        DocxQuizParserService.EnsureQuizFolderAndSamples();
        InitQuizWatcher();
        ApplyTheme(AppTheme.Default);
        _ = CheckUpdatesInBackgroundAsync();
    }

    private async System.Threading.Tasks.Task CheckUpdatesInBackgroundAsync()
    {
        var (hasUpdate, latestVersion, downloadUrl) = await UpdateService.CheckForUpdateAsync();
        if (hasUpdate)
        {
            _pendingUpdateUrl = downloadUrl;
            Dispatcher.Invoke(() =>
            {
                TxtUpdateBtn.Text = $"⬆ Cập nhật v{latestVersion}";
                BtnUpdateApp.Visibility = Visibility.Visible;
            });
        }
    }

    private async void BtnUpdateApp_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_pendingUpdateUrl)) return;
        SoundService.PlayClick();
        BtnUpdateApp.IsEnabled = false;
        TxtUpdateBtn.Text = "⏳ Đang tải...";

        bool ok = await UpdateService.DownloadAndApplyUpdateAsync(_pendingUpdateUrl);
        if (ok)
        {
            Application.Current.Shutdown();
        }
        else
        {
            BtnUpdateApp.IsEnabled = true;
            TxtUpdateBtn.Text = "⬆ Thử lại";
            MessageBox.Show("Không thể tải bản cập nhật. Vui lòng kiểm tra kết nối mạng!", "Lỗi cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void InitQuizWatcher()
    {
        try
        {
            _quizWatcher = new FileSystemWatcher(DocxQuizParserService.QuizFolderPath, "*.docx")
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                EnableRaisingEvents = true
            };
            _quizWatcher.Created += OnQuizFolderChanged;
            _quizWatcher.Changed += OnQuizFolderChanged;
            _quizWatcher.Deleted += OnQuizFolderChanged;
            _quizWatcher.Renamed += OnQuizFolderChanged;
        }
        catch
        {
            // Ignore watcher errors
        }
    }

    private void OnQuizFolderChanged(object sender, FileSystemEventArgs e)
    {
        if (Path.GetFileName(e.FullPath).StartsWith("~$")) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (_currentMode == GameMode.Quiz)
            {
                RefreshDocxList();
            }
        });
    }

    private void SelectModeCard_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<GameMode>(tag, out var mode))
        {
            OpenLobby(mode);
        }
    }

    public void OpenRoom()
    {
        GameHost.Content = null;
        GameHost.Visibility = Visibility.Collapsed;
        LobbyView.Visibility = Visibility.Collapsed;
        RoomView.Visibility = Visibility.Visible;
    }

    public void OpenLobby(GameMode mode)
    {
        _currentMode = mode;
        RoomView.Visibility = Visibility.Collapsed;
        GameHost.Visibility = Visibility.Collapsed;
        GameHost.Content = null;
        LobbyView.Visibility = Visibility.Visible;

        _isUpdatingModeCombo = true;
        CboMode.SelectedIndex = (int)mode;
        _isUpdatingModeCombo = false;

        TxtLobbyTitle.Text = _customTitles[mode];
        TxtInput.Text = _modeInputs[mode];

        bool isQuiz = mode == GameMode.Quiz;
        QuizPreviewBorder.Visibility = isQuiz ? Visibility.Visible : Visibility.Collapsed;
        QuizPreviewCol.Width = isQuiz ? new GridLength(330) : new GridLength(0);
        TextInputContainer.Visibility = isQuiz ? Visibility.Collapsed : Visibility.Visible;
        DocxSelectorContainer.Visibility = isQuiz ? Visibility.Visible : Visibility.Collapsed;

        if (isQuiz)
        {
            RefreshDocxList();
        }
        else if (string.IsNullOrWhiteSpace(TxtInput.Text))
        {
            QuickFillCurrentMode();
        }
        else
        {
            RefreshCountAndPreview();
        }

        RefreshSavedPresets();
    }

    private void CboMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingModeCombo) return;
        if (CboMode.SelectedItem is ComboBoxItem item && item.Tag is string tag && Enum.TryParse<GameMode>(tag, out var mode))
        {
            _modeInputs[_currentMode] = TxtInput.Text;
            SoundService.PlayClick();
            OpenLobby(mode);
        }
    }

    private void BtnMcpTop_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        var dlg = new McpConfigDialog { Owner = this };
        dlg.ShowDialog();
    }

    private void BtnToggleTheme_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        ApplyTheme(_currentTheme == AppTheme.Default ? AppTheme.Christmas : AppTheme.Default);
    }

    private void ApplyTheme(AppTheme theme)
    {
        _currentTheme = theme;
        if (theme == AppTheme.Christmas)
        {
            RootBackground.Background = new LinearGradientBrush(
                Color.FromRgb(16, 56, 38),
                Color.FromRgb(110, 20, 32),
                new Point(0, 0), new Point(1, 1));
            TxtThemeBtn.Text = "🎄 Chủ đề: Giáng sinh";
            ThemeBadgeText.Text = "  •  Chủ đề: Giáng sinh";
        }
        else
        {
            RootBackground.Background = new LinearGradientBrush(
                Color.FromRgb(26, 11, 54),
                Color.FromRgb(45, 21, 89),
                new Point(0, 0), new Point(1, 1));
            TxtThemeBtn.Text = "✨ Chủ đề: Mặc định";
            ThemeBadgeText.Text = "  •  Chủ đề: Mặc định";
        }
    }

    private void BtnToggleSound_Click(object sender, RoutedEventArgs e)
    {
        SoundService.IsMuted = !SoundService.IsMuted;
        TxtSoundBtn.Text = SoundService.IsMuted ? "🔇 Âm thanh: Tắt" : "🔊 Âm thanh: Bật";
        if (!SoundService.IsMuted) SoundService.PlayClick();
    }

    private void BtnPrevChar_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _charIndex = (_charIndex - 1 + _characters.Length) % _characters.Length;
        TxtCharacter.Text = _characters[_charIndex];
    }

    private void BtnNextChar_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _charIndex = (_charIndex + 1) % _characters.Length;
        TxtCharacter.Text = _characters[_charIndex];
    }

    private void BtnRenameTitle_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        var dialog = new InputDialog("Đổi tên chế độ", "Nhập tiêu đề mới:", _customTitles[_currentMode])
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResponseText))
        {
            _customTitles[_currentMode] = dialog.ResponseText.Trim().ToUpperInvariant();
            TxtLobbyTitle.Text = _customTitles[_currentMode];
        }
    }

    private void BtnTabList_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        TabListContent.Visibility = Visibility.Visible;
        TabSavedContent.Visibility = Visibility.Collapsed;
    }

    private void BtnTabSaved_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        TabListContent.Visibility = Visibility.Collapsed;
        TabSavedContent.Visibility = Visibility.Visible;
        RefreshSavedPresets();
    }

    private void RefreshSavedPresets()
    {
        LstSavedPresets.ItemsSource = StorageService.LoadPresets(_currentMode);
    }

    private void BtnSavePreset_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        var name = string.IsNullOrWhiteSpace(TxtPresetName.Text) ? $"Danh sách {DateTime.Now:HH:mm}" : TxtPresetName.Text.Trim();
        var preset = new SavedListPreset
        {
            Name = name,
            Mode = _currentMode,
            RawContent = TxtInput.Text,
            SavedAt = DateTime.Now
        };
        if (StorageService.SavePreset(preset))
        {
            RefreshSavedPresets();
            MessageBox.Show("Đã lưu danh sách thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show("Không thể lưu danh sách.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BtnLoadPreset_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button btn && btn.Tag is SavedListPreset preset)
        {
            TxtInput.Text = preset.RawContent;
            TabListContent.Visibility = Visibility.Visible;
            TabSavedContent.Visibility = Visibility.Collapsed;
        }
    }

    private void BtnDeletePreset_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button btn && btn.Tag is SavedListPreset preset)
        {
            StorageService.DeletePreset(preset.Id);
            RefreshSavedPresets();
        }
    }

    private void TxtInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        _modeInputs[_currentMode] = TxtInput.Text;
        RefreshCountAndPreview();
    }

    private void RefreshCountAndPreview()
    {
        if (_currentMode == GameMode.Quiz)
        {
            var parsed = QuizParser.Parse(TxtInput.Text);
            _parsedQuestions.Clear();
            foreach (var q in parsed)
                _parsedQuestions.Add(q);

            TxtContinue.Text = $"TIẾP TỤC {_parsedQuestions.Count}";
        }
        else
        {
            var lines = GetNonEmptyLines();
            TxtContinue.Text = $"TIẾP TỤC {lines.Count}";
        }
    }

    private List<string> GetNonEmptyLines()
    {
        return TxtInput.Text
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();
    }

    private void QuizCorrectBtn_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        if (sender is Button btn && btn.DataContext is QuizQuestion q && int.TryParse(btn.Tag?.ToString(), out int idx))
        {
            q.CorrectIndex = idx;
        }
    }

    private void BtnClearInput_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        TxtInput.Clear();
    }

    private void BtnAddSampleLine_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        if (_currentMode == GameMode.Quiz)
        {
            TxtInput.AppendText("\n\nCâu hỏi mới?\nA. Lựa chọn 1 *\nB. Lựa chọn 2\nC. Lựa chọn 3\nD. Lựa chọn 4");
        }
        else if (_currentMode == GameMode.DuckRace)
        {
            TxtInput.AppendText($"\nVịt {GetNonEmptyLines().Count + 1}");
        }
        else if (_currentMode == GameMode.Lottery)
        {
            TxtInput.AppendText($"\n{Random.Shared.Next(10, 99):D2}");
        }
        else
        {
            TxtInput.AppendText($"\nMục {GetNonEmptyLines().Count + 1}");
        }
    }

    private void BtnRemoveLastLine_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        var lines = TxtInput.Text.Replace("\r\n", "\n").Split('\n').ToList();
        if (lines.Count > 0)
        {
            lines.RemoveAt(lines.Count - 1);
            TxtInput.Text = string.Join("\n", lines);
        }
    }

    private void BtnResetInput_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        QuickFillCurrentMode();
    }

    private void BtnQuickFill_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        QuickFillCurrentMode();
    }

    private void QuickFillCurrentMode()
    {
        if (_currentMode == GameMode.Quiz)
        {
            DocxQuizParserService.EnsureQuizFolderAndSamples(overwriteSamples: true);
            RefreshDocxList();
            return;
        }

        TxtInput.Text = _currentMode switch
        {
            GameMode.RandomPicker =>
                "Nguyễn Văn A\nTrần Thị B\nLê Văn C\nPhạm Thị D\nHoàng Văn E",
            GameMode.DuckRace =>
                "Waddles\nBandit\nPuddle\nNugget",
            GameMode.Lottery =>
                "Giải Đặc Biệt: iPhone 16\nTai nghe Bluetooth\nVoucher 500K\nBàn phím cơ\nChuột Gaming\nLy giữ nhiệt",
            _ => ""
        };
    }

    private bool _isRefreshingDocx;
    private string? _externalAbcdPath;
    private string? _externalTfPath;
    private string? _externalSaPath;

    private void RefreshDocxList()
    {
        _isRefreshingDocx = true;
        try
        {
            var abcdFiles = DocxQuizParserService.GetDocxFiles(QuizQuestionType.Abcd);
            CboAbcdFiles.ItemsSource = abcdFiles;
            if (abcdFiles.Count > 0 && CboAbcdFiles.SelectedIndex < 0) CboAbcdFiles.SelectedIndex = 0;

            var tfFiles = DocxQuizParserService.GetDocxFiles(QuizQuestionType.TrueFalse);
            CboTrueFalseFiles.ItemsSource = tfFiles;
            if (tfFiles.Count > 0 && CboTrueFalseFiles.SelectedIndex < 0) CboTrueFalseFiles.SelectedIndex = 0;

            var saFiles = DocxQuizParserService.GetDocxFiles(QuizQuestionType.ShortAnswer);
            CboShortAnswerFiles.ItemsSource = saFiles;
            if (saFiles.Count > 0 && CboShortAnswerFiles.SelectedIndex < 0) CboShortAnswerFiles.SelectedIndex = 0;
        }
        finally
        {
            _isRefreshingDocx = false;
        }

        RebuildCombinedQuizQuestions();
    }

    private void QuizTypeFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelAbcdSelector == null) return;
        PanelAbcdSelector.Visibility = ChkAbcd.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelTrueFalseSelector.Visibility = ChkTrueFalse.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelShortAnswerSelector.Visibility = ChkShortAnswer.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RebuildCombinedQuizQuestions();
    }

    private void QuizFileSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isRefreshingDocx) return;
        if (sender == CboAbcdFiles) _externalAbcdPath = null;
        if (sender == CboTrueFalseFiles) _externalTfPath = null;
        if (sender == CboShortAnswerFiles) _externalSaPath = null;
        RebuildCombinedQuizQuestions();
    }

    private void RebuildCombinedQuizQuestions()
    {
        if (_currentMode != GameMode.Quiz) return;
        _parsedQuestions.Clear();

        try
        {
            if (ChkAbcd.IsChecked == true)
            {
                string? path = _externalAbcdPath ?? (CboAbcdFiles.SelectedItem as FileInfo)?.FullName;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    foreach (var q in DocxQuizParserService.ParseAbcdDocx(path))
                        _parsedQuestions.Add(q);
                }
            }

            if (ChkTrueFalse.IsChecked == true)
            {
                string? path = _externalTfPath ?? (CboTrueFalseFiles.SelectedItem as FileInfo)?.FullName;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    foreach (var q in DocxQuizParserService.ParseTrueFalseDocx(path))
                        _parsedQuestions.Add(q);
                }
            }

            if (ChkShortAnswer.IsChecked == true)
            {
                string? path = _externalSaPath ?? (CboShortAnswerFiles.SelectedItem as FileInfo)?.FullName;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    var warnings = new List<string>();
                    foreach (var q in DocxQuizParserService.ParseShortAnswerDocx(path, warnings))
                        _parsedQuestions.Add(q);

                    if (warnings.Count > 0)
                    {
                        MessageBox.Show(
                            "Một số câu Trả lời ngắn chưa nhận được đáp án số:\n\n" + string.Join("\n", warnings.Take(5)),
                            "Cảnh báo định dạng file .docx",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi đọc file Word:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        TxtContinue.Text = $"TIẾP TỤC {_parsedQuestions.Count}";
    }

    private void BtnOpenQuizFolder_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        DocxQuizParserService.EnsureQuizFolderAndSamples();
        Process.Start(new ProcessStartInfo
        {
            FileName = DocxQuizParserService.QuizFolderPath,
            UseShellExecute = true
        });
    }

    private void BtnRefreshDocx_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        RefreshDocxList();
    }

    private void BtnCopyMcpConfig_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        Clipboard.SetText(McpServerService.GetMcpConfigJson());
        MessageBox.Show(
            "Đã copy cấu hình MCP vào Clipboard!\nBạn có thể dán trực tiếp vào Antigravity, Claude Desktop hoặc Cursor.",
            "Copy cấu hình MCP",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void BtnBrowseAbcd_Click(object sender, RoutedEventArgs e)
    {
        if (PickExternalDocx("Chọn file đề Trắc nghiệm ABCD (.docx)", out var path))
        {
            _externalAbcdPath = path;
            RebuildCombinedQuizQuestions();
        }
    }

    private void BtnBrowseTrueFalse_Click(object sender, RoutedEventArgs e)
    {
        if (PickExternalDocx("Chọn file đề Đúng / Sai (.docx)", out var path))
        {
            _externalTfPath = path;
            RebuildCombinedQuizQuestions();
        }
    }

    private void BtnBrowseShortAnswer_Click(object sender, RoutedEventArgs e)
    {
        if (PickExternalDocx("Chọn file đề Trả lời ngắn (.docx)", out var path))
        {
            _externalSaPath = path;
            RebuildCombinedQuizQuestions();
        }
    }

    private static bool PickExternalDocx(string title, out string path)
    {
        SoundService.PlayClick();
        var dlg = new OpenFileDialog { Filter = "Word Document (*.docx)|*.docx", Title = title };
        if (dlg.ShowDialog() == true)
        {
            path = dlg.FileName;
            return true;
        }
        path = string.Empty;
        return false;
    }

    private void BtnAdvanced_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        var dlg = new AdvancedOptionsDialog(_currentMode, _advancedOptions) { Owner = this };
        dlg.ShowDialog();
    }

    private void BtnBackToRoom_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        OpenRoom();
    }

    private void BtnContinue_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();

        switch (_currentMode)
        {
            case GameMode.Quiz:
                if (_parsedQuestions.Count == 0)
                {
                    MessageBox.Show("Vui lòng nhập ít nhất 1 câu hỏi hợp lệ!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var quizList = _parsedQuestions
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();

                LaunchGameView(new QuizView(quizList, _advancedOptions.ShuffleOptions, this));
                break;

            case GameMode.RandomPicker:
                var items = GetNonEmptyLines();
                if (items.Count < 2)
                {
                    MessageBox.Show("Vui lòng nhập ít nhất 2 mục để quay!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                LaunchGameView(new RandomPickerView(items, _advancedOptions.RemoveWinnerAfterPick, this));
                break;

            case GameMode.DuckRace:
                var ducks = GetNonEmptyLines();
                if (ducks.Count < 2)
                {
                    MessageBox.Show("Vui lòng nhập ít nhất 2 chú vịt để đua!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                LaunchGameView(new DuckRaceView(ducks, _advancedOptions.RaceDurationSeconds, _currentTheme, this));
                break;

            case GameMode.Lottery:
                var tickets = GetNonEmptyLines();
                if (tickets.Count < 2)
                {
                    MessageBox.Show("Vui lòng nhập ít nhất 2 số/mã vé!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                LaunchGameView(new LotteryView(tickets, _advancedOptions.AllowDuplicateLottery, this));
                break;
        }
    }

    private void LaunchGameView(UserControl view)
    {
        LobbyView.Visibility = Visibility.Collapsed;
        RoomView.Visibility = Visibility.Collapsed;
        GameHost.Content = view;
        GameHost.Visibility = Visibility.Visible;
    }
}
