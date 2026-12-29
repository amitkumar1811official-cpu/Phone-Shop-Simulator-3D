using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Phase 5 - day / night cycle + weather (Sunny / Cloudy / Rain).
/// One game hour lasts 60 real seconds; the day starts at 08:00. The controller drives:
///   * the single scene directional light (Sun): rotation, colour, intensity
///   * trilight ambient colours + runtime skybox material (_Exposure / _SkyTint / _GroundColor) + exponential fog
///   * interior point lights (shop / home / warehouse) - switched on at night or in heavy rain
///   * rain particle system following the camera + rain audio bed
///   * spawn interval multiplier used by CustomerDirector (night 0.65, cloudy 0.95, rain 0.65)
///   * automatic weather change every 4 game hours (weighted: Sunny 55, Cloudy 25, Rain 20)
///   * the HUD clock label ("08:00  •  Sunny")
/// Time & weather are persisted to ShopState (save v3) at every hour boundary, weather change and New Day.
/// </summary>
public class DayNightWeather : MonoBehaviour
{
    public static DayNightWeather Instance { get; private set; }

    public const float SecondsPerHour = 60f;
    public const float NightStartHour = 19f;   // 19:00 -> Night
    public const float NightEndHour = 5f;      // 05:00 -> Dawn
    public const float DawnEndHour = 7f;       // 07:00 -> Day
    public const float DuskStartHour = 17f;    // 17:00 -> Dusk
    public const float WeatherChangeHours = 4f;

    // weather names
    public const string Sunny = "Sunny";
    public const string Cloudy = "Cloudy";
    public const string Rain = "Rain";

    // spawn interval multipliers
    public const float NightSpawnMult = 0.65f;
    public const float CloudySpawnMult = 0.95f;
    public const float RainSpawnMult = 0.65f;

    [Header("Refs (wired by Phase5Setup)")]
    public ShopManager manager;
    public Light sun;
    public GameHUD hud;
    public AudioDirector audioDirector;
    public Light[] interiorLights = new Light[0];
    public Material rainMaterial;

    [Header("Runtime state")]
    public bool autoAdvance = true;
    public bool autoWeather = true;
    [Range(0f, 24f)] public float timeOfDay = 8f;
    public string weather = Sunny;

    // ------------------------------------------------------------ test / HUD accessors
    public float Hour { get { return timeOfDay; } }
    public bool IsNight { get { return timeOfDay >= NightStartHour || timeOfDay < NightEndHour; } }
    public bool IsRaining { get { return weather == Rain; } }
    public bool IsCloudy { get { return weather == Cloudy; } }
    public string CurrentPhase
    {
        get
        {
            if (IsNight) return "Night";
            if (timeOfDay < DawnEndHour) return "Dawn";
            if (timeOfDay < DuskStartHour) return "Day";
            return "Dusk";
        }
    }
    public float Daylight { get; private set; }          // 0 at night .. 1 at noon (before weather dimming)
    public float SunIntensity { get; private set; }
    public Color SunColor { get; private set; }
    public Color AmbientSky { get; private set; }
    public Color AmbientEquator { get; private set; }
    public Color AmbientGround { get; private set; }
    public float SkyExposure { get; private set; }
    public float FogDensity { get; private set; }
    public Color FogColor { get; private set; }
    public bool InteriorLightsOn { get; private set; }
    public int InteriorLightCount { get { return interiorLights != null ? interiorLights.Length : 0; } }
    public int WeatherChanges { get; private set; }
    public int RainParticleCount { get { return rainPs != null ? rainPs.particleCount : 0; } }
    public bool RainEmitting { get { return rainPs != null && rainPs.isEmitting; } }
    public string HudClockText { get { return hud != null && hud.clockText != null ? hud.clockText.text : ""; } }

    /// <summary>Interval multiplier for customer spawning: night 0.65, cloudy 0.95, rain 0.65 (neutral 1).</summary>
    public float SpawnIntervalMult
    {
        get
        {
            float m = IsNight ? NightSpawnMult : 1f;
            if (weather == Cloudy) m *= CloudySpawnMult;
            else if (weather == Rain) m *= RainSpawnMult;
            return m;
        }
    }

