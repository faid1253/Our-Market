using UnityEngine;

public enum GameSfx
{
    Pickup,
    Deposit,
    Sale,
    CashCollect,
    FundTick,
    BuildComplete,
    Upgrade,
    UiClick,
    MachineStart,
    MachineDone,
    AnimalProduce
}

/// <summary>
/// Game sound effects and background music. PLACEHOLDER AUDIO: every clip
/// is synthesised in code at start-up (no audio files), so it can be
/// replaced later by assigning real clips in the Inspector overrides.
///
/// Volumes come from <see cref="GameSettings"/>: master → AudioListener,
/// music / SFX → their own AudioSources.
///
/// Feedback that already has a data event is heard automatically:
/// carry stack up/down (pickup / deposit) and wallet spending (funding
/// ticks). Other moments call <see cref="Play"/> (sale, cash, build, upgrade).
/// </summary>
public class GameAudio : MonoBehaviour
{
    private static GameAudio instance;

    // Domain Reload is disabled: clear the static at every Play start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    [SerializeField] private GameSettings settings;
    [SerializeField] private MarketEconomy economy;
    [SerializeField] private PlayerCarryStack player;

    [Header("Optional real clips (override the synthesised placeholders)")]
    [SerializeField] private AudioClip musicOverride;

    [Header("Mix")]
    [Range(0f, 1f)] [SerializeField] private float musicLevel = 0.35f;
    [Tooltip("Minimum seconds between funding-tick sounds (ticks are every 0.05 s).")]
    [SerializeField] private float fundTickSpacing = 0.1f;

    private const int SampleRate = 44100;

    private AudioSource sfxSource;
    private AudioSource musicSource;
    private AudioClip[] clips;
    private float lastFundTick = -1f;
    private int lastCarried;

    /// <summary>Plays a sound if a GameAudio exists; safe to call from anywhere.</summary>
    public static void Play(GameSfx sfx, float pitch = 1f)
    {
        if (instance != null)
            instance.PlayInternal(sfx, pitch);
    }

