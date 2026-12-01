using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MiniGameHub.Models;

public enum QuizQuestionType
{
    Abcd,
    TrueFalse,
    ShortAnswer
}

public class QuizQuestion : INotifyPropertyChanged
{
    private string _questionText = string.Empty;
    private int _correctIndex;

    public QuizQuestionType QuestionType { get; set; } = QuizQuestionType.Abcd;

    public string QuestionText
    {
        get => _questionText;
        set { _questionText = value; OnPropertyChanged(); }
    }

    public List<string> Options { get; set; } = new() { "", "", "", "" };

    /// <summary>
    /// For ABCD: 0 = A, 1 = B, 2 = C, 3 = D
    /// </summary>
    public int CorrectIndex
    {
        get => _correctIndex;
        set
        {
            _correctIndex = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CorrectLetter));
        }
    }

    /// <summary>
    /// For TrueFalse: 4 booleans corresponding to a, b, c, d (true = Đúng, false = Sai)
    /// </summary>
    public bool[] TrueFalseAnswers { get; set; } = new bool[4];

    /// <summary>
    /// For ShortAnswer: numeric answer string
    /// </summary>
    public string ShortAnswerText { get; set; } = string.Empty;

    public string CorrectLetter => QuestionType switch
    {
        QuizQuestionType.Abcd => CorrectIndex switch
        {
            0 => "A",
            1 => "B",
            2 => "C",
            3 => "D",
            _ => "A"
        },
        QuizQuestionType.TrueFalse =>
            $"{(TrueFalseAnswers[0] ? "Đ" : "S")}-{(TrueFalseAnswers[1] ? "Đ" : "S")}-{(TrueFalseAnswers[2] ? "Đ" : "S")}-{(TrueFalseAnswers[3] ? "Đ" : "S")}",
        QuizQuestionType.ShortAnswer => ShortAnswerText,
        _ => ""
    };

    public string TypeBadge => QuestionType switch
    {
        QuizQuestionType.Abcd => "[ABCD]",
        QuizQuestionType.TrueFalse => "[Đ/S]",
        QuizQuestionType.ShortAnswer => "[Số]",
        _ => ""
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
