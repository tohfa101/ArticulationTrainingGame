using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Loads the Azure Speech key and region.
/// Order: environment variables AZURE_SPEECH_KEY / AZURE_SPEECH_REGION,
/// then speech-config.json in the project folder (next to Assets, never committed).
/// </summary>
[Serializable]
public class SpeechSettings
{
    public string key;
    public string region;

#if UNITY_WEBGL && !UNITY_EDITOR
    // On the web the page gets short-lived tokens from its own server, so there's no key here.
    public bool IsValid => true;
#else
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(key) && !key.StartsWith("PASTE") &&
        !string.IsNullOrWhiteSpace(region);
#endif

    public static string ConfigPath =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "speech-config.json"));

    public static SpeechSettings Load()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return new SpeechSettings();
#endif
        var envKey = Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY");
        var envRegion = Environment.GetEnvironmentVariable("AZURE_SPEECH_REGION");
        if (!string.IsNullOrWhiteSpace(envKey) && !string.IsNullOrWhiteSpace(envRegion))
            return new SpeechSettings { key = envKey.Trim(), region = envRegion.Trim() };

        if (File.Exists(ConfigPath))
        {
            var s = JsonUtility.FromJson<SpeechSettings>(File.ReadAllText(ConfigPath));
            if (s != null)
            {
                s.key = s.key?.Trim();
                s.region = s.region?.Trim();
                return s;
            }
        }
        return new SpeechSettings();
    }
}
