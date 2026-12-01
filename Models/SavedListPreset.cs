using System;

namespace MiniGameHub.Models;

public class SavedListPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public GameMode Mode { get; set; }
    public string RawContent { get; set; } = string.Empty;
    public DateTime SavedAt { get; set; } = DateTime.Now;
}

public class AdvancedOptions
{
    // Quiz
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }

    // Random Picker
    public bool RemoveWinnerAfterPick { get; set; }

    // Duck Race
    public int RaceDurationSeconds { get; set; } = 8;

    // Lottery
    public bool AllowDuplicateLottery { get; set; }
}
