using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>Chapter-owned language setting, independent of progress and chapter restarts.</summary>
public static class Room06Localization
{
    [Serializable] sealed class Settings { public string language = "zh-CN"; }
    [Serializable] sealed class Entry { public string en; public string zh; }
    [Serializable] sealed class Catalog { public Entry[] entries; }
    static readonly Dictionary<string, string> translations = new Dictionary<string, string>(StringComparer.Ordinal);
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>(StringComparer.Ordinal);
    static KeyValuePair<string, string>[] ordered;
    static bool initialized, chinese = true;
    public static event Action Changed;
    public static bool Chinese { get { Ensure(); return chinese; } }
    public static string Language => Chinese ? "zh-CN" : "en";
    static string SettingsPath
    {
        get
        {
            var directory = Environment.GetEnvironmentVariable("ROOM06_SAVE_DIRECTORY");
            return Path.Combine(string.IsNullOrWhiteSpace(directory) ? Application.persistentDataPath : directory,
                "room06-settings.json");
        }
    }

    static void Ensure()
    {
        if (initialized) return;
        initialized = true;
        var resource = Resources.Load<TextAsset>("Room06Translations");
        if (resource)
        {
            var catalog = JsonUtility.FromJson<Catalog>(resource.text);
            if (catalog?.entries != null)
                foreach (var entry in catalog.entries) Register(entry.en, entry.zh);
        }
        ReloadSetting();
    }

    public static void ReloadSetting()
    {
        chinese = true;
        try
        {
            if (File.Exists(SettingsPath)) chinese = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath)).language != "en";
        }
        catch (Exception error) when (error is IOException || error is ArgumentException || error is UnauthorizedAccessException)
        { Debug.LogWarning("Could not read language setting: " + error.Message); }
        cache.Clear(); ordered = null;
    }

    public static void SetLanguage(bool useChinese)
    {
        Ensure();
        chinese = useChinese;
        cache.Clear(); ordered = null;
        try
        {
            var path = SettingsPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new Settings { language = Language }, true), Encoding.UTF8);
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        { Debug.LogWarning("Could not save language setting: " + error.Message); }
        Changed?.Invoke();
    }

    static void Register(string en, string zh)
    {
        if (string.IsNullOrEmpty(en) || string.IsNullOrEmpty(zh)) return;
        if (translations.TryGetValue(en, out var existing) && existing == zh) return;
        translations[en] = zh;
        ordered = null; cache.Clear();
    }

    // Register both forms, so a page already open when the setting changes also updates.
    public static string Pick(string en, string zh)
    {
        Ensure(); Register(en, zh);
        return chinese ? zh : en;
    }

    public static string Text(string source)
    {
        if (string.IsNullOrEmpty(source)) return source ?? "";
        Ensure();
        if (cache.TryGetValue(source, out var result)) return result;
        if (chinese && translations.TryGetValue(source, out result)) return cache[source] = result;
        if (ordered == null)
            ordered = (chinese ? translations : translations.Select(p => new KeyValuePair<string, string>(p.Value, p.Key)))
                .OrderByDescending(p => p.Key.Length).ToArray();
        // Single-pass matching avoids translating text introduced by a previous replacement.
        var output = new StringBuilder(source.Length);
        int cursor = 0;
        while (cursor < source.Length)
        {
            bool matched = false;
            foreach (var entry in ordered)
            {
                if (cursor + entry.Key.Length > source.Length || source[cursor] != entry.Key[0]) continue;
                if (string.CompareOrdinal(source, cursor, entry.Key, 0, entry.Key.Length) != 0) continue;
                output.Append(entry.Value); cursor += entry.Key.Length; matched = true; break;
            }
            if (!matched) output.Append(source[cursor++]);
        }
        if (cache.Count > 1024) cache.Clear();
        return cache[source] = output.ToString();
    }
}
