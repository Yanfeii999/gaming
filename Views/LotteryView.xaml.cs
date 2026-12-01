using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MiniGameHub.Models;
using MiniGameHub.Services;

namespace MiniGameHub.Views;

public partial class LotteryView : UserControl
{
    private readonly List<string> _pool;
    private readonly MainWindow _mainWindow;
    private readonly ObservableCollection<string> _history = new();
    private bool _isDrawing;

    public LotteryView(List<string> items, bool allowDuplicate, MainWindow mainWindow)
    {
        InitializeComponent();
        _pool = new List<string>(items);
        _mainWindow = mainWindow;
        ChkRemoveWinner.IsChecked = !allowDuplicate;
        LstHistory.ItemsSource = _history;
        UpdatePoolCount();
    }

    private void UpdatePoolCount()
    {
        TxtPoolCount.Text = $"Còn lại: {_pool.Count} mục";
    }

    private async void BtnDraw_Click(object sender, RoutedEventArgs e)
    {
        if (_isDrawing) return;
        if (_pool.Count == 0)
        {
            MessageBox.Show("Đã bốc hết tất cả các mục trong danh sách!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _isDrawing = true;
        BtnDraw.IsEnabled = false;
        TxtStatus.Text = "Đang đảo danh sách...";

        int steps = 26;
        int delay = 40;
        for (int i = 0; i < steps; i++)
        {
            TxtBall.Text = _pool[Random.Shared.Next(_pool.Count)];
            SoundService.PlayTick();
            await Task.Delay(delay);
            delay += 10;
        }

        string winner = _pool[Random.Shared.Next(_pool.Count)];
        TxtBall.Text = $"🎉 {winner} 🎉";
        TxtStatus.Text = $"Kết quả bốc trúng: {winner}";
        _history.Insert(0, $"Lượt {_history.Count + 1}:  {winner}");
        SoundService.PlayLotteryWin();

        if (ChkRemoveWinner.IsChecked == true)
        {
            _pool.Remove(winner);
            UpdatePoolCount();
        }

        BtnDraw.IsEnabled = true;
        _isDrawing = false;
    }

    private void BtnLobby_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenLobby(GameMode.Lottery);
    }

    private void BtnRoom_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenRoom();
    }
}
