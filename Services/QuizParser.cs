using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MiniGameHub.Models;

namespace MiniGameHub.Services;

public static class QuizParser
{
    private static readonly Regex OptionLineRegex = new(
        @"^\s*([A-Da-d])\s*[\.\)\:]\s*(.+)$",
        RegexOptions.Compiled);

    private static readonly Regex InlineAnswerRegex = new(
        @"^\s*(?:Đáp\s*án|Dap\s*an|Answer|ĐA|DA)\s*[:\-]?\s*([A-Da-d])\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex QuestionPrefixRegex = new(
        @"^\s*(?:Câu\s*\d+\s*[:\.\)]?\s*|Question\s*\d+\s*[:\.\)]?\s*|\d+\s*[\.\)]\s*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<QuizQuestion> Parse(string rawText)
    {
        var result = new List<QuizQuestion>();
        if (string.IsNullOrWhiteSpace(rawText))
            return result;

        var lines = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

        QuizQuestion? current = null;
        var questionLines = new List<string>();
        var options = new string[4];
        var hasOption = new bool[4];
        int? explicitCorrect = null;

        void FlushCurrent()
        {
            if (questionLines.Count == 0 && !hasOption.Any(x => x))
                return;

            var qText = string.Join(" ", questionLines).Trim();
            qText = QuestionPrefixRegex.Replace(qText, "").Trim();

            if (string.IsNullOrWhiteSpace(qText) && !hasOption.Any(x => x))
                return;

            var q = new QuizQuestion
            {
                QuestionText = string.IsNullOrWhiteSpace(qText) ? "Câu hỏi trắc nghiệm" : qText,
                Options = new List<string>
                {
                    string.IsNullOrWhiteSpace(options[0]) ? "Đáp án A" : options[0],
                    string.IsNullOrWhiteSpace(options[1]) ? "Đáp án B" : options[1],
                    string.IsNullOrWhiteSpace(options[2]) ? "Đáp án C" : options[2],
                    string.IsNullOrWhiteSpace(options[3]) ? "Đáp án D" : options[3],
                },
                CorrectIndex = explicitCorrect ?? 0
            };
            result.Add(q);

            questionLines.Clear();
            Array.Clear(options, 0, 4);
            Array.Clear(hasOption, 0, 4);
            explicitCorrect = null;
            current = null;
        }

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                if (hasOption.Any(x => x))
                {
                    FlushCurrent();
                }
                continue;
            }

            var ansMatch = InlineAnswerRegex.Match(line);
            if (ansMatch.Success)
            {
                explicitCorrect = char.ToUpperInvariant(ansMatch.Groups[1].Value[0]) - 'A';
                continue;
            }

            var optMatch = OptionLineRegex.Match(line);
            if (optMatch.Success)
            {
                int idx = char.ToUpperInvariant(optMatch.Groups[1].Value[0]) - 'A';
                string optText = optMatch.Groups[2].Value.Trim();

                if (idx == 0 && hasOption[0] && (hasOption[1] || hasOption[2] || hasOption[3]))
                {
                    FlushCurrent();
                }

                if (IsMarkedCorrect(ref optText))
                {
                    explicitCorrect = idx;
                }

                options[idx] = optText;
                hasOption[idx] = true;
                current ??= new QuizQuestion();
            }
            else
            {
                if (hasOption.Any(x => x))
                {
                    FlushCurrent();
                }
                questionLines.Add(line);
            }
        }

        FlushCurrent();
        return result;
    }

    private static bool IsMarkedCorrect(ref string text)
    {
        bool marked = false;

        if (text.StartsWith("*"))
        {
            marked = true;
            text = text.TrimStart('*').Trim();
        }
        if (text.EndsWith("*"))
        {
            marked = true;
            text = text.TrimEnd('*').Trim();
        }

        string[] markers = { "(Đúng)", "(đúng)", "(Right)", "[x]", "[X]", "(x)", "(X)" };
        foreach (var m in markers)
        {
            if (text.Contains(m, StringComparison.OrdinalIgnoreCase))
            {
                marked = true;
                text = text.Replace(m, "", StringComparison.OrdinalIgnoreCase).Trim();
            }
        }

        return marked;
    }
}
