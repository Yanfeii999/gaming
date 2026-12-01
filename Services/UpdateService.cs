using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace MiniGameHub.Services;

public static class UpdateService
{
    public const string CurrentVersion = "1.0.0";

    // XOR-obfuscated endpoint so the GitHub URL is not exposed as plain text in the binary
    private static readonly byte[] EncodedApi =
    {
        0x3F,0x23,0x23,0x27,0x24,0x6D,0x78,0x78,0x36,0x27,0x3E,0x79,0x30,0x3E,0x23,0x3F,
        0x22,0x35,0x79,0x34,0x38,0x3A,0x78,0x25,0x32,0x27,0x38,0x24,0x78,0x0E,0x36,0x39,
        0x31,0x32,0x3E,0x3E,0x6E,0x6E,0x6E,0x78,0x30,0x36,0x3A,0x3E,0x39,0x30,0x78,0x25,
        0x32,0x3B,0x32,0x36,0x24,0x32,0x24,0x78,0x3B,0x36,0x23,0x32,0x24,0x23
    };
    private const byte Key = 0x57;

    private static string DecodeEndpoint()
    {
        var bytes = new byte[EncodedApi.Length];
        for (int i = 0; i < EncodedApi.Length; i++)
            bytes[i] = (byte)(EncodedApi[i] ^ Key);
        return Encoding.UTF8.GetString(bytes);
    }

    public static async Task<(bool HasUpdate, string LatestVersion, string DownloadUrl)> CheckForUpdateAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MiniGameHub-Updater/1.0");

            string json = await client.GetStringAsync(DecodeEndpoint());
            var node = JsonNode.Parse(json)?.AsObject();
            if (node == null) return (false, CurrentVersion, "");

            string tag = (node["tag_name"]?.GetValue<string>() ?? "").TrimStart('v', 'V');
            if (string.IsNullOrWhiteSpace(tag) || !Version.TryParse(tag, out var latest) || !Version.TryParse(CurrentVersion, out var current))
                return (false, CurrentVersion, "");

            if (latest <= current)
                return (false, CurrentVersion, "");

            string? exeUrl = null;
            var assets = node["assets"]?.AsArray();
            if (assets != null)
            {
                foreach (var a in assets)
                {
                    string? name = a?["name"]?.GetValue<string>();
                    if (name != null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = a?["browser_download_url"]?.GetValue<string>();
                        break;
                    }
                }
            }

            return !string.IsNullOrEmpty(exeUrl)
                ? (true, tag, exeUrl)
                : (false, CurrentVersion, "");
        }
        catch
        {
            // Offline or unreachable -> silently continue offline
            return (false, CurrentVersion, "");
        }
    }

    public static async Task<bool> DownloadAndApplyUpdateAsync(string downloadUrl)
    {
        try
        {
            string currentExe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "MiniGameHub.exe");
            string tempExe = Path.Combine(Path.GetTempPath(), $"MiniGameHub_new_{Guid.NewGuid():N}.exe");
            string batPath = Path.Combine(Path.GetTempPath(), $"update_mgh_{Guid.NewGuid():N}.bat");

            using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) })
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MiniGameHub-Updater/1.0");
                byte[] data = await client.GetByteArrayAsync(downloadUrl);
                await File.WriteAllBytesAsync(tempExe, data);
            }

            string script =
                "@echo off\r\n" +
                "timeout /t 2 /nobreak >nul\r\n" +
                $"move /y \"{tempExe}\" \"{currentExe}\" >nul\r\n" +
                $"start \"\" \"{currentExe}\"\r\n" +
                "del \"%~f0\"\r\n";

            await File.WriteAllTextAsync(batPath, script, Encoding.ASCII);

            Process.Start(new ProcessStartInfo
            {
                FileName = batPath,
                CreateNoWindow = true,
                UseShellExecute = false
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
