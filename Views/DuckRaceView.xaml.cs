using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using MiniGameHub.Models;
using MiniGameHub.Services;

namespace MiniGameHub.Views;

public partial class DuckRaceView : UserControl
{
    private readonly List<string> _duckNames;
    private int _durationSeconds;
    private readonly AppTheme _theme;
    private readonly MainWindow _mainWindow;
    private bool _isWebViewReady;
    private bool _isRacing;
    private bool _isPaused;

    public DuckRaceView(List<string> duckNames, int durationSeconds, AppTheme theme, MainWindow mainWindow)
    {
        InitializeComponent();
        _duckNames = new List<string>(duckNames);
        _durationSeconds = Math.Max(5, durationSeconds);
        _theme = theme;
        _mainWindow = mainWindow;
        TxtCustomMinutes.Text = (_durationSeconds / 60.0).ToString("0.#");
        UpdateCountdownText(_durationSeconds);
        Loaded += DuckRaceView_Loaded;
    }

    private async void DuckRaceView_Loaded(object sender, RoutedEventArgs e)
    {
        Focus();
        if (_isWebViewReady) return;

        try
        {
            string userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MiniGameHub", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await RaceWebView.EnsureCoreWebView2Async(env);

            RaceWebView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
            RaceWebView.NavigationCompleted += (_, _) =>
            {
                _isWebViewReady = true;
                SyncRaceToWeb();
            };

            RaceWebView.NavigateToString(DuckRace3DHtml.GetHtml());
        }
        catch (Exception ex)
        {
            TxtLiveRanking.Text = $"Lỗi WebView2: {ex.Message}";
        }
    }

    private async void SyncRaceToWeb()
    {
        if (!_isWebViewReady) return;
        string namesJson = JsonSerializer.Serialize(_duckNames);
        string isChristmas = _theme == AppTheme.Christmas ? "true" : "false";
        await RaceWebView.ExecuteScriptAsync($"window.initRace({namesJson}, {_durationSeconds}, {isChristmas});");
        TxtLiveRanking.Text = string.Join("  •  ", _duckNames.Select((n, i) => $"#{i + 1} {n}"));
    }

    private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var msg = JsonNode.Parse(e.TryGetWebMessageAsString())?.AsObject();
            if (msg == null) return;

