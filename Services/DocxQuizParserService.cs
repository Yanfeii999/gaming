using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MiniGameHub.Models;
using M = DocumentFormat.OpenXml.Math;

namespace MiniGameHub.Services;

public static class DocxQuizParserService
{
    public static string QuizFolderPath => Path.Combine(AppContext.BaseDirectory, "DeTracNghiem");
    public static string AbcdFolderPath => Path.Combine(QuizFolderPath, "ABCD");
    public static string TrueFalseFolderPath => Path.Combine(QuizFolderPath, "DungSai");
    public static string ShortAnswerFolderPath => Path.Combine(QuizFolderPath, "TraLoiNgan");

    private static readonly Regex OptionTokenRegex = new(
        @"(?<=^|\s|\t)([A-Da-d])\s*[\.\)\:]\s*",
        RegexOptions.Compiled);

    private static readonly Regex ShortAnswerInlineRegex = new(
        @"(?:^|\s)(?:Đáp\s*án|Dap\s*an|Trả\s*lời|Tra\s*loi|ĐS|DS|KQ|ĐA|DA|Answer)\s*[:\-]?\s*([\-+]?\d+(?:[.,]\d+)?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex QuestionPrefixRegex = new(
        @"^\s*(?:Câu\s*\d+\s*[:\.\)]?\s*|Question\s*\d+\s*[:\.\)]?\s*|\d+\s*[\.\)]\s*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SectionHeaderRegex = new(
        @"^\s*(?:PHẦN|PHAN|PART|CHƯƠNG|CHUONG)\s+[IVX\d]+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static void EnsureQuizFolderAndSamples(bool overwriteSamples = false)
    {
        try
        {
            Directory.CreateDirectory(AbcdFolderPath);
            Directory.CreateDirectory(TrueFalseFolderPath);
            Directory.CreateDirectory(ShortAnswerFolderPath);

            string abcdSample = Path.Combine(AbcdFolderPath, "Mau_TracNghiem_ABCD.docx");
            if (overwriteSamples || !File.Exists(abcdSample))
                CreateSampleAbcdDocx(abcdSample);

            string tfSample = Path.Combine(TrueFalseFolderPath, "Mau_DungSai.docx");
            if (overwriteSamples || !File.Exists(tfSample))
                CreateSampleTrueFalseDocx(tfSample);

            string saSample = Path.Combine(ShortAnswerFolderPath, "Mau_TraLoiNgan.docx");
            if (overwriteSamples || !File.Exists(saSample))
                CreateSampleShortAnswerDocx(saSample);
        }
        catch
        {
            // Ignore IO errors
        }
    }

    public static List<FileInfo> GetDocxFiles(QuizQuestionType type)
    {
        try
        {
            EnsureQuizFolderAndSamples();
            string folder = type switch
            {
                QuizQuestionType.Abcd => AbcdFolderPath,
                QuizQuestionType.TrueFalse => TrueFalseFolderPath,
                QuizQuestionType.ShortAnswer => ShortAnswerFolderPath,
                _ => QuizFolderPath
            };

            return Directory.GetFiles(folder, "*.docx")
                .Where(f => !Path.GetFileName(f).StartsWith("~$"))
                .OrderBy(f => f)
                .Select(f => new FileInfo(f))
                .ToList();
        }
        catch
        {
            return new List<FileInfo>();
        }
    }

    public static void CreateSampleAbcdDocx(string filePath)
    {
        using var doc = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        void AddPara(params (string text, string? hexColor, bool bold)[] runs)
        {
            var p = new Paragraph();
            foreach (var (text, hexColor, bold) in runs)
            {
                var rPr = new RunProperties();
                if (bold) rPr.Append(new Bold());
                if (!string.IsNullOrEmpty(hexColor)) rPr.Append(new Color { Val = hexColor });
                p.Append(new Run(rPr, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
            }
            body.Append(p);
        }

        AddPara(("Câu 1: Thủ đô của Việt Nam là thành phố nào?", null, true));
        AddPara(("A. TP. Hồ Chí Minh   ", null, false), ("B. Hà Nội   ", "16A34A", true), ("C. Đà Nẵng   ", null, false), ("D. Hải Phòng", null, false));
        AddPara(("", null, false));
        AddPara(("Câu 2: Hành tinh nào gần Mặt Trời nhất?", null, true));
        AddPara(("A. Sao Thủy", "16A34A", true));
        AddPara(("B. Sao Kim", null, false));
        AddPara(("C. Trái Đất", null, false));
        AddPara(("D. Sao Hỏa", null, false));

        mainPart.Document.Save();
    }

    public static void CreateSampleTrueFalseDocx(string filePath)
    {
        using var doc = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        void AddPara(string text, string? hexColor = null, bool bold = false)
        {
            var rPr = new RunProperties();
            if (bold) rPr.Append(new Bold());
            if (!string.IsNullOrEmpty(hexColor)) rPr.Append(new Color { Val = hexColor });
            body.Append(new Paragraph(new Run(rPr, new Text(text))));
        }

        AddPara("Câu 1: Xét tính đúng/sai của các phát biểu sau về Việt Nam:", bold: true);
        AddPara("a. Việt Nam nằm ở khu vực Đông Nam Á.", "16A34A", true);
        AddPara("b. Sông Mê Kông chảy qua miền Bắc Việt Nam.");
        AddPara("c. Đỉnh Fansipan là đỉnh núi cao nhất Việt Nam.", "16A34A", true);
        AddPara("d. Việt Nam có 100 tỉnh thành trực thuộc trung ương.");
        AddPara("");
        AddPara("Câu 2: Xét các phép toán sau:", bold: true);
        AddPara("a. 2 + 2 = 4", "16A34A", true);
        AddPara("b. 5 x 5 = 30");
        AddPara("c. 10 - 3 = 7", "16A34A", true);
        AddPara("d. 9 : 3 = 3", "16A34A", true);

        mainPart.Document.Save();
    }

    public static void CreateSampleShortAnswerDocx(string filePath)
    {
        using var doc = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        void AddPara(string text, string? hexColor = null, bool bold = false)
        {
            var rPr = new RunProperties();
            if (bold) rPr.Append(new Bold());
            if (!string.IsNullOrEmpty(hexColor)) rPr.Append(new Color { Val = hexColor });
            body.Append(new Paragraph(new Run(rPr, new Text(text))));
        }

        AddPara("Câu 1: Kết quả của phép tính 15 x 4 + 10 là bao nhiêu?", bold: true);
        AddPara("Đáp án: 70", "16A34A", true);
        AddPara("");
        AddPara("Câu 2: Giá trị của x biết 2x - 5 = 0 (nhập số thập phân):", bold: true);
        AddPara("Đáp án: 2.5", "16A34A", true);

        mainPart.Document.Save();
    }

    public static List<QuizQuestion> ParseAbcdDocx(string filePath)
    {
        var result = new List<QuizQuestion>();
        if (!File.Exists(filePath)) return result;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var doc = WordprocessingDocument.Open(fs, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body == null) return result;

        var questionLines = new List<string>();
        var options = new string[4];
        var hasOption = new bool[4];
        int? detectedCorrect = null;

        void Flush()
        {
            if (!hasOption.Any(x => x)) { questionLines.Clear(); return; }
            var qText = QuestionPrefixRegex.Replace(string.Join(" ", questionLines).Trim(), "").Trim();
            result.Add(new QuizQuestion
            {
                QuestionType = QuizQuestionType.Abcd,
                QuestionText = string.IsNullOrWhiteSpace(qText) ? "Câu hỏi trắc nghiệm" : qText,
                Options = new List<string> { options[0] ?? "", options[1] ?? "", options[2] ?? "", options[3] ?? "" },
                CorrectIndex = detectedCorrect ?? 0
            });
            questionLines.Clear();
            Array.Clear(options, 0, 4);
            Array.Clear(hasOption, 0, 4);
            detectedCorrect = null;
        }

        foreach (var para in body.Elements<Paragraph>())
        {
            var (fullText, greenRanges) = ExtractParagraphWithGreenRanges(para);
            string trimmed = fullText.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) { if (hasOption.Any(x => x)) Flush(); continue; }
            if (!hasOption.Any(x => x) && SectionHeaderRegex.IsMatch(trimmed) && !OptionTokenRegex.IsMatch(trimmed)) continue;

            var matches = OptionTokenRegex.Matches(fullText);
            if (matches.Count > 0)
            {
                if (matches[0].Index > 0)
                {
                    string prefix = fullText.Substring(0, matches[0].Index).Trim();
                    if (!string.IsNullOrWhiteSpace(prefix))
                    {
                        if (hasOption.Any(x => x)) Flush();
                        questionLines.Add(prefix);
                    }
                }

                for (int m = 0; m < matches.Count; m++)
                {
                    var match = matches[m];
                    int optIdx = char.ToUpperInvariant(match.Groups[1].Value[0]) - 'A';
                    int contentStart = match.Index + match.Length;
                    int contentEnd = (m + 1 < matches.Count) ? matches[m + 1].Index : fullText.Length;

                    if (optIdx == 0 && hasOption[0] && (hasOption[1] || hasOption[2] || hasOption[3])) Flush();

                    options[optIdx] = fullText.Substring(contentStart, contentEnd - contentStart).Trim();
                    hasOption[optIdx] = true;
                    if (HasGreenOverlap(greenRanges, match.Index, contentEnd)) detectedCorrect = optIdx;
                }
            }
            else
            {
                if (hasOption.Any(x => x)) Flush();
                questionLines.Add(trimmed);
            }
        }

        Flush();
        return result;
    }

    public static List<QuizQuestion> ParseTrueFalseDocx(string filePath)
    {
        var result = new List<QuizQuestion>();
        if (!File.Exists(filePath)) return result;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var doc = WordprocessingDocument.Open(fs, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body == null) return result;

        var questionLines = new List<string>();
        var options = new string[4];
        var hasOption = new bool[4];
        var tfAnswers = new bool[4];

        void Flush()
        {
            if (!hasOption.Any(x => x)) { questionLines.Clear(); return; }
            var qText = QuestionPrefixRegex.Replace(string.Join(" ", questionLines).Trim(), "").Trim();
            result.Add(new QuizQuestion
            {
                QuestionType = QuizQuestionType.TrueFalse,
                QuestionText = string.IsNullOrWhiteSpace(qText) ? "Câu hỏi Đúng / Sai" : qText,
                Options = new List<string> { options[0] ?? "", options[1] ?? "", options[2] ?? "", options[3] ?? "" },
                TrueFalseAnswers = (bool[])tfAnswers.Clone()
            });
            questionLines.Clear();
            Array.Clear(options, 0, 4);
            Array.Clear(hasOption, 0, 4);
            Array.Clear(tfAnswers, 0, 4);
        }

        foreach (var para in body.Elements<Paragraph>())
        {
            var (fullText, greenRanges) = ExtractParagraphWithGreenRanges(para);
            string trimmed = fullText.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) { if (hasOption.Any(x => x)) Flush(); continue; }
            if (!hasOption.Any(x => x) && SectionHeaderRegex.IsMatch(trimmed) && !OptionTokenRegex.IsMatch(trimmed)) continue;

            var matches = OptionTokenRegex.Matches(fullText);
            if (matches.Count > 0)
            {
                for (int m = 0; m < matches.Count; m++)
                {
                    var match = matches[m];
                    int optIdx = char.ToUpperInvariant(match.Groups[1].Value[0]) - 'A';
                    int contentStart = match.Index + match.Length;
                    int contentEnd = (m + 1 < matches.Count) ? matches[m + 1].Index : fullText.Length;

                    if (optIdx == 0 && hasOption[0] && (hasOption[1] || hasOption[2] || hasOption[3])) Flush();

                    options[optIdx] = fullText.Substring(contentStart, contentEnd - contentStart).Trim();
                    hasOption[optIdx] = true;
                    tfAnswers[optIdx] = HasGreenOverlap(greenRanges, match.Index, contentEnd);
                }
            }
            else
            {
                if (hasOption.Any(x => x)) Flush();
                questionLines.Add(trimmed);
            }
        }

        Flush();
        return result;
    }

    public static List<QuizQuestion> ParseShortAnswerDocx(string filePath, List<string>? warnings = null)
    {
        var result = new List<QuizQuestion>();
        if (!File.Exists(filePath)) return result;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var doc = WordprocessingDocument.Open(fs, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body == null) return result;

        var questionLines = new List<string>();
        string? answerText = null;

        void Flush()
        {
            if (questionLines.Count == 0 && string.IsNullOrWhiteSpace(answerText))
                return;

            var qText = QuestionPrefixRegex.Replace(string.Join(" ", questionLines).Trim(), "").Trim();
            if (string.IsNullOrWhiteSpace(answerText))
            {
                if (!string.IsNullOrWhiteSpace(qText))
                    warnings?.Add($"Câu thiếu đáp án số: \"{qText}\"");
                questionLines.Clear();
                return;
            }

            result.Add(new QuizQuestion
            {
                QuestionType = QuizQuestionType.ShortAnswer,
                QuestionText = string.IsNullOrWhiteSpace(qText) ? "Câu hỏi trả lời ngắn" : qText,
                ShortAnswerText = answerText
            });
            questionLines.Clear();
            answerText = null;
        }

        foreach (var para in body.Elements<Paragraph>())
        {
            var (fullText, _) = ExtractParagraphWithGreenRanges(para);
            string trimmed = fullText.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                Flush();
                continue;
            }
            if (questionLines.Count == 0 && SectionHeaderRegex.IsMatch(trimmed)) continue;

            var ansMatch = ShortAnswerInlineRegex.Match(trimmed);
            if (ansMatch.Success)
            {
                string beforeAns = trimmed.Substring(0, ansMatch.Index).Trim();
                if (!string.IsNullOrWhiteSpace(beforeAns))
                    questionLines.Add(beforeAns);

                answerText = ansMatch.Groups[1].Value.Trim();
                Flush();
            }
            else
            {
                questionLines.Add(trimmed);
            }
        }

        Flush();
        return result;
    }

