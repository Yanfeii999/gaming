using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MiniGameHub.Models;

namespace MiniGameHub.Services;

public static class McpServerService
{
    public static string GetMcpConfigJson()
    {
        string exePath = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "MiniGameHub.exe");
        var configObj = new
        {
            mcpServers = new Dictionary<string, object>
            {
                ["minigame-quiz-hub"] = new
                {
                    command = exePath,
                    args = new[] { "--mcp" }
                }
            }
        };
        return JsonSerializer.Serialize(configObj, new JsonSerializerOptions { WriteIndented = true });
    }

    public static void EnsureMcpConfigExample()
    {
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "mcp_config.example.json");
            if (!File.Exists(path))
            {
                File.WriteAllText(path, GetMcpConfigJson(), new UTF8Encoding(false));
            }
        }
        catch
        {
            // Ignore IO errors
        }
    }

    public static async Task RunAsync()
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);
        DocxQuizParserService.EnsureQuizFolderAndSamples();

        while (true)
        {
            string? line = await Console.In.ReadLineAsync();
            if (line == null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var req = JsonNode.Parse(line)?.AsObject();
                if (req == null) continue;

                string? method = req["method"]?.GetValue<string>();
                JsonNode? id = req["id"];

                // Notifications (no id) do not expect a response
                if (id == null)
                {
                    continue;
                }

                JsonNode? result = method switch
                {
                    "initialize" => HandleInitialize(),
                    "tools/list" => HandleToolsList(),
                    "tools/call" => HandleToolsCall(req["params"]?.AsObject()),
                    "ping" => new JsonObject(),
                    _ => null
                };

                var response = new JsonObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id.DeepClone()
                };

                if (result != null)
                {
                    response["result"] = result;
                }
                else
                {
                    response["error"] = new JsonObject
                    {
                        ["code"] = -32601,
                        ["message"] = $"Method not found: {method}"
                    };
                }

                await Console.Out.WriteLineAsync(response.ToJsonString());
                await Console.Out.FlushAsync();
            }
            catch (Exception ex)
            {
                await Console.Error.WriteLineAsync($"[MCP Error] {ex.Message}");
            }
        }
    }

    private static JsonObject HandleInitialize()
    {
        return new JsonObject
        {
            ["protocolVersion"] = "2024-11-05",
            ["capabilities"] = new JsonObject
            {
                ["tools"] = new JsonObject()
            },
            ["serverInfo"] = new JsonObject
            {
                ["name"] = "minigame-quiz-hub",
                ["version"] = "1.0.0"
            }
        };
    }

    private static JsonObject HandleToolsList()
    {
        var tools = new JsonArray
        {
            BuildTool("create_abcd_quiz_docx",
                "Tạo file .docx bộ câu hỏi trắc nghiệm 4 lựa chọn (A, B, C, D) trong thư mục DeTracNghiem/ABCD. Tự động tô màu xanh lá (#008000) cho đáp án đúng.",
                new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["fileName"] = new JsonObject { ["type"] = "string", ["description"] = "Tên file .docx (vd: De_Toan_ABCD.docx)" },
                        ["questions"] = new JsonObject
                        {
                            ["type"] = "array",
                            ["items"] = new JsonObject
                            {
                                ["type"] = "object",
                                ["properties"] = new JsonObject
                                {
                                    ["question"] = new JsonObject { ["type"] = "string" },
                                    ["optionA"] = new JsonObject { ["type"] = "string" },
                                    ["optionB"] = new JsonObject { ["type"] = "string" },
                                    ["optionC"] = new JsonObject { ["type"] = "string" },
                                    ["optionD"] = new JsonObject { ["type"] = "string" },
                                    ["correctOption"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("A", "B", "C", "D") }
                                },
                                ["required"] = new JsonArray("question", "optionA", "optionB", "optionC", "optionD", "correctOption")
                            }
                        }
                    },
                    ["required"] = new JsonArray("fileName", "questions")
                }),

            BuildTool("create_true_false_quiz_docx",
                "Tạo file .docx bộ câu hỏi Đúng / Sai (mỗi câu 4 ý a, b, c, d) trong thư mục DeTracNghiem/DungSai. Tự động tô màu xanh lá cho các ý isCorrect == true.",
                new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["fileName"] = new JsonObject { ["type"] = "string", ["description"] = "Tên file .docx (vd: De_Sinh_DungSai.docx)" },
                        ["questions"] = new JsonObject
                        {
                            ["type"] = "array",
                            ["items"] = new JsonObject
                            {
                                ["type"] = "object",
                                ["properties"] = new JsonObject
                                {
                                    ["question"] = new JsonObject { ["type"] = "string" },
                                    ["a"] = BuildTfStatementSchema(),
                                    ["b"] = BuildTfStatementSchema(),
                                    ["c"] = BuildTfStatementSchema(),
                                    ["d"] = BuildTfStatementSchema()
                                },
                                ["required"] = new JsonArray("question", "a", "b", "c", "d")
                            }
                        }
                    },
                    ["required"] = new JsonArray("fileName", "questions")
                }),

            BuildTool("create_short_answer_quiz_docx",
                "Tạo file .docx bộ câu hỏi Trả lời ngắn (đáp án là SỐ) trong thư mục DeTracNghiem/TraLoiNgan.",
                new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["fileName"] = new JsonObject { ["type"] = "string", ["description"] = "Tên file .docx (vd: De_Ly_TraLoiNgan.docx)" },
                        ["questions"] = new JsonObject
                        {
                            ["type"] = "array",
                            ["items"] = new JsonObject
                            {
                                ["type"] = "object",
                                ["properties"] = new JsonObject
                                {
                                    ["question"] = new JsonObject { ["type"] = "string" },
                                    ["answerNumber"] = new JsonObject { ["type"] = "string", ["description"] = "Đáp án số (vd: 24, -3.5, 12.25)" }
                                },
                                ["required"] = new JsonArray("question", "answerNumber")
                            }
                        }
                    },
                    ["required"] = new JsonArray("fileName", "questions")
                }),

            BuildTool("list_quiz_files",
                "Liệt kê các file .docx đang có trong 3 thư mục ABCD, DungSai, TraLoiNgan.",
                new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject()
                })
        };

        return new JsonObject { ["tools"] = tools };
    }

    private static JsonObject BuildTfStatementSchema() => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["text"] = new JsonObject { ["type"] = "string" },
            ["isCorrect"] = new JsonObject { ["type"] = "boolean" }
        },
        ["required"] = new JsonArray("text", "isCorrect")
    };

    private static JsonObject BuildTool(string name, string description, JsonObject inputSchema) => new()
    {
        ["name"] = name,
        ["description"] = description,
        ["inputSchema"] = inputSchema
    };

    private static JsonObject HandleToolsCall(JsonObject? paramsObj)
    {
        string? name = paramsObj?["name"]?.GetValue<string>();
        var args = paramsObj?["arguments"]?.AsObject();

        try
        {
            string message = name switch
            {
                "create_abcd_quiz_docx" => ExecuteCreateAbcd(args),
                "create_true_false_quiz_docx" => ExecuteCreateTrueFalse(args),
                "create_short_answer_quiz_docx" => ExecuteCreateShortAnswer(args),
                "list_quiz_files" => ExecuteListQuizFiles(),
                _ => throw new InvalidOperationException($"Unknown tool: {name}")
            };

            return new JsonObject
            {
                ["content"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "text",
                        ["text"] = message
                    }
                }
            };
        }
        catch (Exception ex)
        {
            return new JsonObject
            {
                ["isError"] = true,
                ["content"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "text",
                        ["text"] = $"Lỗi: {ex.Message}"
                    }
                }
            };
        }
    }

    private static string EnsureDocxFileName(string? fileName, string defaultName)
    {
        string clean = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? defaultName : fileName.Trim());
        if (!clean.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            clean += ".docx";
        return clean;
    }

    private static string ExecuteCreateAbcd(JsonObject? args)
    {
        string fileName = EnsureDocxFileName(args?["fileName"]?.GetValue<string>(), "Quiz_ABCD.docx");
        var questions = args?["questions"]?.AsArray() ?? throw new ArgumentException("Thiếu danh sách questions");
        Directory.CreateDirectory(DocxQuizParserService.AbcdFolderPath);
        string fullPath = Path.Combine(DocxQuizParserService.AbcdFolderPath, fileName);

        using var doc = WordprocessingDocument.Create(fullPath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        int idx = 1;
        foreach (var qNode in questions)
        {
            var q = qNode!.AsObject();
            string qText = q["question"]!.GetValue<string>();
            string correct = q["correctOption"]!.GetValue<string>().Trim().ToUpperInvariant();

            AddPara(body, $"Câu {idx++}: {qText}", null, true);
            AddPara(body, $"A. {q["optionA"]!.GetValue<string>()}", correct == "A" ? "008000" : null, correct == "A");
            AddPara(body, $"B. {q["optionB"]!.GetValue<string>()}", correct == "B" ? "008000" : null, correct == "B");
            AddPara(body, $"C. {q["optionC"]!.GetValue<string>()}", correct == "C" ? "008000" : null, correct == "C");
            AddPara(body, $"D. {q["optionD"]!.GetValue<string>()}", correct == "D" ? "008000" : null, correct == "D");
            AddPara(body, "", null, false);
        }

        mainPart.Document.Save();
        return $"Đã tạo thành công {questions.Count} câu hỏi ABCD tại: {fullPath}";
    }

    private static string ExecuteCreateTrueFalse(JsonObject? args)
    {
        string fileName = EnsureDocxFileName(args?["fileName"]?.GetValue<string>(), "Quiz_DungSai.docx");
        var questions = args?["questions"]?.AsArray() ?? throw new ArgumentException("Thiếu danh sách questions");
        Directory.CreateDirectory(DocxQuizParserService.TrueFalseFolderPath);
        string fullPath = Path.Combine(DocxQuizParserService.TrueFalseFolderPath, fileName);

        using var doc = WordprocessingDocument.Create(fullPath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        int idx = 1;
        foreach (var qNode in questions)
        {
            var q = qNode!.AsObject();
            AddPara(body, $"Câu {idx++}: {q["question"]!.GetValue<string>()}", null, true);

            foreach (var key in new[] { "a", "b", "c", "d" })
            {
                var st = q[key]!.AsObject();
                string text = st["text"]!.GetValue<string>();
                bool isCorrect = st["isCorrect"]!.GetValue<bool>();
                AddPara(body, $"{key}. {text}", isCorrect ? "008000" : null, isCorrect);
            }
            AddPara(body, "", null, false);
        }

        mainPart.Document.Save();
        return $"Đã tạo thành công {questions.Count} câu hỏi Đúng/Sai tại: {fullPath}";
    }

    private static string ExecuteCreateShortAnswer(JsonObject? args)
    {
        string fileName = EnsureDocxFileName(args?["fileName"]?.GetValue<string>(), "Quiz_TraLoiNgan.docx");
        var questions = args?["questions"]?.AsArray() ?? throw new ArgumentException("Thiếu danh sách questions");
        Directory.CreateDirectory(DocxQuizParserService.ShortAnswerFolderPath);
        string fullPath = Path.Combine(DocxQuizParserService.ShortAnswerFolderPath, fileName);

        using var doc = WordprocessingDocument.Create(fullPath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        int idx = 1;
        foreach (var qNode in questions)
        {
            var q = qNode!.AsObject();
            AddPara(body, $"Câu {idx++}: {q["question"]!.GetValue<string>()}", null, true);
            AddPara(body, $"Đáp án: {q["answerNumber"]!.ToString()}", "008000", true);
            AddPara(body, "", null, false);
        }

        mainPart.Document.Save();
        return $"Đã tạo thành công {questions.Count} câu hỏi Trả lời ngắn tại: {fullPath}";
    }

    private static string ExecuteListQuizFiles()
    {
        var abcd = DocxQuizParserService.GetDocxFiles(QuizQuestionType.Abcd).Select(f => f.Name);
        var tf = DocxQuizParserService.GetDocxFiles(QuizQuestionType.TrueFalse).Select(f => f.Name);
        var sa = DocxQuizParserService.GetDocxFiles(QuizQuestionType.ShortAnswer).Select(f => f.Name);

        return $"ABCD: {string.Join(", ", abcd)}\nDungSai: {string.Join(", ", tf)}\nTraLoiNgan: {string.Join(", ", sa)}";
    }

    private static void AddPara(Body body, string text, string? hexColor, bool bold)
    {
        var rPr = new RunProperties();
        if (bold) rPr.Append(new Bold());
        if (!string.IsNullOrEmpty(hexColor)) rPr.Append(new Color { Val = hexColor });
        body.Append(new Paragraph(new Run(rPr, new Text(text) { Space = SpaceProcessingModeValues.Preserve })));
    }
}
