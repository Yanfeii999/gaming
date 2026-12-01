using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MiniGameHub.Models;

namespace MiniGameHub.Services;

public static class StorageService
{
    private static readonly string AppFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MiniGameHub");

    private static readonly string PresetsFile = Path.Combine(AppFolder, "presets.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static List<SavedListPreset> LoadPresets(GameMode? filterMode = null)
    {
        try
        {
            if (!File.Exists(PresetsFile))
                return new List<SavedListPreset>();

            var json = File.ReadAllText(PresetsFile);
            var list = JsonSerializer.Deserialize<List<SavedListPreset>>(json, JsonOptions)
                       ?? new List<SavedListPreset>();

            if (filterMode.HasValue)
                return list.Where(p => p.Mode == filterMode.Value)
                           .OrderByDescending(p => p.SavedAt)
                           .ToList();

            return list.OrderByDescending(p => p.SavedAt).ToList();
        }
        catch
        {
            return new List<SavedListPreset>();
        }
    }

    public static bool SavePreset(SavedListPreset preset)
    {
        try
        {
            Directory.CreateDirectory(AppFolder);
            var list = LoadPresets();
            list.RemoveAll(p => p.Id == preset.Id);
            list.Add(preset);
            var json = JsonSerializer.Serialize(list, JsonOptions);
            File.WriteAllText(PresetsFile, json);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool DeletePreset(string id)
    {
        try
        {
            if (!File.Exists(PresetsFile))
                return false;

            var list = LoadPresets();
            int removed = list.RemoveAll(p => p.Id == id);
            if (removed > 0)
            {
                Directory.CreateDirectory(AppFolder);
                var json = JsonSerializer.Serialize(list, JsonOptions);
                File.WriteAllText(PresetsFile, json);
            }
            return removed > 0;
        }
        catch
        {
            return false;
        }
    }
}
