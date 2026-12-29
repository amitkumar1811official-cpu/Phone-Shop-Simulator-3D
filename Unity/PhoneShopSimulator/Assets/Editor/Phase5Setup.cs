// Phase 5 - installs Home interactions, Upgrades, Day/Night + Weather and Audio into Assets/Scenes/Game.unity:
//   * audio import settings for Assets/Resources/Audio (BGM ogg + 8 SFX wav)
//   * AudioSystem root: AudioDirector (BGM, SFX, rain loop, settings from ShopState)
//   * EnvironmentSystem root: DayNightWeather (sun / sky / ambient / fog, rain particles, interior lights, HUD clock)
//   * Phase5Lights root: 20 interior + street point lights (shop 7, home 6, warehouse 7) switched on at night / rain
//   * UpgradeVisuals root: world visuals for owned upgrades (LED signboard frame + glow, AC units, premium racks,
//     rooftop solar array, cozy home makeover decor) + UpgradeVisuals component
//   * HomeSystem root: HomeController (bed -> sleep -> next day + fresh morning)
//   * Zones: Zone_home_bed ("Sleep — start next day") + Zone_home_computer ("Use Home Computer" -> UPGRADES tab)
//   * HUD ClockPill (top-right clock + weather label)
// Idempotent. Run AFTER Phase2Setup -> Phase3Setup -> Phase4Setup:
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod Phase5Setup.SetupAll -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class Phase5Setup
{
    public const string EnvRootName = "EnvironmentSystem";
    public const string AudioRootName = "AudioSystem";
    public const string LightsRootName = "Phase5Lights";
    public const string VisualsRootName = "UpgradeVisuals";
    public const string HomeRootName = "HomeSystem";
    public const string BedZoneId = "home_bed";
    public const string HomePcZoneId = "home_computer";
    public const string ArtDir = "Assets/Art/Phase5/Materials";
    public const string AudioResDir = "Assets/Resources/Audio";

    static readonly Vector3 BedZoneCenter = new Vector3(64.4f, 1.0f, -52.4f);
    const float BedZoneRadius = 1.7f;
    static readonly Vector3 HomePcZoneCenter = new Vector3(52.6f, 1.0f, -54.6f);
    const float HomePcZoneRadius = 1.6f;
    public const string SleepPrompt = "Sleep \u2014 start next day";
    public const string HomePcPrompt = "Use Home Computer";

    [MenuItem("Phone Shop/Phase 5 - Install Home, Upgrades, Day/Night, Audio")]
    public static void SetupAll()
    {
        try
        {
            string sceneAbs = Path.Combine(Application.dataPath, "..", Phase3Setup.GameScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + Phase3Setup.GameScenePath);
            var scene = EditorSceneManager.OpenScene(Phase3Setup.GameScenePath, OpenSceneMode.Single);

            // ---- 1) audio importers (BGM streaming-friendly Vorbis, SFX decompress-on-load)
            string audioReport = ConfigureAudio();

            // ---- 2) references
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            var am = UnityEngine.Object.FindFirstObjectByType<AreaManager>();
            var mgr = UnityEngine.Object.FindFirstObjectByType<ShopManager>();
            var director = UnityEngine.Object.FindFirstObjectByType<CustomerDirector>();
            var ui = UnityEngine.Object.FindFirstObjectByType<ShopComputerUI>();
            var sunGo = GameObject.Find("Sun");
            var sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
            if (hud == null || am == null || mgr == null) throw new Exception("Missing refs hud=" + (hud != null) + " area=" + (am != null) + " shop=" + (mgr != null));
            if (sun == null) throw new Exception("Sun light missing in scene");
            var canvas = hud.GetComponent<Canvas>();
            if (canvas == null) throw new Exception("HUD canvas missing");

            // ---- 3) clean previous Phase 5 install (idempotent)
            DestroyIfExists(EnvRootName);
            DestroyIfExists(AudioRootName);
            DestroyIfExists(LightsRootName);
            DestroyIfExists(VisualsRootName);
            DestroyIfExists(HomeRootName);
            foreach (var z in UnityEngine.Object.FindObjectsByType<AreaZone>(FindObjectsSortMode.None))
            {
                if (z == null) continue;
                if (z.zoneId == BedZoneId || z.zoneId == HomePcZoneId || z.name == "Zone_" + BedZoneId || z.name == "Zone_" + HomePcZoneId)
                    UnityEngine.Object.DestroyImmediate(z.gameObject);
            }
            var oldClock = canvas.transform.Find("ClockPill");
            if (oldClock != null) UnityEngine.Object.DestroyImmediate(oldClock.gameObject);

            // ---- 4) materials
            Directory.CreateDirectory(ArtDir);
            AssetDatabase.Refresh();
            Material matLed = MakeMat("P5_LedAmber", new Color(0.95f, 0.56f, 0.14f), 0f, 0.35f, new Color(1.0f, 0.60f, 0.16f), 1.7f);
            Material matBulb = MakeMat("P5_BulbWarm", new Color(1.0f, 0.88f, 0.68f), 0f, 0.2f, new Color(1.0f, 0.80f, 0.52f), 1.5f);
            Material matScreen = MakeMat("P5_ScreenCyan", new Color(0.25f, 0.70f, 0.90f), 0f, 0.4f, new Color(0.25f, 0.72f, 1.0f), 1.2f);
            Material matSolar = MakeMat("P5_SolarPanel", new Color(0.045f, 0.075f, 0.20f), 0.65f, 0.86f, new Color(0.03f, 0.07f, 0.20f), 0.6f);
            Material matCream = MakeMat("P5_Cream", new Color(0.88f, 0.86f, 0.80f), 0f, 0.25f, Color.black, 0f);
            Material matWhite = MakeMat("P5_White", new Color(0.94f, 0.94f, 0.92f), 0f, 0.3f, Color.black, 0f);
            Material matDark = MakeMat("P5_Dark", new Color(0.095f, 0.105f, 0.135f), 0.2f, 0.45f, Color.black, 0f);
            Material matGold = MakeMat("P5_Gold", new Color(0.80f, 0.60f, 0.24f), 0.55f, 0.6f, Color.black, 0f);
            Material matGlass = MakeMat("P5_GlassLike", new Color(0.42f, 0.62f, 0.74f), 0.25f, 0.92f, new Color(0.18f, 0.36f, 0.46f), 0.35f);
            Material matTeal = MakeMat("P5_Teal", new Color(0.12f, 0.48f, 0.52f), 0f, 0.15f, Color.black, 0f);
            Material matMustard = MakeMat("P5_Mustard", new Color(0.88f, 0.68f, 0.18f), 0f, 0.15f, Color.black, 0f);
            Material matCoral = MakeMat("P5_Coral", new Color(0.86f, 0.36f, 0.32f), 0f, 0.15f, Color.black, 0f);
            Material matGreen = MakeMat("P5_LeafGreen", new Color(0.16f, 0.44f, 0.20f), 0f, 0.15f, Color.black, 0f);
            Material matGreenLight = MakeMat("P5_LeafLight", new Color(0.26f, 0.56f, 0.26f), 0f, 0.15f, Color.black, 0f);
            Material matTerracotta = MakeMat("P5_Terracotta", new Color(0.62f, 0.32f, 0.20f), 0f, 0.2f, Color.black, 0f);
            Material matRain = MakeRainMat();

            // ---- 5) AudioSystem + EnvironmentSystem
            var audioRoot = new GameObject(AudioRootName);
            var audio = audioRoot.AddComponent<AudioDirector>();
            audio.manager = mgr;

            var envRoot = new GameObject(EnvRootName);
            var env = envRoot.AddComponent<DayNightWeather>();
            env.manager = mgr;
            env.sun = sun;
            env.hud = hud;
            env.audioDirector = audio;
            env.rainMaterial = matRain;
            env.autoAdvance = true;
            env.autoWeather = true;
            env.timeOfDay = 8f;
            env.weather = DayNightWeather.Sunny;

            // ---- 6) interior lights
            Light[] lights = BuildLights();
            env.interiorLights = lights;

            // ---- 7) upgrade world visuals
            var visuals = BuildUpgradeVisuals(mgr, matLed, matBulb, matScreen, matSolar, matCream, matWhite, matDark, matGold, matGlass, matTeal, matMustard, matCoral, matGreen, matGreenLight, matTerracotta);

            // ---- 8) home system + zones
            var homeRoot = new GameObject(HomeRootName);
            var home = homeRoot.AddComponent<HomeController>();
            home.manager = mgr;
            home.env = env;
            home.area = am;
            home.toast = UnityEngine.Object.FindFirstObjectByType<HudToast>();

            Transform zonesParent = GameObject.Find("Zones") != null ? GameObject.Find("Zones").transform : homeRoot.transform;
            AreaZone bedZone = BuildHomeZone(zonesParent, BedZoneId, BedZoneCenter, BedZoneRadius, SleepPrompt, "SLEEP", "home_sleep", 15);
            AreaZone pcZone = BuildHomeZone(zonesParent, HomePcZoneId, HomePcZoneCenter, HomePcZoneRadius, HomePcPrompt, "OPEN", "home_computer", 15);

            var list = new List<AreaZone>();
            if (am.zones != null)
            {
                foreach (var z in am.zones)
                {
                    if (z == null) continue;
                    if (z.zoneId == BedZoneId || z.zoneId == HomePcZoneId) continue;
                    if (!list.Contains(z)) list.Add(z);
                }
            }
            list.Add(bedZone);
            list.Add(pcZone);
            am.zones = list.ToArray();
            if (ui != null) ui.homeComputerAction = "home_computer";

            // ---- 9) HUD clock pill
            Text clockText = BuildClockPill(canvas, hud);

            // ---- 10) save
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, Phase3Setup.GameScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int zoneCount = 0; foreach (var z in am.zones) if (z != null) zoneCount++;
            Debug.Log("PHASE5_SETUP_OK saved=" + saved + " zones=" + zoneCount + " lights=" + lights.Length + " visualBindings=" + visuals.BindingCount +
                      " env=" + (env != null) + " audio=" + (audio != null) + " home=" + (home != null) + " clock=" + (clockText != null) +
                      " sun=" + (sun != null) + " ui=" + (ui != null) + " rainMat=" + (matRain != null) + " audio=[" + audioReport + "]");
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE5_SETUP_FAILED " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    // ================================================================ helpers
    static void DestroyIfExists(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) UnityEngine.Object.DestroyImmediate(go);
    }

    // ================================================================ audio
    static string ConfigureAudio()
    {
        if (!Directory.Exists(AudioResDir)) throw new Exception("Audio folder missing: " + AudioResDir + " (run Blender/scripts/phase5_audio.py first)");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string[] names = { "bgm_shop", "sfx_click", "sfx_register", "sfx_doorbell", "sfx_success", "sfx_error", "sfx_upgrade", "sfx_day", "sfx_rain_loop" };
        string[] exts = { "ogg", "wav", "wav", "wav", "wav", "wav", "wav", "wav", "wav" };
        var report = new List<string>();
        for (int i = 0; i < names.Length; i++)
        {
            string path = AudioResDir + "/" + names[i] + "." + exts[i];
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null)
            {
                // make sure the file is imported before configuring it
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ai = AssetImporter.GetAtPath(path) as AudioImporter;
            }
            if (ai == null) throw new Exception("AudioImporter missing for " + path);
            bool isBgm = names[i] == "bgm_shop";
            bool isLoopSfx = names[i] == "sfx_rain_loop";
            var s = ai.defaultSampleSettings;
            s.loadType = isBgm ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = isBgm ? 0.45f : (isLoopSfx ? 0.55f : 0.6f);
            s.preloadAudioData = !isBgm;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !isBgm;
            ai.loadInBackground = isBgm;
            ai.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new Exception("AudioClip failed to import: " + path);
            report.Add(names[i] + "=" + clip.length.ToString("F2") + "s");
        }
        AssetDatabase.SaveAssets();
        return string.Join(" ", report.ToArray());
    }

    // ================================================================ materials
    static Material MakeMat(string name, Color baseCol, float metallic, float smoothness, Color emission, float emissionStrength)
    {
        string path = ArtDir + "/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) throw new Exception("URP Lit shader not found");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        mat.SetColor("_BaseColor", baseCol);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
        bool emissive = emissionStrength > 0.001f;
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission * emissionStrength);
            if (mat.HasProperty("_EmissionStrength")) mat.SetFloat("_EmissionStrength", 1f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material MakeRainMat()
    {
        string path = ArtDir + "/P5_RainStreak.mat";
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) throw new Exception("Rain particle shader not found");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(1f, 1f, 1f, 1f));
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ================================================================ interior lights
    static Light[] BuildLights()
    {
        var root = new GameObject(LightsRootName);
        var list = new List<Light>();
        Color shopCol = new Color(1.0f, 0.93f, 0.82f);
        Color homeCol = new Color(1.0f, 0.82f, 0.62f);
        Color coolCol = new Color(0.95f, 0.97f, 1.0f);

        // shop (Blender PL_Shop_* -> Unity (-x, z, -y))
        AddLight(root.transform, list, "PL_Shop_1", new Vector3(-38.5f, 4.25f, -16.0f), shopCol, 2.1f, 10f);
        AddLight(root.transform, list, "PL_Shop_2", new Vector3(-45.0f, 4.25f, -16.5f), shopCol, 2.2f, 10f);
        AddLight(root.transform, list, "PL_Shop_3", new Vector3(-51.5f, 4.25f, -16.0f), shopCol, 2.1f, 10f);
        AddLight(root.transform, list, "PL_Shop_4", new Vector3(-45.0f, 4.25f, -21.8f), shopCol, 2.2f, 10f);
        AddLight(root.transform, list, "PL_Shop_5", new Vector3(-52.5f, 3.8f, -14.2f), shopCol, 1.6f, 8f);
        AddLight(root.transform, list, "PL_Shop_6", new Vector3(-37.8f, 4.55f, -27.3f), coolCol, 1.8f, 10f);
        AddLight(root.transform, list, "PL_Shop_7", new Vector3(-49.0f, 4.55f, -27.3f), coolCol, 1.8f, 10f);

        // home
        AddLight(root.transform, list, "PL_House_Living", new Vector3(61.0f, 3.05f, -43.4f), homeCol, 1.9f, 7.5f);
        AddLight(root.transform, list, "PL_House_Bedroom", new Vector3(64.2f, 3.05f, -52.2f), homeCol, 2.2f, 8.5f);
        AddLight(root.transform, list, "PL_House_Kitchen", new Vector3(52.1f, 3.05f, -43.2f), coolCol, 1.7f, 6.5f);
        AddLight(root.transform, list, "PL_House_Bath", new Vector3(52.2f, 3.05f, -48.0f), coolCol, 1.4f, 5.5f);
        AddLight(root.transform, list, "PL_House_Study", new Vector3(52.4f, 3.05f, -53.3f), homeCol, 1.7f, 6.5f);
        AddLight(root.transform, list, "PL_House_Porch", new Vector3(58.2f, 2.55f, -38.7f), homeCol, 1.5f, 6f);

        // warehouse
        AddLight(root.transform, list, "PL_Warehouse_Office1", new Vector3(128.0f, 3.15f, 17.6f), coolCol, 1.6f, 7f);
        AddLight(root.transform, list, "PL_Warehouse_Office2", new Vector3(126.2f, 2.65f, 15.7f), coolCol, 1.3f, 6f);
        AddLight(root.transform, list, "PL_Warehouse_1", new Vector3(123.5f, 5.4f, 24.0f), coolCol, 2.6f, 13f);
        AddLight(root.transform, list, "PL_Warehouse_2", new Vector3(114.0f, 5.4f, 23.0f), coolCol, 2.6f, 13f);
        AddLight(root.transform, list, "PL_Warehouse_3", new Vector3(123.5f, 5.4f, 36.0f), coolCol, 2.6f, 13f);
        AddLight(root.transform, list, "PL_Warehouse_4", new Vector3(113.5f, 5.4f, 36.0f), coolCol, 2.6f, 13f);
        AddLight(root.transform, list, "PL_Warehouse_Dock", new Vector3(115.5f, 4.3f, 12.4f), homeCol, 1.8f, 9f);

        return list.ToArray();
    }

    static void AddLight(Transform parent, List<Light> list, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var li = go.AddComponent<Light>();
        li.type = LightType.Point;
        li.color = color;
        li.intensity = intensity;
        li.range = range;
        li.shadows = LightShadows.None;
        li.renderMode = LightRenderMode.Auto;
        try { li.lightmapBakeType = LightmapBakeType.Realtime; } catch (Exception) { }
        li.enabled = false;   // DayNightWeather enables interior lights at night / in rain
        list.Add(li);
    }

    // ================================================================ upgrade visuals
    static UpgradeVisuals BuildUpgradeVisuals(ShopManager mgr, Material matLed, Material matBulb, Material matScreen, Material matSolar,
        Material matCream, Material matWhite, Material matDark, Material matGold, Material matGlass, Material matTeal, Material matMustard,
        Material matCoral, Material matGreen, Material matGreenLight, Material matTerracotta)
    {
        var root = new GameObject(VisualsRootName);
        var comp = root.AddComponent<UpgradeVisuals>();
        comp.manager = mgr;
        var bindings = new List<UpgradeVisuals.Binding>();

        // ---------------- 1) LED Glow Signboard: emissive frame + bulbs + facade light around the main sign
        var led = NewGroup(root.transform, UpgradeCatalog.LedSignboard);
        led.transform.localPosition = new Vector3(-45f, 4.09f, -10.62f);
        float zb = 0.05f;
        Prim(PrimitiveType.Cube, "LedTopBar", led.transform, new Vector3(0f, 0.67f, zb), Vector3.zero, new Vector3(21.5f, 0.11f, 0.09f), matLed);
        Prim(PrimitiveType.Cube, "LedBottomBar", led.transform, new Vector3(0f, -0.67f, zb), Vector3.zero, new Vector3(21.5f, 0.11f, 0.09f), matLed);
        Prim(PrimitiveType.Cube, "LedLeftBar", led.transform, new Vector3(-10.80f, 0f, zb), Vector3.zero, new Vector3(0.11f, 1.45f, 0.09f), matLed);
        Prim(PrimitiveType.Cube, "LedRightBar", led.transform, new Vector3(10.80f, 0f, zb), Vector3.zero, new Vector3(0.11f, 1.45f, 0.09f), matLed);
        for (int i = -5; i <= 5; i++)
            Prim(PrimitiveType.Sphere, "LedBulb", led.transform, new Vector3(i * 1.92f, 0.67f, zb + 0.07f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.13f), matBulb);
        AddPointLight(led.transform, "LedGlowLight", new Vector3(0f, -0.15f, 1.7f), new Color(1.0f, 0.74f, 0.42f), 4.2f, 16f);
        bindings.Add(Bind(UpgradeCatalog.LedSignboard, led));

        // ---------------- 2) Air-Conditioned Showroom: 2 outdoor units on the east wall + 2 indoor split units
        var ac = NewGroup(root.transform, UpgradeCatalog.AcComfort);
        for (int i = 0; i < 2; i++)
        {
            float z = i == 0 ? -17.0f : -21.5f;
            Prim(PrimitiveType.Cube, "AcOutdoor_" + i, ac.transform, new Vector3(-33.78f, 2.45f, z), Vector3.zero, new Vector3(0.38f, 0.74f, 1.05f), matCream);
            Prim(PrimitiveType.Cube, "AcGrille_" + i, ac.transform, new Vector3(-33.57f, 2.45f, z), Vector3.zero, new Vector3(0.04f, 0.52f, 0.66f), matDark);
            Prim(PrimitiveType.Cube, "AcFeet_" + i, ac.transform, new Vector3(-33.78f, 2.02f, z), Vector3.zero, new Vector3(0.42f, 0.10f, 1.10f), matDark);
        }
        Prim(PrimitiveType.Cube, "AcIndoorWest", ac.transform, new Vector3(-55.70f, 4.42f, -20.0f), Vector3.zero, new Vector3(0.22f, 0.30f, 1.0f), matWhite);
        Prim(PrimitiveType.Cube, "AcIndoorEast", ac.transform, new Vector3(-34.30f, 4.42f, -20.0f), Vector3.zero, new Vector3(0.22f, 0.30f, 1.0f), matWhite);
        Prim(PrimitiveType.Cube, "AcVentWest", ac.transform, new Vector3(-55.58f, 4.32f, -20.0f), Vector3.zero, new Vector3(0.04f, 0.06f, 0.82f), matDark);
        Prim(PrimitiveType.Cube, "AcVentEast", ac.transform, new Vector3(-34.42f, 4.32f, -20.0f), Vector3.zero, new Vector3(0.04f, 0.06f, 0.82f), matDark);
        bindings.Add(Bind(UpgradeCatalog.AcComfort, ac));

        // ---------------- 3) Premium Display Racks: two lit glass display pedestals just inside the entrance
        var racks = NewGroup(root.transform, UpgradeCatalog.PremiumRacks);
        float[] rackX = { -37.9f, -44.1f };
        for (int i = 0; i < rackX.Length; i++)
        {
            float x = rackX[i];
            Prim(PrimitiveType.Cube, "RackBase_" + i, racks.transform, new Vector3(x, 0.63f, -13.3f), Vector3.zero, new Vector3(0.62f, 0.86f, 0.52f), matDark);
            Prim(PrimitiveType.Cube, "RackCase_" + i, racks.transform, new Vector3(x, 1.37f, -13.3f), Vector3.zero, new Vector3(0.56f, 0.62f, 0.46f), matGlass);
            Prim(PrimitiveType.Cube, "RackTop_" + i, racks.transform, new Vector3(x, 1.72f, -13.3f), Vector3.zero, new Vector3(0.62f, 0.06f, 0.52f), matBulb);
            Prim(PrimitiveType.Cube, "RackPhone_" + i, racks.transform, new Vector3(x, 1.35f, -13.055f), Vector3.zero, new Vector3(0.22f, 0.40f, 0.035f), matDark);
            Prim(PrimitiveType.Cube, "RackScreen_" + i, racks.transform, new Vector3(x, 1.35f, -13.03f), Vector3.zero, new Vector3(0.17f, 0.34f, 0.014f), matScreen);
        }
        bindings.Add(Bind(UpgradeCatalog.PremiumRacks, racks));

        // ---------------- 4) Rooftop Solar Panels: 9 tilted panels on the shop roof (roof top y ~ 5.28)
        var solar = NewGroup(root.transform, UpgradeCatalog.SolarRoof);
        float[] solarZ = { -15.5f, -18.8f, -22.1f };
        float[] solarX = { -50.6f, -47.3f, -44.0f };
        int pn = 0;
        for (int r = 0; r < solarZ.Length; r++)
        {
            for (int c = 0; c < solarX.Length; c++)
            {
                Prim(PrimitiveType.Cube, "SolarPanel_" + pn, solar.transform, new Vector3(solarX[c], 5.62f, solarZ[r]), new Vector3(20f, 0f, 0f), new Vector3(2.4f, 0.07f, 1.55f), matSolar);
                Prim(PrimitiveType.Cube, "SolarRail_" + pn, solar.transform, new Vector3(solarX[c], 5.39f, solarZ[r]), Vector3.zero, new Vector3(2.2f, 0.10f, 0.12f), matDark);
                pn++;
            }
        }
        Prim(PrimitiveType.Cube, "SolarInverter", solar.transform, new Vector3(-34.25f, 2.2f, -14.6f), Vector3.zero, new Vector3(0.24f, 0.5f, 0.36f), matCream);
        Prim(PrimitiveType.Cube, "SolarInverterLed", solar.transform, new Vector3(-34.12f, 2.28f, -14.6f), Vector3.zero, new Vector3(0.02f, 0.06f, 0.16f), matGreenLight);
        bindings.Add(Bind(UpgradeCatalog.SolarRoof, solar));

        // ---------------- 5) Pro Billing Counter: card reader + thermal printer + barcode scanner on the counter (top y ~ 1.29)
        var billing = NewGroup(root.transform, UpgradeCatalog.BillingPro);
        Prim(PrimitiveType.Cube, "ProCardReader", billing.transform, new Vector3(-52.30f, 1.315f, -14.30f), Vector3.zero, new Vector3(0.09f, 0.05f, 0.16f), matDark);
        Prim(PrimitiveType.Cube, "ProCardScreen", billing.transform, new Vector3(-52.248f, 1.322f, -14.30f), Vector3.zero, new Vector3(0.012f, 0.030f, 0.10f), matScreen);
        Prim(PrimitiveType.Cube, "ProCardLed", billing.transform, new Vector3(-52.248f, 1.345f, -14.355f), Vector3.zero, new Vector3(0.012f, 0.010f, 0.028f), matGreenLight);
        Prim(PrimitiveType.Cube, "ProPrinter", billing.transform, new Vector3(-52.62f, 1.363f, -16.28f), Vector3.zero, new Vector3(0.24f, 0.145f, 0.20f), matCream);
        Prim(PrimitiveType.Cube, "ProPrinterLid", billing.transform, new Vector3(-52.62f, 1.447f, -16.28f), Vector3.zero, new Vector3(0.255f, 0.028f, 0.215f), matDark);
        Prim(PrimitiveType.Cube, "ProPrinterPaper", billing.transform, new Vector3(-52.62f, 1.508f, -16.28f), new Vector3(8f, 0f, 0f), new Vector3(0.055f, 0.09f, 0.012f), matWhite);
        Prim(PrimitiveType.Cube, "ProScanner", billing.transform, new Vector3(-52.55f, 1.338f, -15.10f), Vector3.zero, new Vector3(0.085f, 0.095f, 0.085f), matDark);
        Prim(PrimitiveType.Cube, "ProScannerWin", billing.transform, new Vector3(-52.55f, 1.392f, -15.10f), new Vector3(12f, 0f, 0f), new Vector3(0.055f, 0.014f, 0.055f), matScreen);
        bindings.Add(Bind(UpgradeCatalog.BillingPro, billing));

        // ---------------- 6) Cozy Home Makeover: cushions, floor lamp, plants, wall art, bed linen
        var make = NewGroup(root.transform, UpgradeCatalog.HomeMakeover);
        // floor lamp - living room front-east corner
        Vector3 lampPos = new Vector3(66.9f, 0.2f, -40.65f);
        Prim(PrimitiveType.Cylinder, "LampBase", make.transform, lampPos + new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.46f, 0.035f, 0.46f), matDark);
        Prim(PrimitiveType.Cylinder, "LampPole", make.transform, lampPos + new Vector3(0f, 0.80f, 0f), Vector3.zero, new Vector3(0.05f, 0.78f, 0.05f), matGold);
        Prim(PrimitiveType.Cylinder, "LampShade", make.transform, lampPos + new Vector3(0f, 1.66f, 0f), Vector3.zero, new Vector3(0.48f, 0.17f, 0.48f), matBulb);
        AddPointLight(make.transform, "LampLight", lampPos + new Vector3(0f, 1.58f, 0f), new Color(1.0f, 0.78f, 0.52f), 1.8f, 6.5f);
        // sofa cushions (sofa at Unity 63.4, 0.2, -42.45)
        Prim(PrimitiveType.Cube, "CushionA", make.transform, new Vector3(62.52f, 0.80f, -42.16f), new Vector3(-16f, 6f, 0f), new Vector3(0.38f, 0.34f, 0.13f), matMustard);
        Prim(PrimitiveType.Cube, "CushionB", make.transform, new Vector3(63.40f, 0.80f, -42.10f), new Vector3(-16f, -3f, 0f), new Vector3(0.38f, 0.34f, 0.13f), matCoral);
        Prim(PrimitiveType.Cube, "CushionC", make.transform, new Vector3(64.28f, 0.80f, -42.16f), new Vector3(-16f, -8f, 0f), new Vector3(0.38f, 0.34f, 0.13f), matTeal);
        // potted plants
        BuildPlant(make.transform, "PlantLiving", new Vector3(57.0f, 0.2f, -46.45f), matTerracotta, matGreen, matGreenLight);
        BuildPlant(make.transform, "PlantBedroom", new Vector3(66.95f, 0.2f, -55.75f), matTerracotta, matGreen, matGreenLight);
        // framed wall art on the living room partition wall (inner face x ~ 56.36, facing +x)
        BuildArt(make.transform, "ArtA", new Vector3(56.40f, 1.95f, -44.9f), 0.72f, 0.56f, matGold, matTeal);
        BuildArt(make.transform, "ArtB", new Vector3(56.40f, 1.86f, -42.4f), 0.60f, 0.48f, matGold, matCoral);
        // new bed linen: coral throw + fresh pillows (bed at Unity 66.55, 0.2, -52.5)
        Prim(PrimitiveType.Cube, "BedThrow", make.transform, new Vector3(66.0f, 0.745f, -52.5f), Vector3.zero, new Vector3(0.55f, 0.05f, 1.80f), matCoral);
        Prim(PrimitiveType.Cube, "BedThrowStripe", make.transform, new Vector3(66.32f, 0.748f, -52.5f), Vector3.zero, new Vector3(0.08f, 0.05f, 1.80f), matMustard);
        Prim(PrimitiveType.Cube, "BedPillowA", make.transform, new Vector3(67.12f, 0.83f, -52.95f), new Vector3(0f, 8f, 0f), new Vector3(0.48f, 0.13f, 0.62f), matCream);
        Prim(PrimitiveType.Cube, "BedPillowB", make.transform, new Vector3(67.12f, 0.83f, -52.05f), new Vector3(0f, -6f, 0f), new Vector3(0.48f, 0.13f, 0.62f), matTeal);
        bindings.Add(Bind(UpgradeCatalog.HomeMakeover, make));

        comp.bindings = bindings.ToArray();
        return comp;
    }

    static UpgradeVisuals.Binding Bind(string id, GameObject root)
    {
        return new UpgradeVisuals.Binding { id = id, root = root };
    }

    static GameObject NewGroup(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 euler, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);   // decorative only - never blocks the player or zones
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = localScale;
        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.On;
            rend.receiveShadows = true;
        }
        return go;
    }

    static void AddPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var li = go.AddComponent<Light>();
        li.type = LightType.Point;
        li.color = color;
        li.intensity = intensity;
        li.range = range;
        li.shadows = LightShadows.None;
        try { li.lightmapBakeType = LightmapBakeType.Realtime; } catch (Exception) { }
        li.enabled = true;
    }

    static void BuildPlant(Transform parent, string name, Vector3 floorPos, Material pot, Material leaf, Material leafLight)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        Prim(PrimitiveType.Cylinder, "Pot", g.transform, floorPos + new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(0.36f, 0.19f, 0.36f), pot);
        Prim(PrimitiveType.Cylinder, "Soil", g.transform, floorPos + new Vector3(0f, 0.385f, 0f), Vector3.zero, new Vector3(0.31f, 0.02f, 0.31f), leafLight);
        Prim(PrimitiveType.Sphere, "LeavesA", g.transform, floorPos + new Vector3(0f, 0.78f, 0f), Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), leaf);
        Prim(PrimitiveType.Sphere, "LeavesB", g.transform, floorPos + new Vector3(0.10f, 1.04f, -0.04f), Vector3.zero, new Vector3(0.40f, 0.42f, 0.40f), leafLight);
        Prim(PrimitiveType.Sphere, "LeavesC", g.transform, floorPos + new Vector3(-0.14f, 0.98f, 0.06f), Vector3.zero, new Vector3(0.34f, 0.36f, 0.34f), leaf);
    }

    static void BuildArt(Transform parent, string name, Vector3 pos, float w, float h, Material frame, Material canvas)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        Prim(PrimitiveType.Cube, "Frame", g.transform, pos, Vector3.zero, new Vector3(0.05f, h, w), frame);
        Prim(PrimitiveType.Cube, "Art", g.transform, pos + new Vector3(0.032f, 0.03f, -0.04f), Vector3.zero, new Vector3(0.022f, h - 0.14f, w - 0.14f), canvas);
        Prim(PrimitiveType.Cube, "ArtStripe", g.transform, pos + new Vector3(0.045f, 0.03f, -0.04f), Vector3.zero, new Vector3(0.02f, 0.07f, w - 0.16f), frame);
    }

    // ================================================================ home zones
    static AreaZone BuildHomeZone(Transform parent, string id, Vector3 center, float radius, string prompt, string button, string action, int priority)
    {
        var go = new GameObject("Zone_" + id);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var sc = go.AddComponent<SphereCollider>();
        sc.radius = radius;
        sc.isTrigger = true;
        var z = go.AddComponent<AreaZone>();
        z.zoneId = id;
        z.areaTitle = "";
        z.titlePriority = 0;
        z.prompt = prompt;
        z.buttonText = button;
        z.priority = priority;
        z.teleportPosition = Vector3.zero;
        z.teleportYaw = 0f;
        z.action = action;
        return z;
    }

    // ================================================================ HUD clock pill
    static Text BuildClockPill(Canvas canvas, GameHUD hud)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui_round.png");
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = canvas.transform as RectTransform;

        var pillGo = new GameObject("ClockPill", typeof(RectTransform));
        pillGo.layer = 5;
        pillGo.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)pillGo.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -26f);
        rt.sizeDelta = new Vector2(430f, 64f);
        var img = pillGo.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.color = new Color(0.055f, 0.07f, 0.11f, 0.80f);
        img.raycastTarget = false;

        var txtGo = new GameObject("ClockText", typeof(RectTransform));
        txtGo.layer = 5;
        txtGo.transform.SetParent(pillGo.transform, false);
        var trt = (RectTransform)txtGo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.pivot = new Vector2(0.5f, 0.5f);
        trt.offsetMin = new Vector2(12f, 0f); trt.offsetMax = new Vector2(-12f, 0f);
        var t = txtGo.AddComponent<Text>();
        t.font = font;
        t.text = "08:00  \u2022  Sunny  \u2022  Day";
        t.fontSize = 24;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;

        // keep the pill below the fade overlay
        if (hud != null && hud.fadeImage != null)
        {
            int fadeIdx = hud.fadeImage.transform.GetSiblingIndex();
            pillGo.transform.SetSiblingIndex(fadeIdx);
        }
        hud.clockText = t;
        return t;
    }
}