    private void Awake()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        BuildClips();
    }

    private void OnEnable()
    {
        instance = this;

        if (settings != null) settings.Changed += ApplyVolumes;
        if (economy != null) economy.Wallet.Changed += OnWalletChanged;
        if (player != null)
        {
            lastCarried = player.CurrentAmount;
            player.Carried.Changed += OnCarriedChanged;
        }

        ApplyVolumes(settings);
        musicSource.clip = musicOverride != null ? musicOverride : clips[clips.Length - 1];
        musicSource.Play();
    }

    private void OnDisable()
    {
        if (instance == this) instance = null;

        if (settings != null) settings.Changed -= ApplyVolumes;
        if (economy != null) economy.Wallet.Changed -= OnWalletChanged;
        if (player != null) player.Carried.Changed -= OnCarriedChanged;

        musicSource.Stop();
    }

    private void ApplyVolumes(GameSettings s)
    {
        float master = s != null ? s.MasterVolume : 1f;
        float music = s != null ? s.MusicVolume : 0.5f;
        float sfx = s != null ? s.SfxVolume : 0.8f;

        AudioListener.volume = master;
        musicSource.volume = music * musicLevel;
        sfxSource.volume = sfx;
    }

    private void OnCarriedChanged(ItemContainer carried)
    {
        int count = carried.Count;
        if (count > lastCarried) PlayInternal(GameSfx.Pickup, 1f + 0.06f * count);
        else if (count < lastCarried) PlayInternal(GameSfx.Deposit, 1f + 0.04f * count);
        lastCarried = count;
    }

    private void OnWalletChanged(Wallet wallet, int delta)
    {
        // Spending only happens through funding pads.
        if (delta < 0 && Time.unscaledTime - lastFundTick >= fundTickSpacing)
        {
            lastFundTick = Time.unscaledTime;
            PlayInternal(GameSfx.FundTick, Random.Range(0.95f, 1.05f));
        }
    }

    private void PlayInternal(GameSfx sfx, float pitch)
    {
        AudioClip clip = clips[(int)sfx];
        if (clip == null)
            return;

        // PlayOneShot ignores pitch per call; use a short-lived pitched source only when needed.
        if (Mathf.Approximately(pitch, 1f))
        {
            sfxSource.PlayOneShot(clip);
            return;
        }

        AudioSource one = gameObject.AddComponent<AudioSource>();
        one.playOnAwake = false;
        one.volume = sfxSource.volume;
        one.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        one.PlayOneShot(clip);
        Destroy(one, clip.length / one.pitch + 0.1f);
    }

    // ---------- placeholder synthesis ----------

    private void BuildClips()
    {
        clips = new AudioClip[System.Enum.GetValues(typeof(GameSfx)).Length + 1];
        clips[(int)GameSfx.Pickup] = Sweep("sfx_pickup", 520f, 860f, 0.09f, 0.45f);
        clips[(int)GameSfx.Deposit] = Sweep("sfx_deposit", 700f, 430f, 0.09f, 0.4f);
        clips[(int)GameSfx.Sale] = Notes("sfx_sale", new[] { 1318.5f, 1760f }, 0.07f, 0.45f, 0.4f);
        clips[(int)GameSfx.CashCollect] = Notes("sfx_cash", new[] { 1975.5f, 2637f }, 0.04f, 0.14f, 0.3f);
        clips[(int)GameSfx.FundTick] = Sweep("sfx_fund", 1250f, 1150f, 0.035f, 0.25f);
        clips[(int)GameSfx.BuildComplete] = Notes("sfx_build", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.5f, 0.4f);
        clips[(int)GameSfx.Upgrade] = Notes("sfx_upgrade", new[] { 659.25f, 783.99f, 987.77f, 1318.5f, 1567.98f }, 0.06f, 0.4f, 0.35f);
        clips[(int)GameSfx.UiClick] = Sweep("sfx_click", 900f, 1100f, 0.03f, 0.3f);
        clips[(int)GameSfx.MachineStart] = Sweep("sfx_machine_start", 180f, 320f, 0.22f, 0.35f);
        clips[(int)GameSfx.MachineDone] = Notes("sfx_machine_done", new[] { 783.99f, 1046.5f }, 0.08f, 0.3f, 0.35f);
        clips[(int)GameSfx.AnimalProduce] = Sweep("sfx_animal", 620f, 380f, 0.16f, 0.3f);
        clips[clips.Length - 1] = Music();
    }

    // Short sine blip gliding from f0 to f1 with a quick fade.
    private static AudioClip Sweep(string name, float f0, float f1, float length, float gain)
    {
        int n = Mathf.CeilToInt(length * SampleRate);
        float[] data = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += 2 * Mathf.PI * Mathf.Lerp(f0, f1, t) / SampleRate;
            float env = Mathf.Min(1f, i / (0.004f * SampleRate)) * (1f - t) * (1f - t);
            data[i] = (float)System.Math.Sin(phase) * env * gain;
        }
        return Make(name, data);
    }

    // Bell-like notes started 'step' seconds apart, each ringing 'ring' seconds.
    private static AudioClip Notes(string name, float[] freqs, float step, float ring, float gain)
    {
        float length = step * (freqs.Length - 1) + ring;
        int n = Mathf.CeilToInt(length * SampleRate);
        float[] data = new float[n];
        for (int k = 0; k < freqs.Length; k++)
        {
            int start = Mathf.RoundToInt(k * step * SampleRate);
            for (int i = start; i < n; i++)
            {
                float t = (i - start) / (float)SampleRate;
                if (t > ring) break;
                float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * 7f / ring);
                float w = Mathf.Sin(2 * Mathf.PI * freqs[k] * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * freqs[k] * 2.01f * t);
                data[i] += w * env * gain * 0.7f;
            }
        }
        return Make(name, data);
    }

    // Calm 4-chord loop (C, Am, F, G) with soft pads and a plucked pattern.
    private static AudioClip Music()
    {
        const float bar = 2.4f;
        float[][] chords =
        {
            new[] { 261.63f, 329.63f, 392.00f },
            new[] { 220.00f, 261.63f, 329.63f },
            new[] { 174.61f, 220.00f, 261.63f },
            new[] { 196.00f, 246.94f, 293.66f }
        };
        int[] pattern = { 0, 1, 2, 1, 2, 1, 0, 2 }; // chord tone per eighth note

        int n = Mathf.CeilToInt(bar * chords.Length * SampleRate);
        int barSamples = Mathf.RoundToInt(bar * SampleRate);
        float[] data = new float[n];

        for (int i = 0; i < n; i++)
        {
            int c = Mathf.Min(chords.Length - 1, i / barSamples);
            float tb = (i - c * barSamples) / (float)SampleRate;   // time in bar
            float t = i / (float)SampleRate;

            // Pad: chord tones, slow swell per bar.
            float padEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tb / bar));
            float pad = 0f;
            for (int k = 0; k < 3; k++)
                pad += Mathf.Sin(2 * Mathf.PI * chords[c][k] * 0.5f * t);
            pad *= 0.06f * (0.4f + 0.6f * padEnv);

            // Pluck: eighth notes an octave up.
            float eighth = bar / 8f;
            int e = Mathf.Min(7, (int)(tb / eighth));
            float te = tb - e * eighth;
            float f = chords[c][pattern[e]] * 2f;
            float pluck = Mathf.Sin(2 * Mathf.PI * f * te) * Mathf.Exp(-te * 9f) * Mathf.Min(1f, te / 0.004f) * 0.12f;

            data[i] = pad + pluck;
        }

        // Fade the last few ms into the first so the loop does not click.
        int fade = SampleRate / 100;
        for (int i = 0; i < fade; i++)
            data[n - fade + i] = Mathf.Lerp(data[n - fade + i], data[i], i / (float)fade);

        return Make("music_loop", data);
    }

    private static AudioClip Make(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
