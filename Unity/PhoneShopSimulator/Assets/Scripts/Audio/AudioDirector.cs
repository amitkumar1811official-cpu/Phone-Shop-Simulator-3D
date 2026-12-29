using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 5 - game audio: looping BGM (Resources/Audio/bgm_shop), UI + world SFX (one-shot)
/// and a looping rain bed driven by DayNightWeather.
/// Volume / mute settings live in ShopState (save v3) and are applied through RefreshSettings().
/// Shop events are hooked automatically: BillCompleted -> register, UpgradeChanged -> upgrade, DayChanged -> day.
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance { get; private set; }

    [Header("Refs (wired by Phase5Setup)")]
    public ShopManager manager;

    [Header("Sources (created at runtime if missing)")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;
    public AudioSource rainSource;

    [Header("Mix")]
    [Range(0f, 1f)] public float bgmGain = 0.55f;
    [Range(0f, 1f)] public float rainGain = 0.50f;

    public const string BgmKey = "bgm_shop";
    public const string ClickKey = "sfx_click";
    public const string RegisterKey = "sfx_register";
    public const string DoorbellKey = "sfx_doorbell";
    public const string SuccessKey = "sfx_success";
    public const string ErrorKey = "sfx_error";
    public const string UpgradeKey = "sfx_upgrade";
    public const string DayKey = "sfx_day";
    public const string RainKey = "sfx_rain_loop";

    static readonly string[] SfxKeys = { ClickKey, RegisterKey, DoorbellKey, SuccessKey, ErrorKey, UpgradeKey, DayKey };

    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, int> sfxCounts = new Dictionary<string, int>();
    bool subscribed;
    bool rainWanted;
    float rainIntensity = 1f;

    // ------------------------------------------------------------ test / HUD accessors
    public bool BgmPlaying { get { return bgmSource != null && bgmSource.isPlaying; } }
    public float BgmVolume { get { return bgmSource != null ? bgmSource.volume : 0f; } }
    public float SfxVolume { get { return sfxSource != null ? sfxSource.volume : 0f; } }
    public float MusicVolumeSetting { get { return manager != null && manager.State != null ? manager.State.musicVolume : 0f; } }
    public float SfxVolumeSetting { get { return manager != null && manager.State != null ? manager.State.sfxVolume : 0f; } }
    public bool MusicEnabled { get { return manager != null && manager.State != null && manager.State.musicOn; } }
    public bool SfxEnabled { get { return manager != null && manager.State != null && manager.State.sfxOn; } }
    public string LastSfx { get; private set; }
    public int SfxPlayCount { get; private set; }
    public bool RainAudioActive { get { return rainSource != null && rainSource.isPlaying && rainSource.volume > 0.001f; } }
    public bool HasClip(string key) { return clips.ContainsKey(key) && clips[key] != null; }
    public int SfxClipCount { get { return clips.Count; } }
    public string LoadedKeys { get { var k = new List<string>(clips.Keys); k.Sort(); return string.Join(",", k.ToArray()); } }

    public int GetSfxCount(string key)
    {
        int n;
        return sfxCounts.TryGetValue(key, out n) ? n : 0;
    }

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        Instance = this;
        if (manager == null) manager = ShopManager.Instance;
        EnsureSources();
        LoadClips();
    }

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        Subscribe();
        RefreshSettings();
        StartBgmIfNeeded();
        if (rainWanted) ApplyRain();
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    void Subscribe()
    {
        if (subscribed || manager == null) return;
        subscribed = true;
        manager.BillCompleted += OnBillCompleted;
        manager.UpgradeChanged += OnUpgradeChanged;
        manager.DayChanged += OnDayChanged;
        manager.SaveReset += OnSaveReset;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (manager != null)
        {
            manager.BillCompleted -= OnBillCompleted;
            manager.UpgradeChanged -= OnUpgradeChanged;
            manager.DayChanged -= OnDayChanged;
            manager.SaveReset -= OnSaveReset;
        }
    }

    void EnsureSources()
    {
        if (bgmSource == null) bgmSource = MakeSource("BgmSource", true, 0f);
        if (sfxSource == null) sfxSource = MakeSource("SfxSource", false, 0f);
        if (rainSource == null) rainSource = MakeSource("RainSource", true, 0f);
    }

    AudioSource MakeSource(string name, bool loop, float spatial)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = spatial;
        s.volume = 0f;
        return s;
    }

    void LoadClips()
    {
        clips.Clear();
        var bgm = Resources.Load<AudioClip>("Audio/" + BgmKey);
        if (bgm != null) clips[BgmKey] = bgm;
        for (int i = 0; i < SfxKeys.Length; i++)
        {
            var c = Resources.Load<AudioClip>("Audio/" + SfxKeys[i]);
            if (c != null) clips[SfxKeys[i]] = c;
        }
        var rain = Resources.Load<AudioClip>("Audio/" + RainKey);
        if (rain != null) clips[RainKey] = rain;
        if (bgmSource != null) { bgmSource.clip = bgm; }
        if (rainSource != null) { rainSource.clip = rain; rainSource.loop = true; }
    }

    // ------------------------------------------------------------ settings
    /// <summary>Reads music/sfx mute + volume from ShopState and applies them to the live sources.</summary>
    public void RefreshSettings()
    {
        if (manager == null) manager = ShopManager.Instance;
        bool musicOn = true, sfxOn = true;
        float mv = 0.7f, sv = 0.85f;
        if (manager != null && manager.State != null)
        {
            musicOn = manager.State.musicOn;
            sfxOn = manager.State.sfxOn;
            mv = Mathf.Clamp01(manager.State.musicVolume);
            sv = Mathf.Clamp01(manager.State.sfxVolume);
        }
        if (bgmSource != null)
        {
            bgmSource.volume = musicOn ? mv * bgmGain : 0f;
            bgmSource.mute = !musicOn;
        }
        if (sfxSource != null)
        {
            sfxSource.volume = sfxOn ? sv : 0f;
            sfxSource.mute = !sfxOn;
        }
        if (rainSource != null)
        {
            rainSource.volume = (rainWanted && sfxOn) ? rainGain * sv * Mathf.Clamp01(rainIntensity) : 0f;
        }
        if (!musicOn) StopBgm();
        else if (Application.isPlaying) StartBgmIfNeeded();
    }

    void StartBgmIfNeeded()
    {
        if (bgmSource == null || bgmSource.clip == null) return;
        if (!MusicEnabled) return;
        if (!bgmSource.isPlaying) bgmSource.Play();
    }

    void StopBgm()
    {
        if (bgmSource != null && bgmSource.isPlaying) bgmSource.Stop();
    }

    // ------------------------------------------------------------ playback
    public void PlaySfx(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        AudioClip clip;
        if (!clips.TryGetValue(key, out clip) || clip == null) return;
        if (!SfxEnabled || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, 1f);
        SfxPlayCount++;
        int n;
        sfxCounts.TryGetValue(key, out n);
        sfxCounts[key] = n + 1;
        LastSfx = key;
    }

    public void PlayClick() { PlaySfx(ClickKey); }
    public void PlayDoorbell() { PlaySfx(DoorbellKey); }
    public void PlaySuccess() { PlaySfx(SuccessKey); }
    public void PlayError() { PlaySfx(ErrorKey); }

    /// <summary>Called by DayNightWeather when rain starts / stops.</summary>
    public void SetRain(bool on, float intensity = 1f)
    {
        rainWanted = on;
        rainIntensity = Mathf.Clamp01(intensity);
        ApplyRain();
    }

    void ApplyRain()
    {
        if (manager == null) manager = ShopManager.Instance;
        bool sfxOn = manager == null || manager.State == null || manager.State.sfxOn;
        float sv = manager != null && manager.State != null ? manager.State.sfxVolume : 0.85f;
        if (rainSource == null) return;
        if (rainWanted && sfxOn && rainSource.clip != null)
        {
            rainSource.volume = rainGain * sv * Mathf.Clamp01(rainIntensity);
            if (!rainSource.isPlaying) rainSource.Play();
        }
        else
        {
            rainSource.volume = 0f;
            if (rainSource.isPlaying) rainSource.Stop();
        }
    }

    void Update()
    {
        // keep the BGM alive after mute/unmute or a save reset
        if (bgmSource != null && bgmSource.clip != null && MusicEnabled && !bgmSource.isPlaying) bgmSource.Play();
    }

    // ------------------------------------------------------------ automatic event hooks
    void OnBillCompleted(BillRecord bill) { PlaySfx(RegisterKey); }
    void OnUpgradeChanged(string id) { PlaySfx(UpgradeKey); }
    void OnDayChanged() { PlaySfx(DayKey); }
    void OnSaveReset()
    {
        RefreshSettings();
        ApplyRain();
        StartBgmIfNeeded();
    }

    // ------------------------------------------------------------ static helpers (safe when no director exists)
    public static void PlayStatic(string key)
    {
        if (Instance != null) Instance.PlaySfx(key);
    }
    public static void ClickStatic() { if (Instance != null) Instance.PlayClick(); }
}
