using System;
using UnityEngine;

/// <summary>
/// Player settings that persist between sessions (PlayerPrefs): master,
/// music and SFX volume, 0..1. One instance in the scene (GameSystems).
/// Listeners (audio, settings UI) read the values and subscribe to
/// <see cref="Changed"/>; nothing keeps its own copy.
/// </summary>
public class GameSettings : MonoBehaviour
{
    private const string MasterKey = "settings.masterVolume";
    private const string MusicKey = "settings.musicVolume";
    private const string SfxKey = "settings.sfxVolume";

    [Header("Defaults (first launch)")]
    [Range(0f, 1f)] [SerializeField] private float defaultMaster = 1f;
    [Range(0f, 1f)] [SerializeField] private float defaultMusic = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float defaultSfx = 0.8f;

    private bool loaded;
    private float master, music, sfx;

    public event Action<GameSettings> Changed;

    public float MasterVolume { get { Load(); return master; } }
    public float MusicVolume { get { Load(); return music; } }
    public float SfxVolume { get { Load(); return sfx; } }

    private void Awake() => Load();

    public void SetMasterVolume(float value) => Set(ref master, MasterKey, value);
    public void SetMusicVolume(float value) => Set(ref music, MusicKey, value);
    public void SetSfxVolume(float value) => Set(ref sfx, SfxKey, value);

    /// <summary>Writes pending values to disk (also done on pause/quit).</summary>
    public void Save() => PlayerPrefs.Save();

    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    private void OnApplicationQuit() => Save();

    private void Load()
    {
        if (loaded)
            return;

        loaded = true;
        master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, defaultMaster));
        music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, defaultMusic));
        sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, defaultSfx));
    }

    private void Set(ref float field, string key, float value)
    {
        Load();
        value = Mathf.Clamp01(value);
        if (Mathf.Approximately(field, value))
            return;

        field = value;
        PlayerPrefs.SetFloat(key, value);
        Changed?.Invoke(this);
    }
}