    private static (string Text, List<(int Start, int End)> GreenRanges) ExtractParagraphWithGreenRanges(Paragraph para)
    {
        var sb = new StringBuilder();
        var greenRanges = new List<(int Start, int End)>();

        foreach (var child in para.ChildElements)
        {
            if (child is Run run)
            {
                string runText = run.InnerText;
                if (string.IsNullOrEmpty(runText)) continue;
                int start = sb.Length;
                sb.Append(runText);
                int end = sb.Length;
                if (IsRunGreen(run)) greenRanges.Add((start, end));
            }
            else if (child is M.OfficeMath oMath)
            {
                sb.Append(ExtractMathText(oMath));
            }
            else if (child is M.Paragraph mPara)
            {
                foreach (var mChild in mPara.ChildElements)
                {
                    if (mChild is M.OfficeMath innerMath)
                        sb.Append(ExtractMathText(innerMath));
                    else if (mChild is Run mRun)
                        sb.Append(mRun.InnerText);
                }
            }
        }

        return (sb.ToString(), greenRanges);
    }

    private static string ExtractMathText(OpenXmlElement element)
    {
        if (element is M.Fraction frac)
        {
            string num = frac.Numerator != null ? ExtractMathText(frac.Numerator) : "";
            string den = frac.Denominator != null ? ExtractMathText(frac.Denominator) : "";
            return $"{num}/{den}";
        }
        if (element is M.Text mText)
        {
            return mText.Text ?? string.Empty;
        }

        var sb = new StringBuilder();
        foreach (var child in element.ChildElements)
        {
            sb.Append(ExtractMathText(child));
        }
        return sb.ToString();
    }