            string? type = msg["type"]?.GetValue<string>();
            if (type == "tick")
            {
                double rem = msg["remaining"]?.GetValue<double>() ?? 0;
                string ranking = msg["ranking"]?.GetValue<string>() ?? "";
                UpdateCountdownText(rem);
                TxtLiveRanking.Text = ranking;
            }
            else if (type == "quack")
            {
                SoundService.PlayDuckQuack();
            }
            else if (type == "finish")
            {
                string winner = msg["winner"]?.GetValue<string>() ?? "";
                _isRacing = false;
                _isPaused = false;
                BtnStartRace.IsEnabled = true;
                BtnStartRace.Content = "🏁 BẮT ĐẦU ĐUA";
                BtnPauseResume.IsEnabled = false;
                BtnPauseResume.Content = "⏸ Tạm dừng";
                SoundService.PlayWin();
                ShowWinnerPopup(winner);
            }
        }
        catch
        {
            // Ignore malformed messages
        }
    }

    private void ShowWinnerPopup(string winner)
    {
        var dlg = new Window
        {
            Title = "Kết quả Đua Vịt",
            Width = 400,
            Height = 230,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = _mainWindow,
            ResizeMode = ResizeMode.NoResize,
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 16, 66))
        };

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "🏆 VỊT VỀ NHẤT!",
            FontSize = 24,
            FontWeight = FontWeights.ExtraBold,
            Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 209, 59)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        panel.Children.Add(new TextBlock
        {
            Text = winner,
            FontSize = 30,
            FontWeight = FontWeights.Bold,
            Foreground = System.Windows.Media.Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 18)
        });

        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        var btnReplay = new Button { Content = "🔄 Đua lại", Width = 120, Height = 36, Margin = new Thickness(0, 0, 10, 0) };
        btnReplay.Click += (_, _) => { dlg.Close(); BtnResetRace_Click(this, new RoutedEventArgs()); };
        var btnClose = new Button { Content = "Đóng", Width = 100, Height = 36, IsDefault = true };
        btnClose.Click += (_, _) => dlg.Close();
        btnRow.Children.Add(btnReplay);
        btnRow.Children.Add(btnClose);

        panel.Children.Add(btnRow);
        dlg.Content = panel;
        dlg.ShowDialog();
    }

    private void UpdateCountdownText(double remainingSeconds)
    {
        int totalSec = Math.Max(0, (int)Math.Ceiling(remainingSeconds));
        var ts = TimeSpan.FromSeconds(totalSec);
        TxtCountdown.Text = ts.TotalHours >= 1
            ? $"⏳ Còn lại: {(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"⏳ Còn lại: {ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private void UserControl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            BtnStartRace_Click(sender, e);
    }

    private async void BtnPresetDuration_Click(object sender, RoutedEventArgs e)
    {
        if (_isRacing) return;
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int secs))
        {
            SoundService.PlayClick();
            _durationSeconds = secs;
            TxtCustomMinutes.Text = (secs / 60.0).ToString("0.#");
            UpdateCountdownText(_durationSeconds);
            if (_isWebViewReady)
                await RaceWebView.ExecuteScriptAsync($"window.setDuration({_durationSeconds});");
        }
    }

    private async void BtnApplyCustomMinutes_Click(object sender, RoutedEventArgs e)
    {
        if (_isRacing) return;
        if (double.TryParse(TxtCustomMinutes.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double mins) && mins > 0)
        {
            SoundService.PlayClick();
            _durationSeconds = Math.Max(5, (int)(mins * 60));
            UpdateCountdownText(_durationSeconds);
            if (_isWebViewReady)
                await RaceWebView.ExecuteScriptAsync($"window.setDuration({_durationSeconds});");
        }
        else
        {
            MessageBox.Show("Vui lòng nhập số phút hợp lệ (ví dụ: 10, 15, 0.5)!", "Sai định dạng", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void BtnStartRace_Click(object sender, RoutedEventArgs e)
    {
        if (_isRacing || !_isWebViewReady) return;
        SoundService.PlayDuckQuack();
        _isRacing = true;
        _isPaused = false;
        BtnStartRace.IsEnabled = false;
        BtnStartRace.Content = "🏃 ĐANG ĐUA...";
        BtnPauseResume.IsEnabled = true;
        BtnPauseResume.Content = "⏸ Tạm dừng";
        await RaceWebView.ExecuteScriptAsync("window.startRace();");
    }

    private async void BtnPauseResume_Click(object sender, RoutedEventArgs e)
    {
        if (!_isRacing || !_isWebViewReady) return;
        SoundService.PlayClick();
        if (_isPaused)
        {
            _isPaused = false;
            BtnPauseResume.Content = "⏸ Tạm dừng";
            await RaceWebView.ExecuteScriptAsync("window.resumeRace();");
        }
        else
        {
            _isPaused = true;
            BtnPauseResume.Content = "▶ Tiếp tục";
            await RaceWebView.ExecuteScriptAsync("window.pauseRace();");
        }
    }

    private void BtnShuffle_Click(object sender, RoutedEventArgs e)
    {
        if (_isRacing) return;
        SoundService.PlayClick();
        var shuffled = _duckNames.OrderBy(_ => Random.Shared.Next()).ToList();
        _duckNames.Clear();
        _duckNames.AddRange(shuffled);
        SyncRaceToWeb();
    }

    private async void BtnResetRace_Click(object sender, RoutedEventArgs e)
    {
        _isRacing = false;
        _isPaused = false;
        BtnStartRace.IsEnabled = true;
        BtnStartRace.Content = "🏁 BẮT ĐẦU ĐUA";
        BtnPauseResume.IsEnabled = false;
        BtnPauseResume.Content = "⏸ Tạm dừng";
        UpdateCountdownText(_durationSeconds);
        SoundService.PlayClick();
        if (_isWebViewReady)
            await RaceWebView.ExecuteScriptAsync("window.resetRace();");
    }

    private void BtnLobby_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenLobby(GameMode.DuckRace);
    }

    private void BtnRoom_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenRoom();
    }
}
