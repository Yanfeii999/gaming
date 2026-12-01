using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MiniGameHub.Models;
using MiniGameHub.Services;

namespace MiniGameHub.Views;

public partial class RandomPickerView : UserControl
{
    private readonly List<string> _items;
    private readonly bool _autoRemove;
    private readonly MainWindow _mainWindow;
    private bool _isSpinning;
    private string? _lastWinner;

    public RandomPickerView(List<string> items, bool autoRemove, MainWindow mainWindow)
    {
        InitializeComponent();
        _items = new List<string>(items);
        _autoRemove = autoRemove;
        _mainWindow = mainWindow;
        UpdateRemaining();
    }

    private void UpdateRemaining()
    {
        TxtRemaining.Text = $"Còn lại: {_items.Count} mục";
    }

    private async void BtnSpin_Click(object sender, RoutedEventArgs e)
    {
        if (_isSpinning) return;
        if (_items.Count == 0)
        {
            MessageBox.Show("Đã hết mục để quay! Hãy quay lại thiết lập để thêm mới.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _isSpinning = true;
        BtnSpin.IsEnabled = false;
        BtnRemoveWinner.IsEnabled = false;
        TxtStatus.Text = "Đang quay...";

        int steps = 24;
        int delay = 45;
        for (int i = 0; i < steps; i++)
        {
            var pick = _items[Random.Shared.Next(_items.Count)];
            TxtDisplay.Text = pick;
            SoundService.PlayTick();
            await Task.Delay(delay);
            delay += 12;
        }

        _lastWinner = _items[Random.Shared.Next(_items.Count)];
        TxtDisplay.Text = $"🎉 {_lastWinner} 🎉";
        TxtStatus.Text = $"Kết quả: {_lastWinner}";
        SoundService.PlayLotteryWin();

        if (_autoRemove && _items.Count > 0)
        {
            _items.Remove(_lastWinner);
            UpdateRemaining();
        }
        else
        {
            BtnRemoveWinner.IsEnabled = _items.Count > 1;
        }

        BtnSpin.IsEnabled = true;
        _isSpinning = false;
    }

    private void BtnRemoveWinner_Click(object sender, RoutedEventArgs e)
    {
        if (_lastWinner != null && _items.Remove(_lastWinner))
        {
            SoundService.PlayClick();
            UpdateRemaining();
            BtnRemoveWinner.IsEnabled = false;
            TxtStatus.Text = $"Đã loại '{_lastWinner}' khỏi danh sách.";
        }
    }

    private void BtnLobby_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenLobby(GameMode.RandomPicker);
    }

    private void BtnRoom_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayClick();
        _mainWindow.OpenRoom();
    }
}