    private static bool HasGreenOverlap(List<(int Start, int End)> greenRanges, int start, int end)
    {
        foreach (var (gs, ge) in greenRanges)
            if (gs < end && ge > start) return true;
        return false;
    }

    private static bool IsRunGreen(Run run)
    {
        var rPr = run.RunProperties;
        if (rPr == null) return false;

        var hl = rPr.Highlight?.Val?.Value;
        if (hl == HighlightColorValues.Green || hl == HighlightColorValues.DarkGreen) return true;

        var shdFill = rPr.Shading?.Fill?.Value;
        if (!string.IsNullOrEmpty(shdFill) && IsGreenHex(shdFill)) return true;

        var colorVal = rPr.Color?.Val?.Value;
        if (!string.IsNullOrEmpty(colorVal) && IsGreenHex(colorVal)) return true;

        return false;
    }

    private static bool IsGreenHex(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Equals("auto", StringComparison.OrdinalIgnoreCase) || hex.Length != 6) return false;
        if (!int.TryParse(hex.Substring(0, 2), NumberStyles.HexNumber, null, out int r)) return false;
        if (!int.TryParse(hex.Substring(2, 2), NumberStyles.HexNumber, null, out int g)) return false;
        if (!int.TryParse(hex.Substring(4, 2), NumberStyles.HexNumber, null, out int b)) return false;
        return g >= 100 && g > r + 35 && g > b + 35;
    }
}