    Material skyMat;
    ParticleSystem rainPs;
    Camera cam;
    System.Random rng = new System.Random(20261224);
    float hoursSinceWeather;
    int lastHourShown = -1;
    int lastMinuteShown = -1;
    string lastWeatherShown = "";
    bool started;
    bool subscribed;

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        Instance = this;
        if (manager == null) manager = ShopManager.Instance;
        rng = new System.Random(System.Environment.TickCount);
        BuildSkyMaterial();
        BuildRain();
    }

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (audioDirector == null) audioDirector = AudioDirector.Instance != null ? AudioDirector.Instance : FindFirstObjectByType<AudioDirector>();
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        if (sun == null)
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null) sun = sunGo.GetComponent<Light>();
        }
        cam = Camera.main;
        if (cam == null && hud != null) cam = hud.GetComponent<Canvas>() != null ? hud.GetComponent<Canvas>().worldCamera : null;

        Unsubscribe();
        Subscribe();

        // restore saved time / weather (save v2 files load defaults 08:00 & Sunny)
        if (manager != null && manager.State != null)
        {
            timeOfDay = NormalizeHour(manager.State.timeOfDay, 8f);
            weather = ShopState.NormalizeWeather(manager.State.weather);
        }
        hoursSinceWeather = 0f;
        started = true;
        ApplyLighting();
        ApplyWeatherFx();
        UpdateHudClock(true);
        Debug.Log("ENV_START hour=" + timeOfDay.ToString("F2") + " phase=" + CurrentPhase + " weather=" + weather +
                  " lights=" + InteriorLightCount + " sun=" + (sun != null) + " audio=" + (audioDirector != null) + " rainMat=" + (rainMaterial != null));
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (skyMat != null) Destroy(skyMat);
        if (Instance == this) Instance = null;
    }

    void Subscribe()
    {
        if (subscribed || manager == null) return;
        subscribed = true;
        manager.DayChanged += OnDayChanged;
        manager.SaveReset += OnSaveReset;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (manager != null)
        {
            manager.DayChanged -= OnDayChanged;
            manager.SaveReset -= OnSaveReset;
        }
    }

    // ------------------------------------------------------------ rain particle system (built at runtime)
    // Rain volume: a 26 x 13 m box floating 10.5 m above the camera, rotated to the camera yaw and pushed
    // 8.5 m forward -> drops spawn 2..15 m in front of the lens (never right on the camera) while the fall
    // (0.60-0.85 s at 14-17 m/s = 8-14 m) carries them down to street level in full view.
    const float RainHeightAboveCam = 10.5f;
    const float RainForwardOffset = 8.5f;

    void PlaceRainVolume()
    {
        if (rainPs == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
        fwd.Normalize();
        rainPs.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        rainPs.transform.position = cam.transform.position + fwd * RainForwardOffset + Vector3.up * RainHeightAboveCam;
    }

    void BuildRain()
    {
        if (rainPs != null) return;
        var go = new GameObject("RainParticles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        rainPs = go.AddComponent<ParticleSystem>();
        rainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = rainPs.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.60f, 0.85f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.036f);
        main.maxParticles = 1200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.82f, 0.96f, 0.50f), new Color(0.86f, 0.92f, 1f, 0.70f));
        main.gravityModifier = 0f;
        // Always simulate: default "Automatic" pauses the system when no camera renders (batchmode / off-screen)
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        var em = rainPs.emission;
        em.enabled = true;
        em.rateOverTime = 950f;

        var shape = rainPs.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(26f, 0.1f, 13f);

        var vel = rainPs.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.8f, -1.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-17f, -14f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 1.5f;
        rend.velocityScale = 0.055f;
        rend.cameraVelocityScale = 0f;
        rend.sharedMaterial = rainMaterial;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
        rend.enabled = true;
    }

    void BuildSkyMaterial()
    {
        if (RenderSettings.skybox == null) return;
        skyMat = new Material(RenderSettings.skybox);
        skyMat.name = "Sky_Runtime_Phase5";
        RenderSettings.skybox = skyMat;
    }

    // ------------------------------------------------------------ public hooks
    /// <summary>Jumps / sets the clock (0..24). Applies lighting immediately and saves the new time.</summary>
    public void SetTimeOfDay(float hour)
    {
        timeOfDay = NormalizeHour(hour, 8f);
        ApplyLighting();
        UpdateHudClock(true);
        Persist();
        Debug.Log("ENV_TIME hour=" + timeOfDay.ToString("F2") + " phase=" + CurrentPhase + " day=" + Daylight.ToString("F2") +
                  " sun=" + SunIntensity.ToString("F2") + " lights=" + InteriorLightsOn + " spawnMult=" + SpawnIntervalMult.ToString("F2"));
    }

    /// <summary>Switches weather immediately (Sunny / Cloudy / Rain), updates particles + audio and saves.</summary>
    public void SetWeather(string w)
    {
        string n = ShopState.NormalizeWeather(w);
        bool changed = n != weather;
        weather = n;
        hoursSinceWeather = 0f;
        if (changed) WeatherChanges++;
        ApplyLighting();
        ApplyWeatherFx();
        UpdateHudClock(true);
        Persist();
        Debug.Log("ENV_WEATHER weather=" + weather + " raining=" + IsRaining + " spawnMult=" + SpawnIntervalMult.ToString("F2") +
                  " sun=" + SunIntensity.ToString("F2") + " fog=" + FogDensity.ToString("F3") + " rainEmit=" + RainEmitting);
    }

    /// <summary>Compat wrapper matching the planning name.</summary>
    public void SetTimeOfDay(float hour, bool instant) { SetTimeOfDay(hour); }

    /// <summary>Restores a fresh morning (08:00, Sunny) - used after sleeping / starting a new day.</summary>
    public void ResetToMorning()
    {
        timeOfDay = 8f;
        weather = Sunny;
        hoursSinceWeather = 0f;
        ApplyLighting();
        ApplyWeatherFx();
        UpdateHudClock(true);
        Persist();
        Debug.Log("ENV_MORNING hour=08.00 weather=Sunny");
    }

    /// <summary>Skips forward by the given number of game hours (debug / tests).</summary>
    public void AdvanceHours(float hours)
    {
        timeOfDay = WrapHour(timeOfDay + hours);
        ApplyLighting();
        UpdateHudClock(true);
        Persist();
        Debug.Log("ENV_ADVANCE +" + hours.ToString("F2") + "h -> " + timeOfDay.ToString("F2") + " phase=" + CurrentPhase + " weather=" + weather);
    }

    // ------------------------------------------------------------ update loop
    void Update()
    {
        if (!started) return;
        float dt = Time.deltaTime;
        if (autoAdvance && dt > 0f)
        {
            float dh = dt / SecondsPerHour;
            timeOfDay = WrapHour(timeOfDay + dh);
            if (autoWeather)
            {
                hoursSinceWeather += dh;
                if (hoursSinceWeather >= WeatherChangeHours)
                {
                    hoursSinceWeather = 0f;
                    RollWeather();
                }
            }
            int h = Mathf.FloorToInt(timeOfDay);
            if (h != lastHourShown || (int)(Mathf.FloorToInt((timeOfDay - h) * 60f)) != lastMinuteShown || weather != lastWeatherShown)
            {
                bool hourChanged = h != lastHourShown;
                ApplyLighting();
                UpdateHudClock(false);
                if (hourChanged) Persist();
            }
        }
        if (IsRaining && rainPs != null) PlaceRainVolume();
    }

    void RollWeather()
    {
        int roll = rng.Next(100);
        string next = roll < 55 ? Sunny : (roll < 80 ? Cloudy : Rain);
        if (next == weather)
        {
            // already in this weather - pick the nearest alternative occasionally so changes are visible
            if (rng.Next(100) < 35) next = next == Sunny ? Cloudy : Sunny;
        }
        if (next != weather) SetWeather(next);
    }

    void OnDayChanged()
    {
        // a new day always starts at 08:00 with a sunny morning
        timeOfDay = 8f;
        weather = Sunny;
        hoursSinceWeather = 0f;
        ApplyLighting();
        ApplyWeatherFx();
        UpdateHudClock(true);
        Persist();
        Debug.Log("ENV_DAY_RESET day=" + (manager != null && manager.State != null ? manager.State.day : -1) + " hour=08.00 weather=Sunny");
    }

    void OnSaveReset()
    {
        timeOfDay = 8f;
        weather = Sunny;
        hoursSinceWeather = 0f;
        ApplyLighting();
        ApplyWeatherFx();
        UpdateHudClock(true);
    }

    // ------------------------------------------------------------ lighting / sky / fog
    void ApplyLighting()
    {
        // ---- sun elevation: 06:00 -> 0 deg, 12:00 -> 90 deg, 18:00 -> 180 deg
        float sunAngle = (timeOfDay - 6f) / 12f * 180f;
        float elev = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
        Daylight = Mathf.Clamp01(elev);
        float day = Daylight;
        string phase = CurrentPhase;

        // ---- weather dim factors
        float dim = 1f, ambMult = 1f, skyMult = 1f, fogDensity = 0.0022f;
        Color fogTint = new Color(0.70f, 0.80f, 0.94f);
        if (weather == Cloudy) { dim = 0.55f; ambMult = 0.86f; skyMult = 0.82f; fogDensity = 0.0060f; fogTint = new Color(0.56f, 0.61f, 0.68f); }
        else if (weather == Rain) { dim = 0.32f; ambMult = 0.62f; skyMult = 0.55f; fogDensity = 0.0150f; fogTint = new Color(0.40f, 0.45f, 0.53f); }

        // ---- sun light
        float sunBase = day <= 0.0001f ? 0.055f : Mathf.Lerp(0.07f, 1.45f, Mathf.Pow(day, 0.55f));
        float sunInt = sunBase * dim;
        Color warm = new Color(1.0f, 0.56f, 0.30f);
        Color noon = new Color(1.0f, 0.955f, 0.86f);
        Color sunCol = Color.Lerp(warm, noon, Mathf.Clamp01(day * 2.0f));
        if (weather == Cloudy) sunCol = Color.Lerp(sunCol, new Color(0.80f, 0.84f, 0.90f), 0.55f);
        else if (weather == Rain) sunCol = Color.Lerp(sunCol, new Color(0.66f, 0.72f, 0.82f), 0.75f);
        if (day <= 0.0001f) sunCol = new Color(0.42f, 0.50f, 0.72f);   // cool moon-ish key light so night stays readable
        SunIntensity = sunInt;
        SunColor = sunCol;

        if (sun != null)
        {
            float rotX = Mathf.Clamp(sunAngle, -25f, 205f);
            sun.transform.rotation = Quaternion.Euler(rotX, -32f, 0f);
            sun.color = sunCol;
            sun.intensity = sunInt;
            sun.enabled = true;
            if (sun.shadows == LightShadows.None) sun.shadows = LightShadows.Soft;
        }

        // ---- ambient trilight (original town daytime values blend to deep blue night)
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(day * 1.8f + 0.02f));
        Color daySky = new Color(0.66f, 0.78f, 0.97f), dayEq = new Color(0.60f, 0.60f, 0.58f), dayGnd = new Color(0.34f, 0.31f, 0.26f);
        Color nightSky = new Color(0.115f, 0.150f, 0.270f), nightEq = new Color(0.085f, 0.100f, 0.180f), nightGnd = new Color(0.055f, 0.065f, 0.110f);
        Color sky = Color.Lerp(nightSky, daySky, a);
        Color eq = Color.Lerp(nightEq, dayEq, a);
        Color gnd = Color.Lerp(nightGnd, dayGnd, a);
        if (weather == Cloudy) { sky *= new Color(0.90f, 0.92f, 0.96f) * ambMult; eq *= new Color(0.90f, 0.92f, 0.96f) * ambMult; gnd *= ambMult; }
        else if (weather == Rain) { sky *= new Color(0.72f, 0.78f, 0.90f) * ambMult; eq *= new Color(0.74f, 0.79f, 0.90f) * ambMult; gnd *= ambMult; }
        AmbientSky = sky; AmbientEquator = eq; AmbientGround = gnd;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sky;
        RenderSettings.ambientEquatorColor = eq;
        RenderSettings.ambientGroundColor = gnd;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 1f;

        // ---- skybox material (runtime instance)
        float exposure = Mathf.Lerp(0.30f, 1.15f, a) * skyMult;
        if (phase == "Dusk") exposure = Mathf.Lerp(0.26f, 0.70f, Mathf.Clamp01(1f - day * 4f)) * skyMult;
        else if (phase == "Dawn") exposure = Mathf.Lerp(0.24f, 0.62f, a) * skyMult;
        SkyExposure = exposure;
        if (skyMat != null)
        {
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", exposure);
            Color nightTint = new Color(0.09f, 0.12f, 0.27f);
            Color dayTint = new Color(0.50f, 0.62f, 0.80f);
            Color tint = Color.Lerp(nightTint, dayTint, a);
            // warm horizon glow around sunrise / sunset
            float glow = Mathf.Clamp01(1f - Mathf.Abs(elev) * 3.2f) * (1f - Mathf.Clamp01(day * 1.5f));
            if (glow > 0f) tint = Color.Lerp(tint, new Color(0.88f, 0.50f, 0.38f), glow * 0.65f);
            if (weather == Cloudy) tint = Color.Lerp(tint, new Color(0.46f, 0.50f, 0.56f), 0.55f);
            else if (weather == Rain) tint = Color.Lerp(tint, new Color(0.30f, 0.34f, 0.42f), 0.75f);
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", tint);
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", Color.Lerp(new Color(0.045f, 0.05f, 0.08f), new Color(0.44f, 0.40f, 0.34f), a));
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.35f, 1.0f, a));
        }

        // ---- fog
        float fogDens = weather == Sunny ? Mathf.Lerp(0.0038f, 0.0022f, a) : fogDensity;
        if (weather == Cloudy) fogDens = Mathf.Lerp(0.0075f, 0.0060f, a);
        else if (weather == Rain) fogDens = Mathf.Lerp(0.0180f, 0.0150f, a);
        Color fogCol = Color.Lerp(new Color(0.035f, 0.05f, 0.10f), fogTint, a);
        if (day <= 0.0001f) fogCol = Color.Lerp(new Color(0.035f, 0.05f, 0.10f), fogTint * 0.35f, 0.25f);
        FogDensity = fogDens;
        FogColor = fogCol;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fogDens;
        RenderSettings.fogColor = fogCol;

        // ---- interior lights
        bool lightsOn = IsNight || weather == Rain || (weather == Cloudy && day < 0.25f);
        InteriorLightsOn = lightsOn;
        if (interiorLights != null)
        {
            for (int i = 0; i < interiorLights.Length; i++)
            {
                var l = interiorLights[i];
                if (l == null) continue;
                if (l.enabled != lightsOn) l.enabled = lightsOn;
            }
        }
    }

    void ApplyWeatherFx()
    {
        bool rain = IsRaining;
        if (rainPs != null)
        {
            if (rain)
            {
                PlaceRainVolume();
                if (!rainPs.isEmitting) rainPs.Play();
            }
            else if (rainPs.isEmitting || rainPs.particleCount > 0)
            {
                rainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        if (audioDirector == null) audioDirector = AudioDirector.Instance;
        if (audioDirector != null) audioDirector.SetRain(rain, 1f);
    }

    // ------------------------------------------------------------ HUD clock + persistence helpers
    void UpdateHudClock(bool force)
    {
        int h = Mathf.FloorToInt(timeOfDay) % 24;
        int m = Mathf.FloorToInt((timeOfDay - Mathf.Floor(timeOfDay)) * 60f);
        if (m >= 60) m = 59;
        if (!force && h == lastHourShown && m == lastMinuteShown && weather == lastWeatherShown) return;
        lastHourShown = h; lastMinuteShown = m; lastWeatherShown = weather;
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        if (hud != null && hud.clockText != null)
        {
            string phase = CurrentPhase;
            hud.clockText.text = h.ToString("00") + ":" + m.ToString("00") + "  \u2022  " + weather + "  \u2022  " + phase;
        }
    }

    void Persist()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (manager == null || manager.State == null) return;
        manager.State.timeOfDay = timeOfDay;
        manager.State.weather = weather;
        manager.SaveNow();
    }

    // ------------------------------------------------------------ math helpers
    public static float NormalizeHour(float h, float fallback)
    {
        if (float.IsNaN(h) || float.IsInfinity(h)) return fallback;
        h %= 24f;
        if (h < 0f) h += 24f;
        return h;
    }

    static float WrapHour(float h)
    {
        if (h >= 24f) h -= 24f;
        if (h < 0f) h += 24f;
        return h;
    }
}
