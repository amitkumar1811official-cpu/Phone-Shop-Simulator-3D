// Phase 1 - imports IndianTown.fbx, rebuilds every material as URP/Lit from the
// Blender manifest (IndianTown_materials.json), builds the TownPreview scene and
// renders verification screenshots into Docs/Phase1/unity_import.
//
// Batch usage:
//   Unity.exe -batchmode -projectPath <proj> -executeMethod TownImportSetup.ImportAndSetup -quit -logFile <log>
//   Unity.exe -batchmode -projectPath <proj> -executeMethod TownImportSetup.RenderPreviews -quit -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class TownImportSetup
{
    const string TownDir = "Assets/Town";
    const string ModelPath = TownDir + "/Models/IndianTown.fbx";
    const string MaterialsDir = TownDir + "/Materials";
    const string TexturesDir = TownDir + "/Textures";
    const string DataDir = TownDir + "/Data";
    const string ManifestPath = DataDir + "/IndianTown_materials.json";
    const string ScenePath = "Assets/Scenes/TownPreview.unity";

    [Serializable]
    class MatEntry
    {
        public string name;
        public float[] baseColor;
        public float roughness;
        public float metallic;
        public float[] emissionColor;
        public float emissionStrength;
        public float alpha;
        public string image;
        public string sourcePath;
        public string imageBasename;
        public bool usesImageAlpha;
        public bool billboard;
    }

    [Serializable]
    class MatManifest
    {
        public MatEntry[] materials;
        public string[] missingImages;
    }

    // ------------------------------------------------------------------ utils
    static string ProjectRoot
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..")); }
    }

    static string PreviewOutDir
    {
        get { return Path.Combine(ProjectRoot, "Docs", "Phase1", "unity_import"); }
    }

    static void EnsureDir(string assetDir)
    {
        if (!Directory.Exists(assetDir)) Directory.CreateDirectory(assetDir);
    }

    // ------------------------------------------------------------ entry points
    public static void ImportAndSetup()
    {
        try
        {
            EnsureDir(MaterialsDir);
            EnsureDir(TexturesDir);
            EnsureDir(DataDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CopyTextures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var manifest = JsonUtility.FromJson<MatManifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.materials == null)
                throw new Exception("cannot parse " + ManifestPath);
            Debug.Log("TOWN_MANIFEST materials=" + manifest.materials.Length +
                      " missingImages=" + (manifest.missingImages == null ? 0 : manifest.missingImages.Length));

            var mats = CreateMaterials(manifest);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ImportModel(mats);
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            VerifyScene();

            try { RenderPreviewsInternal(); }
            catch (Exception e) { Debug.LogError("TOWN_PREVIEWS_FAILED " + e); }

            Debug.Log("TOWN_IMPORT_OK");
        }
        catch (Exception e)
        {
            Debug.LogError("TOWN_IMPORT_FAILED " + e);
            EditorApplication.Exit(1);
        }
    }

    public static void RenderPreviews()
    {
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RenderPreviewsInternal();
            Debug.Log("TOWN_PREVIEWS_OK");
        }
        catch (Exception e)
        {
            Debug.LogError("TOWN_PREVIEWS_FAILED " + e);
            EditorApplication.Exit(1);
        }
    }

    // ---------------------------------------------------------------- textures
    static void CopyTextures()
    {
        var manifest = JsonUtility.FromJson<MatManifest>(File.ReadAllText(ManifestPath));
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // basename -> source
        int copied = 0, conflicts = 0, skipped = 0;
        foreach (var e in manifest.materials)
        {
            if (string.IsNullOrEmpty(e.sourcePath) || string.IsNullOrEmpty(e.imageBasename)) continue;
            if (!File.Exists(e.sourcePath)) { skipped++; Debug.LogWarning("TOWN_TEX_MISSING " + e.name + " " + e.sourcePath); continue; }
            string bn = e.imageBasename;
            string prev;
            if (seen.TryGetValue(bn, out prev))
            {
                if (!string.Equals(Path.GetFullPath(prev), Path.GetFullPath(e.sourcePath), StringComparison.OrdinalIgnoreCase))
                {
                    conflicts++;
                    Debug.LogWarning("TOWN_TEX_CONFLICT " + bn + " " + prev + " vs " + e.sourcePath);
                }
                continue;
            }
            seen[bn] = e.sourcePath;
            string dst = Path.Combine(TexturesDir, bn);
            File.Copy(e.sourcePath, dst, true);
            copied++;
        }
        Debug.Log("TOWN_TEXTURES copied=" + copied + " conflicts=" + conflicts + " skipped=" + skipped);
    }

    // --------------------------------------------------------------- materials
    static float[] Arr(float[] a, int n, float def)
    {
        var r = new float[n];
        for (int i = 0; i < n; i++) r[i] = (a != null && i < a.Length) ? a[i] : def;
        return r;
    }

    static void ConfigureLit(Material m, bool transparent, bool alphaClip, bool doubleSided)
    {
        m.SetFloat("_Surface", transparent ? 1f : 0f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
        m.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
        m.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", 1f);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", transparent ? 10f : 1f);
        m.SetFloat("_ZWrite", transparent ? 0f : 1f);
        m.SetFloat("_Cull", doubleSided ? 0f : 2f);
        m.SetFloat("_ReceiveShadows", 1f);
        m.SetOverrideTag("RenderType", transparent ? "Transparent" : (alphaClip ? "TransparentCutout" : "Opaque"));
        m.SetOverrideTag("Queue", transparent ? "Transparent" : (alphaClip ? "AlphaTest" : "Geometry"));
        if (transparent)
        {
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else if (alphaClip)
        {
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        else
        {
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.Geometry;
        }
        // no lightmap / detail / parallax / normal keywords in this town
        m.DisableKeyword("_NORMALMAP");
        m.DisableKeyword("_PARALLAXMAP");
        m.DisableKeyword("_DETAIL_MULX2");
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.DisableKeyword("_SPECGLOSSMAP");
        m.DisableKeyword("_OCCLUSIONMAP");
    }

    static Dictionary<string, Material> CreateMaterials(MatManifest manifest)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader");
        if (lit == null) throw new Exception("URP/Lit shader not found");
        var result = new Dictionary<string, Material>(StringComparer.Ordinal);
        int nTex = 0, nTransparent = 0, nEmission = 0, nClip = 0;
        foreach (var e in manifest.materials)
        {
            string path = MaterialsDir + "/" + e.name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != lit) m.shader = lit;
            m.name = e.name;

            Texture2D tex = null;
            if (!string.IsNullOrEmpty(e.imageBasename))
            {
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + e.imageBasename);
                if (tex == null)
                {
                    // tolerate extension case / stem match
                    string stem = Path.GetFileNameWithoutExtension(e.imageBasename);
                    string found = Directory.Exists(TexturesDir)
                        ? Directory.GetFiles(TexturesDir, stem + ".*").FirstOrDefault(f => !f.EndsWith(".meta"))
                        : null;
                    if (found != null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(found.Replace('\\', '/'));
                }
                if (tex == null) Debug.LogWarning("TOWN_MAT_TEX_MISSING " + e.name + " " + e.imageBasename);
            }

            bool isBillboard = e.billboard || e.name.IndexOf("billboard", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isGlass = e.name == "CAR_Glass" || e.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0;
            float alpha = (e.alpha > 0f && e.alpha <= 1f) ? e.alpha : 1f;
            bool transparent = isGlass || (alpha < 0.98f);
            bool alphaClip = isBillboard || e.usesImageAlpha && !isGlass;

            var bc = Arr(e.baseColor, 4, 1f);
            Color baseColor = tex != null
                ? new Color(1f, 1f, 1f, alpha)
                : new Color(Mathf.Clamp01(bc[0]), Mathf.Clamp01(bc[1]), Mathf.Clamp01(bc[2]), Mathf.Clamp01(alpha));
            if (isGlass)
            {
                baseColor = new Color(0.05f, 0.075f, 0.10f, 0.62f);
            }
            m.SetColor("_BaseColor", baseColor);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
                nTex++;
            }
            else
            {
                m.SetTexture("_BaseMap", null);
            }
            float smooth = Mathf.Clamp01(1f - e.roughness);
            if (isGlass) smooth = 0.9f;
            if (isBillboard) smooth = 0.1f;
            m.SetFloat("_Metallic", isGlass ? 0.1f : Mathf.Clamp01(e.metallic));
            m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", isBillboard ? 0f : 1f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", isBillboard ? 0f : 1f);
            m.SetFloat("_WorkflowMode", 1f);
            m.SetFloat("_Cutoff", isBillboard ? 0.36f : 0.5f);

            // emission
            var em = Arr(e.emissionColor, 3, 0f);
            float es = e.emissionStrength;
            if (es > 0.001f && (em[0] + em[1] + em[2]) > 0.001f)
            {
                m.SetColor("_EmissionColor", new Color(em[0] * es, em[1] * es, em[2] * es, 1f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionStrength")) m.SetFloat("_EmissionStrength", 1f);
                nEmission++;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            bool doubleSided = isBillboard || e.name.StartsWith("USER_Oak_Leaves");
            ConfigureLit(m, transparent, alphaClip, doubleSided);
            if (isBillboard) nClip++;
            if (transparent) nTransparent++;
            EditorUtility.SetDirty(m);
            result[e.name] = m;
        }
        Debug.Log("TOWN_MATERIALS total=" + result.Count + " textured=" + nTex + " transparent=" + nTransparent +
                  " emission=" + nEmission + " alphaClip=" + nClip);
        return result;
    }

    // ------------------------------------------------------------------ import
    static string NormalizeName(string n)
    {
        if (n == null) return "";
        n = Regex.Replace(n, @"\s*\(Instance\)\s*$", "");
        n = Regex.Replace(n, @"\.\d{3}$", "");
        return n.Trim();
    }

    static void ImportModel(Dictionary<string, Material> mats)
    {
        var imp = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (imp == null) throw new Exception("ModelImporter missing for " + ModelPath);

        // embedded material names currently known to Unity (before remap)
        var embedded = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>()
            .Select(m => m.name).Distinct().ToList();
        Debug.Log("TOWN_IMPORTED_MATERIALS " + embedded.Count + " -> " + string.Join(",", embedded.OrderBy(x => x).ToArray()));

        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.None;
        imp.importBlendShapes = false;
        imp.importVisibility = false;
        imp.isReadable = false;
        imp.meshCompression = ModelImporterMeshCompression.Off;
        imp.optimizeMeshPolygons = true;
        imp.optimizeMeshVertices = true;
        imp.weldVertices = true;
        imp.importNormals = ModelImporterNormals.Import;
        imp.importTangents = ModelImporterTangents.None;
        imp.generateSecondaryUV = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;

        int remapped = 0, unmapped = 0;
        var unmappedNames = new List<string>();
        foreach (var en in embedded)
        {
            string norm = NormalizeName(en);
            Material mat;
            if (mats.TryGetValue(en, out mat) || mats.TryGetValue(norm, out mat))
            {
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), en), mat);
                remapped++;
            }
            else
            {
                unmapped++;
                unmappedNames.Add(en);
            }
        }
        Debug.Log("TOWN_REMAP remapped=" + remapped + " unmapped=" + unmapped +
                  (unmappedNames.Count > 0 ? " unmappedNames=" + string.Join(",", unmappedNames.ToArray()) : ""));

        imp.SaveAndReimport();
        Debug.Log("TOWN_REIMPORTED");
    }

    // ------------------------------------------------------------------- scene
    static void AddSkyAndLighting()
    {
        var skyShader = Shader.Find("Skybox/Procedural");
        Material sky = null;
        if (skyShader != null)
        {
            string skyPath = MaterialsDir + "/Sky_Town.mat";
            sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, skyPath); }
            else if (sky.shader != skyShader) sky.shader = skyShader;
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 1.0f);
            sky.SetColor("_SkyTint", new Color(0.50f, 0.62f, 0.80f, 1f));
            sky.SetColor("_GroundColor", new Color(0.44f, 0.40f, 0.34f, 1f));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.92f) * 1.1f;
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.61f, 0.58f) * 1.0f;
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.25f) * 1.0f;
        RenderSettings.fog = false;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.6f;

        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.955f, 0.86f);
        sun.intensity = 1.45f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.82f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;
        sunGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
        RenderSettings.sun = sun;
    }

    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (prefab == null) throw new Exception("prefab not found at " + ModelPath);
        var town = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        town.name = "IndianTown";
        town.transform.position = Vector3.zero;
        town.transform.rotation = Quaternion.identity;
        town.transform.localScale = Vector3.one;

        // static flags for batching / culling on every mesh object
        int staticMarked = 0;
        foreach (var mr in town.GetComponentsInChildren<MeshRenderer>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(mr.gameObject,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            staticMarked++;
        }
        Debug.Log("TOWN_STATIC marked=" + staticMarked);

        AddSkyAndLighting();

        // main camera looks at the hero shop from the main street
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 48f;
        cam.nearClipPlane = 0.25f;
        cam.farClipPlane = 900f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        camGo.AddComponent<AudioListener>();
        var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
        cd.renderPostProcessing = false;
        cd.antialiasing = AntialiasingMode.None;
        cd.renderShadows = true;
        cd.requiresDepthTexture = false;
        cd.requiresColorTexture = false;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("TOWN_SCENE_SAVED " + ScenePath);
    }

    // ------------------------------------------------------------ verification
    static void MeasureTown(GameObject town, out Bounds bounds, out int renderers, out int tris, out int verts, out int markers)
    {
        bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        renderers = 0; tris = 0; verts = 0; markers = 0;
        foreach (var t in town.GetComponentsInChildren<Transform>(true))
        {
            if (t == town.transform) continue;
            if (t.GetComponent<Renderer>() == null && t.GetComponent<Light>() == null && t.GetComponent<Camera>() == null)
                markers++;
        }
        foreach (var mf in town.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mf.sharedMesh == null) continue;
            renderers++;
            if (first) { bounds = mr.bounds; first = false; } else bounds.Encapsulate(mr.bounds);
            var mesh = mf.sharedMesh;
            verts += mesh.vertexCount;
            for (int s = 0; s < mesh.subMeshCount; s++)
                tris += (int)(mesh.GetIndexCount(s) / 3);
        }
    }

    static void VerifyScene()
    {
        var town = GameObject.Find("IndianTown");
        if (town == null) throw new Exception("IndianTown not found in scene");
        Bounds b; int renderers, tris, verts, markers;
        MeasureTown(town, out b, out renderers, out tris, out verts, out markers);
        Debug.Log(string.Format("TOWN_VERIFY renderers={0} tris={1} verts={2} markers={3} boundsCenter={4} boundsSize={5}",
            renderers, tris, verts, markers, b.center.ToString("F1"), b.size.ToString("F1")));

        // halo bounds of the landmark buildings to detect the FBX axis mapping
        foreach (var key in new[] { "WARE_", "HOUSE_", "SHOP_", "MALL_", "CAR_", "TREE3D_" })
        {
            Bounds kb = new Bounds(); bool kfirst = true; int cnt = 0;
            foreach (var mr in town.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.name.StartsWith(key)) continue;
                cnt++;
                if (kfirst) { kb = mr.bounds; kfirst = false; } else kb.Encapsulate(mr.bounds);
            }
            Debug.Log(string.Format("TOWN_GROUP {0,-10} renderers={1,-4} center={2} size={3}", key, cnt,
                cnt > 0 ? kb.center.ToString("F1") : "-", cnt > 0 ? kb.size.ToString("F1") : "-"));
        }

        // material audit
        var bad = new List<string>();
        var used = new Dictionary<string, int>();
        int nullSlots = 0, totalSlots = 0;
        foreach (var mr in town.GetComponentsInChildren<MeshRenderer>(true))
        {
            foreach (var m in mr.sharedMaterials)
            {
                totalSlots++;
                if (m == null) { nullSlots++; bad.Add(mr.name + ":<null>"); continue; }
                string p = AssetDatabase.GetAssetPath(m);
                used[m.name] = (used.ContainsKey(m.name) ? used[m.name] : 0) + 1;
                if (!p.StartsWith(MaterialsDir)) bad.Add(mr.name + ":" + m.name + "@" + p);
            }
        }
        Debug.Log("TOWN_MAT_AUDIT slots=" + totalSlots + " null=" + nullSlots + " distinct=" + used.Count +
                  " outsideLibrary=" + bad.Count + (bad.Count > 0 ? " sample=" + string.Join(" | ", bad.Take(8).ToArray()) : ""));

        // sample materials
        foreach (var n in new[] { "USER_Oak_Leaves", "USER_Oak_Trunk", "CAR_Body_sedan", "CAR_Glass", "CAR_Optics", "sign_hero_shop", "emit_warm" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/" + n + ".mat");
            if (m == null) { Debug.Log("TOWN_MATSAMPLE " + n + " <missing asset>"); continue; }
            var t = m.GetTexture("_BaseMap");
            Debug.Log(string.Format("TOWN_MATSAMPLE {0} shader={1} tex={2} color={3} queue={4} clip={5} cull={6} emis={7} kws={8}",
                n, m.shader.name, t != null ? t.name + "(" + t.width + "x" + t.height + ")" : "none",
                m.GetColor("_BaseColor").ToString("F2"), m.renderQueue,
                m.GetFloat("_AlphaClip"), m.GetFloat("_Cull"), m.GetColor("_EmissionColor").ToString("F2"),
                string.Join("+", m.shaderKeywords)));
        }

        // car / tree samples
        foreach (var mr in town.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr.name == "TREE3D_Bazaar_01" || mr.name == "TREE3D_Park_01" || mr.name == "TREE3D_House_01" ||
                mr.name.StartsWith("CAR_MALL_") && !loggedCar)
            {
                var mf = mr.GetComponent<MeshFilter>();
                Debug.Log(string.Format("TOWN_SAMPLE {0} center={1} size={2} mats={3}", mr.name, mr.bounds.center.ToString("F2"),
                    mr.bounds.size.ToString("F2"), string.Join(",", mr.sharedMaterials.Select(x => x != null ? x.name : "null").ToArray())));
                if (mr.name.StartsWith("CAR_")) loggedCar = true;
            }
        }
    }
    static bool loggedCar = false;

    // ---------------------------------------------------------------- previews
    struct Shot
    {
        public string name; public Vector3 pos; public Vector3 target; public float lens; public bool aerial;
        public Shot(string n, Vector3 p, Vector3 t, float l, bool a) { name = n; pos = p; target = t; lens = l; aerial = a; }
    }

    // positions in Blender coordinates (x east, y north, z up) - same cameras as render_previews.py
    static readonly Shot[] Shots =
    {
        new Shot("aerial",        new Vector3(40f, -235f, 205f),  new Vector3(-10f, -4f, 0f),   28f, true),
        new Shot("main_street",   new Vector3(86f, -3.6f, 6f),    new Vector3(28f, 13.5f, 5f),  26f, false),
        new Shot("hero_shop",     new Vector3(45f, -6.5f, 4.2f),  new Vector3(45.5f, 12.5f, 5.2f), 26f, false),
        new Shot("market_row",    new Vector3(-64f, -4.5f, 5f),   new Vector3(-42f, 13f, 4.6f), 24f, false),
        new Shot("house",         new Vector3(-33.5f, 32.8f, 12.5f), new Vector3(-58f, 44.5f, 3.4f), 26f, false),
        new Shot("warehouse",     new Vector3(-116.5f, 1f, 5.5f), new Vector3(-116.5f, -16f, 5.2f), 24f, false),
        new Shot("mall",          new Vector3(50f, -3f, 7f),      new Vector3(50f, -25f, 6f),   24f, false),
        new Shot("park",          new Vector3(-20f, -76f, 36f),   new Vector3(-43f, -44f, 1.5f), 28f, true),
        new Shot("park_street",   new Vector3(-36f, -38f, 3.2f),  new Vector3(-54f, -47f, 2.8f), 24f, false),
        new Shot("parking",       new Vector3(64f, -97f, 38f),    new Vector3(86f, -42f, 1f),   28f, true),
        new Shot("east_side",     new Vector3(76f, -8f, 24f),     new Vector3(118f, 12f, 6f),   24f, true),
        new Shot("north_apts",    new Vector3(-94f, 92f, 26f),    new Vector3(-118f, 50f, 9f),  26f, true),
        new Shot("south_apts",    new Vector3(-78f, -96f, 26f),   new Vector3(-120f, -54f, 9f), 26f, true),
    };

    // FBX axis mapping Blender -> Unity, detected from the imported town bounds
    static bool mapFlipX = false;
    static bool mapFlipZ = true; // Unity.z = -Blender.y when true

    static void DetectMapping()
    {
        var town = GameObject.Find("IndianTown");
        if (town == null) return;
        Bounds kb = new Bounds(); bool first = true;
        foreach (var mr in town.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!mr.name.StartsWith("WARE_")) continue;
            if (first) { kb = mr.bounds; first = false; } else kb.Encapsulate(mr.bounds);
        }
        if (first) return;
        // warehouse in Blender is around x[-132..-102] y[-42..-14]
        mapFlipX = kb.center.x > 0f;
        mapFlipZ = kb.center.z > 0f;
        Debug.Log(string.Format("TOWN_MAPPING wareCenter={0} => Unity(x,y,z)=({1}x, z, {2}y)", kb.center.ToString("F1"),
            mapFlipX ? "-" : "+", mapFlipZ ? "-" : "+"));
    }

    static Vector3 ToUnity(Vector3 b)
    {
        return new Vector3(mapFlipX ? -b.x : b.x, b.z, mapFlipZ ? -b.y : b.y);
    }

    static void RenderPreviewsInternal()
    {
        if (GameObject.Find("IndianTown") == null)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DetectMapping();
        EnsureDir(PreviewOutDir);
        var town = GameObject.Find("IndianTown");
        const int W = 1280, H = 720;
        foreach (var s in Shots)
        {
            Vector3 pos = ToUnity(s.pos);
            Vector3 tgt = ToUnity(s.target);
            var go = new GameObject("PreviewCam_" + s.name);
            var cam = go.AddComponent<Camera>();
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation((tgt - pos).normalized, Vector3.up);
            float hfov = 2f * Mathf.Atan(18f / s.lens);
            cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(hfov * 0.5f) / ((float)W / H)) * Mathf.Rad2Deg;
            cam.nearClipPlane = s.aerial ? 1.0f : 0.25f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.92f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = true;
            var cd = go.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = false;
            cd.antialiasing = AntialiasingMode.None;
            cd.renderShadows = true;
            cd.requiresDepthTexture = false;
            cd.requiresColorTexture = false;

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            rt.Create();
            cam.targetTexture = rt;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            byte[] png = tex.EncodeToPNG();
            string outPath = Path.Combine(PreviewOutDir, "unity_" + s.name + ".png");
            File.WriteAllBytes(outPath, png);
            // brightness check
            var px = tex.GetPixels32();
            long sum = 0; int nonBlack = 0;
            for (int i = 0; i < px.Length; i += 37) { int lum = px[i].r + px[i].g + px[i].b; sum += lum; if (lum > 24) nonBlack++; }
            int samples = (px.Length + 36) / 37;
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log(string.Format("TOWN_PREVIEW {0} -> {1} cam={2} tgt={3} meanLum={4:F1} nonBlack={5:P0}",
                s.name, outPath, pos.ToString("F1"), tgt.ToString("F1"), (double)sum / samples, (double)nonBlack / samples));
            UnityEngine.Object.DestroyImmediate(go);
        }
        Debug.Log("TOWN_PREVIEWS_DONE count=" + Shots.Length + " dir=" + PreviewOutDir);
    }
}
