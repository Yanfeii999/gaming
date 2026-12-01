using System;
using System.Collections.Concurrent;
using System.IO;
using System.Media;
using System.Threading.Tasks;

namespace MiniGameHub.Services;

public static class SoundService
{
    public static bool IsMuted { get; set; }

    private static readonly string CustomSoundsDir = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Voice"))
        ? Path.Combine(AppContext.BaseDirectory, "Voice")
        : @"d:\game\MiniGameHub\Voice";
    private static readonly ConcurrentDictionary<string, DateTime> LastPlayed = new();

    public static void PlayClick()
    {
        if (!CanPlay("click", 40)) return;
        PlayCustomOrSynth("click.wav", () => BuildSweepWav(520, 760, 38, 0.14));
    }

    public static void PlayTick()
    {
        if (!CanPlay("tick", 35)) return;
        PlayCustomOrSynth("tick.wav", () => BuildSweepWav(1100, 650, 28, 0.14));
    }

    public static void PlayLockIn()
    {
        if (!CanPlay("lockin", 120)) return;
        PlayCustomOrSynth("lockin.wav", () => BuildSequenceWav(new[] { (440, 75, 0.18), (587, 110, 0.20) }));
    }

    public static void PlayCorrect()
    {
        if (!CanPlay("correct", 200)) return;
        PlayCustomOrSynth("fack.wav", () => BuildSequenceWav(new[]
        {
            (523, 80, 0.22),
            (659, 80, 0.22),
            (784, 80, 0.24),
            (1046, 200, 0.26)
        }));
    }

    public static void PlayWrong()
    {
        if (!CanPlay("wrong", 200)) return;
        PlayCustomOrSynth("fix.wav", () => BuildSequenceWav(new[]
        {
            (311, 140, 0.24),
            (277, 140, 0.24),
            (220, 260, 0.26)
        }, useWarmWave: true));
    }

    public static void PlayDuckQuack()
    {
        if (!CanPlay("quack", 260)) return;
        PlayCustomOrSynth("duck.wav", BuildDuckQuackWav);
    }

    public static void PlayLotteryWin()
    {
        if (!CanPlay("xoso", 300)) return;
        PlayCustomOrSynth("Xoso.wav", () => BuildSequenceWav(new[]
        {
            (523, 85, 0.22),
            (659, 85, 0.22),
            (784, 85, 0.24),
            (1046, 130, 0.26),
            (784, 80, 0.22),
            (1046, 280, 0.28)
        }));
    }

    public static void PlayWin()
    {
        if (!CanPlay("win", 300)) return;
        PlayCustomOrSynth("win.wav", () => BuildSequenceWav(new[]
        {
            (523, 85, 0.22),
            (659, 85, 0.22),
            (784, 85, 0.24),
            (1046, 130, 0.26),
            (784, 80, 0.22),
            (1046, 280, 0.28)
        }));
    }

    private static bool CanPlay(string key, int cooldownMs)
    {
        if (IsMuted) return false;
        var now = DateTime.UtcNow;
        if (LastPlayed.TryGetValue(key, out var prev) && (now - prev).TotalMilliseconds < cooldownMs)
            return false;
        LastPlayed[key] = now;
        return true;
    }

    private static void PlayCustomOrSynth(string fileName, Func<MemoryStream> synthFactory)
    {
        Task.Run(() =>
        {
            try
            {
                string customPath = Path.Combine(CustomSoundsDir, fileName);
                if (File.Exists(customPath))
                {
                    using var player = new SoundPlayer(customPath);
                    player.PlaySync();
                    return;
                }

                using var ms = synthFactory();
                using var synthPlayer = new SoundPlayer(ms);
                synthPlayer.PlaySync();
            }
            catch
            {
                // Ignore audio device errors
            }
        });
    }

    private static MemoryStream BuildSweepWav(double startFreq, double endFreq, int durationMs, double volume)
    {
        const int sampleRate = 22050;
        int samples = sampleRate * durationMs / 1000;
        var ms = new MemoryStream();
        using var bw = WriteWavHeader(ms, sampleRate, samples);

        double phase = 0;
        for (int i = 0; i < samples; i++)
        {
            double progress = (double)i / samples;
            double freq = startFreq + (endFreq - startFreq) * progress;
            phase += 2 * Math.PI * freq / sampleRate;
            double env = 1.0 - progress;
            short sample = (short)(Math.Sin(phase) * volume * env * short.MaxValue);
            bw.Write(sample);
        }

        bw.Flush();
        ms.Position = 0;
        return ms;
    }

    private static MemoryStream BuildSequenceWav((int freq, int ms, double vol)[] notes, bool useWarmWave = false)
    {
        const int sampleRate = 22050;
        int totalSamples = 0;
        foreach (var n in notes) totalSamples += sampleRate * n.ms / 1000;

        var ms = new MemoryStream();
        using var bw = WriteWavHeader(ms, sampleRate, totalSamples);

        foreach (var (freq, durMs, vol) in notes)
        {
            int count = sampleRate * durMs / 1000;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double progress = (double)i / count;
                double env = Math.Sin(Math.PI * Math.Min(1.0, progress * 8)) * (1.0 - progress * 0.85);
                double wave = useWarmWave
                    ? (Math.Sin(2 * Math.PI * freq * t) * 0.7 + Math.Sin(4 * Math.PI * freq * t) * 0.3)
                    : (Math.Sin(2 * Math.PI * freq * t) * 0.85 + Math.Sin(6 * Math.PI * freq * t) * 0.15);

                short sample = (short)(wave * vol * env * short.MaxValue);
                bw.Write(sample);
            }
        }

        bw.Flush();
        ms.Position = 0;
        return ms;
    }

    private static MemoryStream BuildDuckQuackWav()
    {
        const int sampleRate = 22050;
        int durationMs = 170;
        int samples = sampleRate * durationMs / 1000;
        var ms = new MemoryStream();
        using var bw = WriteWavHeader(ms, sampleRate, samples);

        double basePitch = 340 + Random.Shared.Next(-30, 45);
        double phase = 0;

        for (int i = 0; i < samples; i++)
        {
            double p = (double)i / samples;
            // Nasal quack pitch envelope: rises slightly then drops
            double freq = basePitch * (p < 0.25 ? (0.9 + p * 0.8) : (1.1 - (p - 0.25) * 0.55));
            phase += 2 * Math.PI * freq / sampleRate;

            double env = Math.Sin(Math.PI * Math.Min(1.0, p * 5)) * Math.Pow(1.0 - p, 0.65);
            // Richer nasal harmonics for duck timbre
            double nasal = Math.Sin(phase) * 0.55
                         + Math.Sin(phase * 2.0) * 0.30
                         + Math.Sin(phase * 3.0) * 0.15;

            short sample = (short)(nasal * 0.28 * env * short.MaxValue);
            bw.Write(sample);
        }

        bw.Flush();
        ms.Position = 0;
        return ms;
    }

    private static BinaryWriter WriteWavHeader(MemoryStream ms, int sampleRate, int totalSamples)
    {
        var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true);
        int dataSize = totalSamples * 2;
        bw.Write("RIFF".ToCharArray());
        bw.Write(36 + dataSize);
        bw.Write("WAVE".ToCharArray());
        bw.Write("fmt ".ToCharArray());
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(sampleRate);
        bw.Write(sampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data".ToCharArray());
        bw.Write(dataSize);
        return bw;
    }
}
