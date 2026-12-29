// Phase 2 - player import (JakePlayer.fbx with Idle/Walk clips), URP player materials,
// town colliders (real MeshColliders for enterables + simplified box/capsule proxies),
// third-person camera, touch UI and enter/exit zones. Builds Assets/Scenes/Game.unity.
//
// Batch usage:
//   Unity.exe -batchmode -projectPath <proj> -executeMethod Phase2Setup.SetupAll -quit -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Phase2Setup
{
    public const string PlayerDir = "Assets/Characters/Player";
    public const string PlayerModelPath = PlayerDir + "/Models/JakePlayer.fbx";
    public const string PlayerTexDir = PlayerDir + "/Textures";
    public const string PlayerMatDir = PlayerDir + "/Materials";
    public const string PlayerAnimDir = PlayerDir + "/Animations";
    public const string ControllerPath = PlayerAnimDir + "/PlayerAnimator.controller";
    public const string GameScenePath = "Assets/Scenes/Game.unity";
    public const string SourceScenePath = "Assets/Scenes/TownPreview.unity";
    public const string CollisionDataPath = "Assets/Town/Data/TownCollision.json";
    public const string UiDir = "Assets/UI";

    public const int LayerWorld = 6;
    public const int LayerPlayer = 7;

    static string RepoRoot { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..")); } }

    [Serializable] class BoxEntry { public string n; public string k; public float[] min; public float[] max; }
    [Serializable] class TreeEntry { public string n; public float x; public float y; }
    [Serializable] class CollData { public BoxEntry[] boxes; public TreeEntry[] trees; }

    // ================================================================ entry
    public static void SetupAll()
    {
        try
        {
            CopySourceAssets();
            ConfigurePlayerTextures();
            ImportPlayerModel();
            FixPlayerFaceMaterials();   // eyelash / hair cards: bake opacity into alpha + enable URP alpha clip
            EnsureLayers();
            ConfigureOrientation();
            BuildGameScene();
            Debug.Log("PHASE2_SETUP_OK");
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE2_SETUP_FAILED " + e);
            EditorApplication.Exit(1);
        }
    }

    // Menu: Phone Shop > Fix Player Face Materials (run this in the open Editor;
    // applies only the eyelash/hair alpha-clip fix, no scene rebuild).
    [MenuItem("Phone Shop/Fix Player Face Materials")]
    public static void FixPlayerFaceMaterials()
    {
        try
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new Exception("URP Lit shader not found");
            var texFiles = Directory.GetFiles(Path.Combine(Application.dataPath, PlayerTexDir.Substring("Assets/".Length)))
                .Select(f => f.Replace('\\', '/')).ToList();
            int fixedCount = 0;
            foreach (var entry in new[] { Tuple.Create("Std_Eyelash", true), Tuple.Create("Classic_Taper", false), Tuple.Create("Classic_Taper_Scalp", false) })
            {
                string matName = entry.Item1;
                bool eyelash = entry.Item2;
                string matPath = PlayerMatDir + "/Player_" + matName + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { Debug.LogWarning("PHASE2_FACE_FIX_MISSING_MAT " + matPath); continue; }
                Texture2D baked = BakeAlphaTexture(matName, matName + "_Diffuse", texFiles);
                if (baked == null) { Debug.LogWarning("PHASE2_FACE_FIX_BAKE_FAIL " + matName); continue; }
                if (mat.shader != lit) mat.shader = lit;
                mat.SetTexture("_BaseMap", baked);
                mat.SetTexture("_MainTex", baked);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", eyelash ? 0.35f : 0.5f);
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
                EditorUtility.SetDirty(mat);
                fixedCount++;
                Debug.Log("PHASE2_FACE_FIX_MAT " + matName + " alphaClip=1 cutoff=" + (eyelash ? "0.35" : "0.5") + " tex=" + baked.name);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PHASE2_FACE_FIX_OK fixed=" + fixedCount + "/3");
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE2_FACE_FIX_FAILED " + e);
        }
    }

    static void EnsureDir(string assetDir)
    {
        if (!Directory.Exists(assetDir)) Directory.CreateDirectory(assetDir);
    }

    // 16:9 landscape game view (NOT portrait): Android rotates between LandscapeLeft / LandscapeRight only.
    static void ConfigureOrientation()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.useAnimatedAutorotation = true;
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE2_ORIENTATION default=" + PlayerSettings.defaultInterfaceOrientation +
            " portrait=" + PlayerSettings.allowedAutorotateToPortrait +
            " portraitUD=" + PlayerSettings.allowedAutorotateToPortraitUpsideDown +
            " landscapeLeft=" + PlayerSettings.allowedAutorotateToLandscapeLeft +
            " landscapeRight=" + PlayerSettings.allowedAutorotateToLandscapeRight +
            " osAutorotate=" + PlayerSettings.useAnimatedAutorotation);
    }

    static string FindRepoFile(string relative)
    {
        string p = Path.Combine(RepoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(p)) throw new Exception("source file missing: " + p);
        return p;
    }

    // ============================================================ copy assets
    static void CopySourceAssets()
    {
        EnsureDir(PlayerDir); EnsureDir(PlayerDir + "/Models"); EnsureDir(PlayerTexDir); EnsureDir(PlayerMatDir);
        EnsureDir(PlayerAnimDir); EnsureDir(UiDir);

        // textures
        string texSrc = Path.Combine(RepoRoot, "Models", "player-jake", "textures");
        int nTex = 0;
        if (Directory.Exists(texSrc))
        {
            foreach (var f in Directory.GetFiles(texSrc))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpeg" && ext != ".jpg") continue;
                File.Copy(f, Path.Combine(Application.dataPath, PlayerTexDir.Substring("Assets/".Length), Path.GetFileName(f)), true);
                nTex++;
            }
        }
        else Debug.LogWarning("PHASE2_TEX_SRC_MISSING " + texSrc);

        File.Copy(FindRepoFile("Models/player-jake/build/JakePlayer.fbx"), Path.Combine(Application.dataPath, PlayerModelPath.Substring("Assets/".Length)), true);
        File.Copy(FindRepoFile("Blender/exports/TownCollision.json"), Path.Combine(Application.dataPath, CollisionDataPath.Substring("Assets/".Length)), true);

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("PHASE2_COPIED textures=" + nTex + " model=" + PlayerModelPath + " collision=" + CollisionDataPath);
    }

    static void ConfigurePlayerTextures()
    {
        int changed = 0, total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PlayerTexDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            total++;
            bool dirty = false;
            if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
            if (ti.anisoLevel != 2) { ti.anisoLevel = 2; dirty = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (dirty) { ti.SaveAndReimport(); changed++; }
        }
        Debug.Log("PHASE2_TEXTURES total=" + total + " reconfigured=" + changed);
    }

    // ================================================================= model
    static string NormMatName(string n)
    {
        if (n == null) return "";
        n = Regex.Replace(n, @"\s*\(Instance\)\s*$", "");
        n = Regex.Replace(n, @"\.\d{3}$", "");
        return n.Trim();
    }

    static void ImportPlayerModel()
    {
        var imp = AssetImporter.GetAtPath(PlayerModelPath) as ModelImporter;
        if (imp == null) throw new Exception("ModelImporter missing for " + PlayerModelPath);

        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = false;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importAnimation = true;
        imp.animationType = ModelImporterAnimationType.Generic;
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
        imp.SaveAndReimport();

        // inspect embedded materials + takes
        var embedded = AssetDatabase.LoadAllAssetsAtPath(PlayerModelPath).OfType<Material>().Select(m => m.name).Distinct().ToList();
        Debug.Log("PHASE2_PLAYER_EMBEDDED_MATS " + embedded.Count + ": " + string.Join(",", embedded.ToArray()));
        var defaults = imp.defaultClipAnimations;
        Debug.Log("PHASE2_PLAYER_TAKES " + defaults.Length + ": " + string.Join(",", defaults.Select(c => c.name + "(" + c.takeName + ")").ToArray()));

        // URP materials
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) throw new Exception("URP Lit shader not found");
        var created = new Dictionary<string, Material>(StringComparer.Ordinal);
        int remapped = 0, texBound = 0;
        var texFiles = Directory.GetFiles(Path.Combine(Application.dataPath, PlayerTexDir.Substring("Assets/".Length)))
            .Select(f => f.Replace('\\', '/')).ToList();

        foreach (string raw in embedded)
        {
            string name = NormMatName(raw);
            string assetName = "Player_" + Regex.Replace(name, @"[^A-Za-z0-9_]", "_");
            string matPath = PlayerMatDir + "/" + assetName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != lit) mat.shader = lit;
            mat.name = assetName;

            // texture lookup
            string diffName = name + "_Diffuse";
            if (name == "lambert4") diffName = "PantsFabric_Diffuse";
            else if (name == "lambert5") diffName = "Waistband_Diffuse";
            else if (name == "lambert3SG") diffName = "lambert3SG_Diffuse";
            string texPath = texFiles.FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), diffName, StringComparison.OrdinalIgnoreCase));
            Texture2D tex = !string.IsNullOrEmpty(texPath)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(texPath.Substring(texPath.IndexOf("Assets/", StringComparison.Ordinal))) : null;
            if (tex != null) texBound++;

            bool hair = name.IndexOf("Classic_Taper", StringComparison.OrdinalIgnoreCase) >= 0;
            bool eyelash = name.IndexOf("Eyelash", StringComparison.OrdinalIgnoreCase) >= 0;
            // Eyelash / hair-card meshes are alpha-cutout shells: their <name>_Opacity
            // grayscale mask must become the _BaseMap alpha, otherwise URP renders the
            // whole shell opaque (solid black streak over the eyes, hair band on forehead).
            bool needsAlphaClip = eyelash || hair;
            if (needsAlphaClip && tex != null)
            {
                Texture2D baked = BakeAlphaTexture(name, diffName, texFiles);
                if (baked != null) tex = baked;
                else needsAlphaClip = false;
            }
            bool eye = name.IndexOf("Std_Eye", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Cornea", StringComparison.OrdinalIgnoreCase) >= 0;
            bool skin = name.IndexOf("Skin", StringComparison.OrdinalIgnoreCase) >= 0;
            float smooth = 0.18f;
            if (skin) smooth = 0.28f;
            if (hair) smooth = 0.32f;
            if (eye) smooth = 0.72f;
            if (name.IndexOf("Teeth", StringComparison.OrdinalIgnoreCase) >= 0) smooth = 0.45f;
            if (name.IndexOf("Shoe", StringComparison.OrdinalIgnoreCase) >= 0 || name == "Sole") smooth = 0.35f;

            mat.SetColor("_BaseColor", tex != null ? Color.white : new Color(0.62f, 0.48f, 0.40f, 1f));
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", needsAlphaClip ? 1f : 0f);
            mat.SetFloat("_Cutoff", eyelash ? 0.35f : 0.5f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_Cull", (hair || eyelash) ? 0f : 2f);
            mat.SetFloat("_ReceiveShadows", 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (needsAlphaClip) mat.EnableKeyword("_ALPHATEST_ON");
            else mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_NORMALMAP");
            mat.EnableKeyword("_EMISSION"); // stay off visually
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(mat);

            created[raw] = mat;
            if (tex == null) Debug.LogWarning("PHASE2_PLAYER_MAT_NOTEX " + name + " (looked for " + diffName + ")");
        }

        // remap + clips
        int remapOk = 0;
        foreach (var kv in created)
        {
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            remapOk++;
        }
        var clipsIn = imp.defaultClipAnimations;
        var newClips = new List<ModelImporterClipAnimation>();
        foreach (var c in clipsIn)
        {
            string low = (c.name + " " + c.takeName).ToLowerInvariant();
            string clipName = low.Contains("walk") ? "Walk" : (low.Contains("idle") ? "Idle" : c.name);
            c.name = clipName;
            c.loopTime = true;
            c.loopPose = true;
            c.loop = true;
            newClips.Add(c);
        }
        imp.clipAnimations = newClips.ToArray();
        imp.SaveAndReimport();

        // verify
        var matsAfter = AssetDatabase.LoadAllAssetsAtPath(PlayerModelPath).OfType<Material>().ToList();
        var clipsAfter = AssetDatabase.LoadAllAssetsAtPath(PlayerModelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
        Debug.Log("PHASE2_PLAYER_IMPORT mats=" + created.Count + " remapped=" + remapOk + " texBound=" + texBound +
                  " embeddedAfter=" + matsAfter.Count + " clips=" + string.Join(",", clipsAfter.Select(c => c.name + "[" + c.length.ToString("F2") + "s]").ToArray()));
        if (clipsAfter.Count < 2) Debug.LogWarning("PHASE2_PLAYER_CLIPS_MISSING expected Idle+Walk");
        if (matsAfter.Count > 0) Debug.LogWarning("PHASE2_PLAYER_EMBEDDED_LEFT " + string.Join(",", matsAfter.Select(m => m.name).ToArray()));

        BuildAnimator(clipsAfter);
    }

    // Bakes <name>_Diffuse + <name>_Opacity (grayscale JPEGs have no alpha channel) into
    // <diffName>_Alpha.png with the opacity mask in the alpha channel, for URP alpha clipping.
    static Texture2D BakeAlphaTexture(string matName, string diffName, List<string> texFiles)
    {
        string diffPath = texFiles.FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), diffName, StringComparison.OrdinalIgnoreCase));
        string opPath = texFiles.FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), matName + "_Opacity", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrEmpty(diffPath) || string.IsNullOrEmpty(opPath))
        {
            Debug.LogWarning("PHASE2_PLAYER_ALPHA_BAKE_SKIP " + matName + " diff=" + (diffPath ?? "<missing>") + " opacity=" + (opPath ?? "<missing>"));
            return null;
        }

        string outAssetPath = PlayerTexDir + "/" + diffName + "_Alpha.png";
        string outAbsPath = Path.Combine(Application.dataPath, outAssetPath.Substring("Assets/".Length));

        Texture2D diffTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Texture2D opTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Texture2D outTex = null;
        try
        {
            if (!diffTex.LoadImage(File.ReadAllBytes(diffPath)) || !opTex.LoadImage(File.ReadAllBytes(opPath)))
            {
                Debug.LogWarning("PHASE2_PLAYER_ALPHA_BAKE_DECODE_FAIL " + matName);
                return null;
            }
            int outW = Mathf.Min(1024, diffTex.width);
            int outH = Mathf.Min(1024, diffTex.height);
            outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            var px = new Color32[outW * outH];
            for (int y = 0; y < outH; y++)
            {
                float v = (y + 0.5f) / outH;
                for (int x = 0; x < outW; x++)
                {
                    float u = (x + 0.5f) / outW;
                    Color c = diffTex.GetPixelBilinear(u, v);
                    Color o = opTex.GetPixelBilinear(u, v);
                    float a = (o.r + o.g + o.b) / 3f;
                    px[y * outW + x] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            outTex.SetPixels32(px);
            outTex.Apply();
            File.WriteAllBytes(outAbsPath, outTex.EncodeToPNG());
        }
        finally
        {
            if (diffTex != null) UnityEngine.Object.DestroyImmediate(diffTex);
            if (opTex != null) UnityEngine.Object.DestroyImmediate(opTex);
            if (outTex != null) UnityEngine.Object.DestroyImmediate(outTex);
        }

        AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(outAssetPath) as TextureImporter;
        if (ti != null)
        {
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 2;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        var baked = AssetDatabase.LoadAssetAtPath<Texture2D>(outAssetPath);
        Debug.Log("PHASE2_PLAYER_ALPHA_BAKED " + matName + " -> " + outAssetPath + " ok=" + (baked != null));
        return baked;
    }

    static void BuildAnimator(List<AnimationClip> clips)
    {
        var idle = clips.FirstOrDefault(c => c.name == "Idle");
        var walk = clips.FirstOrDefault(c => c.name == "Walk");
        if (idle == null || walk == null)
        {
            Debug.LogWarning("PHASE2_ANIMATOR_SKIPPED clips=" + string.Join(",", clips.Select(c => c.name).ToArray()));
            return;
        }
        if (File.Exists(Path.Combine(Application.dataPath, ControllerPath.Substring("Assets/".Length)))) AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle");
        sIdle.motion = idle;
        var sWalk = sm.AddState("Walk");
        sWalk.motion = walk;
        sWalk.speed = 1.12f;
        sm.defaultState = sIdle;
        var t1 = sIdle.AddTransition(sWalk);
        t1.hasExitTime = false; t1.hasFixedDuration = true; t1.duration = 0.14f; t1.exitTime = 0f;
        t1.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        var t2 = sWalk.AddTransition(sIdle);
        t2.hasExitTime = false; t2.hasFixedDuration = true; t2.duration = 0.16f; t2.exitTime = 1f;
        t2.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE2_ANIMATOR_OK idle=" + idle.length.ToString("F2") + "s walk=" + walk.length.ToString("F2") + "s path=" + ControllerPath);
    }

    // ================================================================ layers
    static void EnsureLayers()
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
        if (asset == null) throw new Exception("TagManager not found");
        var so = new SerializedObject(asset);
        var layers = so.FindProperty("layers");
        EnsureLayer(layers, LayerWorld, "World");
        EnsureLayer(layers, LayerPlayer, "Player");
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE2_LAYERS world=" + LayerMask.NameToLayer("World") + " player=" + LayerMask.NameToLayer("Player"));
    }

    static void EnsureLayer(SerializedProperty layers, int idx, string name)
    {
        var el = layers.GetArrayElementAtIndex(idx);
        if (string.IsNullOrEmpty(el.stringValue)) el.stringValue = name;
        else if (el.stringValue != name) Debug.LogWarning("PHASE2_LAYER_CONFLICT idx=" + idx + " existing=" + el.stringValue + " wanted=" + name);
    }

    // =============================================================== sprites
    static Sprite CreateOrLoadShapeSprite(string name, int size, int radius, bool circle)
    {
        string assetPath = UiDir + "/" + name + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null) return existing;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d;
                if (circle)
                {
                    float dx = x + 0.5f - half, dy = y + 0.5f - half;
                    d = half - 0.75f - Mathf.Sqrt(dx * dx + dy * dy);
                }
                else
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - 0.75f - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - 0.75f - radius);
                    float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    d = -sd;
                }
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(d + 0.5f) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length)), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteBorder = circle ? Vector4.zero : new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
        s.spritePixelsPerUnit = 100f;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    // ============================================================ build scene
    static bool IsAnyPrefix(string n, params string[] prefixes)
    {
        for (int i = 0; i < prefixes.Length; i++) if (n.StartsWith(prefixes[i])) return true;
        return false;
    }

    static bool NeedsInteriorMeshCollider(string n)
    {
        if (n.StartsWith("SHOP_"))
            return !IsAnyPrefix(n, "SHOP_Ceiling", "SHOP_Roof", "SHOP_RoofDetails", "SHOP_RoofHoarding", "SHOP_SignBoard", "SHOP_Posters", "SHOP_Lighting", "SHOP_Fascia", "SHOP_Parapet");
        if (n.StartsWith("HOUSE_"))
            // HOUSE_Exterior = decorative stone plinth / terracotta bands + AC units. The plinth band runs
            // continuously across the front wall (incl. the front door) and would seal the doorway; the real
            // envelope is HOUSE_Shell, so exterior trim gets no collider.
            return !IsAnyPrefix(n, "HOUSE_Roof", "HOUSE_RoofDetails", "HOUSE_Parapet", "HOUSE_Lighting", "HOUSE_Exterior");
        if (n.StartsWith("WARE_"))
            // WARE_Exterior = blue/white dado bands + corner pilasters. The dado band runs across the whole front
            // facade (incl. the roller-shutter opening) and blocks walking in; WARE_Shell carries the real envelope.
            return !IsAnyPrefix(n, "WARE_Ceiling", "WARE_Roof", "WARE_Lights", "WARE_OfficeLights", "WARE_Sign", "WARE_FloorMarks", "WARE_Exterior");
        if (n.StartsWith("WALK_")) return true;
        return IsAnyPrefix(n,
            "SHOPS_MarketRow_Forecourt", "SHOPS_SouthRow_Forecourt", "MALL_Base", "HOSP_Base", "HOSP_Forecourt",
            "BUSSTOP_Slab", "AUTOSTAND_Slab", "AUTOSTAND_Approach", "SCH_Plinth", "MALLPARK_Slab", "MALLPARK_Walkway",
            "PARK_Plaza", "PARK_Paths", "PARK_Lawn");
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
    }

    static void BuildGameScene()
    {
        var scene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, GameScenePath);

        var town = GameObject.Find("IndianTown");
        if (town == null) throw new Exception("IndianTown not found in " + SourceScenePath);

        // ---- layers
        int townRenderers = 0;
        foreach (var r in town.GetComponentsInChildren<Renderer>(true)) { r.gameObject.layer = LayerWorld; townRenderers++; }

        // ---- remove any previous Phase 2 objects (idempotent re-run)
        foreach (var n in new[] { "Colliders", "TreeColliders", "GameManager", "GameUI", "Zones", "EventSystem", "UI Camera", "Player", "GroundCollider", "WorldBounds" })
        {
            var old = GameObject.Find(n);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
        }
        var oldMain = GameObject.Find("Main Camera");

        // ---- interior mesh colliders (real geometry for enterables)
        int meshCols = 0, enterables = 0;
        var slabHits = new List<string>();
        foreach (var mf in town.GetComponentsInChildren<MeshFilter>(true))
        {
            string nm = mf.gameObject.name;
            if (!NeedsInteriorMeshCollider(nm)) continue;
            if (mf.sharedMesh == null) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
            meshCols++;
            if (nm.StartsWith("SHOP_") || nm.StartsWith("HOUSE_") || nm.StartsWith("WARE_")) enterables++;
            else slabHits.Add(nm);
        }
        Debug.Log("PHASE2_MESHCOLLIDERS total=" + meshCols + " enterableParts=" + enterables + " slabs=" + slabHits.Count +
                  " slabsSample=" + string.Join(",", slabHits.Take(24).ToArray()));

        // ---- ground + world bounds
        var ground = new GameObject("GroundCollider");
        ground.layer = LayerWorld;
        ground.transform.position = new Vector3(0f, 0.045f - 0.5f, 0f);
        var gbc = ground.AddComponent<BoxCollider>();
        gbc.size = new Vector3(340f, 1f, 232f);

        var bounds = new GameObject("WorldBounds");
        bounds.layer = LayerWorld;
        AddBox(bounds.transform, "B_W", new Vector3(-148f, 4f, 0f), new Vector3(1f, 8f, 196f));
        AddBox(bounds.transform, "B_E", new Vector3(148f, 4f, 0f), new Vector3(1f, 8f, 196f));
        AddBox(bounds.transform, "B_S", new Vector3(0f, 4f, -96f), new Vector3(300f, 8f, 1f));
        AddBox(bounds.transform, "B_N", new Vector3(0f, 4f, 96f), new Vector3(300f, 8f, 1f));

        // ---- proxy boxes / trees / cars from Blender
        var data = JsonUtility.FromJson<CollData>(File.ReadAllText(CollisionDataPath));
        if (data == null || data.boxes == null) throw new Exception("cannot parse " + CollisionDataPath);
        var colRoot = new GameObject("Colliders"); colRoot.layer = LayerWorld;
        int nBox = 0, nCar = 0;
        foreach (var b in data.boxes)
        {
            if (b.min == null || b.max == null || b.min.Length < 3 || b.max.Length < 3) continue;
            // Blender (x,y,z up) -> Unity (-x, z, -y)
            float x0 = -b.max[0], x1 = -b.min[0];
            float y0 = b.min[2], y1 = b.max[2];
            float z0 = -b.max[1], z1 = -b.min[1];
            // skip degenerate / below-ground
            if (x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f) continue;
            var go = new GameObject((b.k == "car" ? "Car_" : "Bx_") + (b.n ?? "x").Replace('/', '_'));
            go.layer = LayerWorld;
            go.transform.SetParent(colRoot.transform, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            if (b.k == "car") nCar++; else nBox++;
        }
        var treeRoot = new GameObject("TreeColliders"); treeRoot.layer = LayerWorld;
        int nTree = 0;
        if (data.trees != null)
        {
            foreach (var t in data.trees)
            {
                var go = new GameObject("Tree_" + t.n);
                go.layer = LayerWorld;
                go.transform.SetParent(treeRoot.transform, false);
                go.transform.position = new Vector3(-t.x, 0f, -t.y);
                var caps = go.AddComponent<CapsuleCollider>();
                caps.radius = 0.42f; caps.height = 3.6f; caps.center = new Vector3(0f, 1.8f, 0f); caps.direction = 1;
                nTree++;
            }
        }
        Debug.Log("PHASE2_PROXYCOLLIDERS boxes=" + nBox + " cars=" + nCar + " trees=" + nTree + " ground=1 bounds=4");

        // ---- camera (reuse Main Camera)
        if (oldMain == null) throw new Exception("Main Camera missing in town scene");
        var cam = oldMain.GetComponent<Camera>();
        cam.fieldOfView = 52f;
        cam.nearClipPlane = 0.15f;
        cam.farClipPlane = 700f;
        // single-camera setup: the Main Camera renders the world AND the Screen Space - Camera canvas (layer 5).
        // (A separate UI camera is unnecessary; URP does not composite a second Base camera over a render texture,
        // and Overlay-camera stacks skip UI when rendering to a RenderTexture.)
        cam.cullingMask = ~0;
        cam.allowHDR = false;
        cam.allowMSAA = true;
        var camData = oldMain.GetComponent<UniversalAdditionalCameraData>();
        if (camData == null) camData = oldMain.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = false;
        camData.antialiasing = AntialiasingMode.None;
        camData.renderShadows = true;
        camData.requiresDepthTexture = true;
        camData.requiresColorTexture = false;
        var camRig = oldMain.GetComponent<ThirdPersonCamera>();
        if (camRig == null) camRig = oldMain.AddComponent<ThirdPersonCamera>();
        camRig.collisionMask = 1 << LayerWorld;
        camRig.distance = 4.1f; camRig.pivotHeight = 1.42f;

        // ---- player
        var playerGo = new GameObject("Player");
        playerGo.layer = LayerPlayer;
        playerGo.transform.position = new Vector3(-41f, 0.15f, -3.6f);
        playerGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var cc = playerGo.AddComponent<CharacterController>();
        cc.radius = 0.28f; cc.height = 1.72f; cc.center = new Vector3(0f, 0.86f, 0f);
        cc.stepOffset = 0.32f; cc.slopeLimit = 46f; cc.skinWidth = 0.06f; cc.minMoveDistance = 0f;
        var pc = playerGo.AddComponent<PlayerController>();
        pc.cameraTransform = oldMain.transform;
        pc.followCamera = camRig;

        var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath);
        if (modelPrefab == null) throw new Exception("player prefab missing " + PlayerModelPath);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        model.name = "JakeModel";
        model.transform.position = Vector3.zero;
        model.transform.rotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        // measure bounds (world == local here)
        var rends = model.GetComponentsInChildren<Renderer>(true);
        bool hasB = false; Bounds mb = new Bounds();
        foreach (var r in rends) { if (!hasB) { mb = r.bounds; hasB = true; } else mb.Encapsulate(r.bounds); }
        if (!hasB) throw new Exception("player model has no renderers");
        var eye = rends.FirstOrDefault(r => r.gameObject.name.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0 && r.gameObject.name.IndexOf("Eyelash", StringComparison.OrdinalIgnoreCase) < 0);
        model.transform.SetParent(playerGo.transform, false);
        model.transform.localPosition = new Vector3(-mb.center.x, -mb.min.y, -mb.center.z);
        float eyeZ = eye != null ? eye.bounds.center.z - model.transform.position.z : 1f; // world-space eye z vs model origin z
        bool flip = eyeZ < 0f;
        model.transform.localRotation = flip ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        model.transform.localPosition = flip
            ? new Vector3(mb.center.x, -mb.min.y, mb.center.z)
            : new Vector3(-mb.center.x, -mb.min.y, -mb.center.z);

        var anim = model.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        pc.animator = anim;
        camRig.target = playerGo.transform;

        var pRends = model.GetComponentsInChildren<Renderer>(true);
        Bounds pb = new Bounds(); bool firstP = true;
        foreach (var r in pRends) { if (firstP) { pb = r.bounds; firstP = false; } else pb.Encapsulate(r.bounds); }
        Debug.Log(string.Format("PHASE2_PLAYER_PREFAB modelBoundsCenter={0} size={1} eyeFound={2} eyeWorldZ={3:F2} flipped={4} placedBoundsMin={5} placedBoundsMax={6} animatorOn={7} clips={8} mats={9}",
            mb.center.ToString("F2"), mb.size.ToString("F2"), eye != null, eyeZ, flip, pb.min.ToString("F2"), pb.max.ToString("F2"),
            anim.gameObject.name, anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "<none>",
            string.Join("/", pRends.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().ToArray())));

        // ---- canvas (rendered by the Main Camera itself; no second camera needed)
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        var esModule = esGo.AddComponent<InputSystemUIInputModule>();
        try
        {
            var mi = typeof(InputSystemUIInputModule).GetMethod("AssignDefaultActions", BindingFlags.Public | BindingFlags.Instance);
            if (mi != null) mi.Invoke(esModule, null);
            var ap = typeof(InputSystemUIInputModule).GetProperty("actionsAsset");
            object asset = ap != null ? ap.GetValue(esModule) : null;
            Debug.Log("PHASE2_EVENTSYSTEM assignedDefault=" + (mi != null) + " actionsAsset=" + (asset != null ? asset.ToString() : "<null>"));
        }
        catch (Exception ex) { Debug.LogWarning("PHASE2_EVENTSYSTEM_WARN " + ex.Message); }

        var ui = BuildUI(cam, out GameHUD hud, out TouchLookArea lookArea);
        Debug.Log("PHASE2_UI_CAMERA canvasCam=" + (cam != null ? cam.name : "<null>") + " camMask=" + cam.cullingMask + " planeDistance=" + 0.3f);

        // ---- zones
        var zones = BuildZones();
        var gm = new GameObject("GameManager");
        var am = gm.AddComponent<AreaManager>();
        am.player = pc;
        am.followCamera = camRig;
        am.zones = zones;
        hud.area = am;
        lookArea.cameraRig = camRig;

        // ---- save
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, GameScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScenePath, true) };
        var logo = PlayerSettings.defaultInterfaceOrientation;
        Debug.Log("PHASE2_SCENE_SAVED ok=" + saved + " path=" + GameScenePath + " zones=" + zones.Length + " uiRoots=" + ui.transform.childCount);
    }

    static void AddBox(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        go.layer = LayerWorld;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
    }

    // ------------------------------------------------------------------- UI
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool raycast, Image.Type type = Image.Type.Simple)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        img.type = type;
        if (type == Image.Type.Sliced) img.pixelsPerUnitMultiplier = 1f;
        return img;
    }

    static Text NewText(string name, Transform parent, Font font, string text, int size, Color color, TextAnchor align, bool bold, bool outline = false)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        if (outline)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.7f);
            o.effectDistance = new Vector2(1.6f, -1.6f);
        }
        return t;
    }

    static RectTransform BuildUI(Camera uiCam, out GameHUD hud, out TouchLookArea lookArea)
    {
        var circle = CreateOrLoadShapeSprite("ui_circle", 128, 0, true);
        var round = CreateOrLoadShapeSprite("ui_round", 128, 28, false);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) Debug.LogWarning("PHASE2_FONT_MISSING LegacyRuntime.ttf");

        var canvasGo = new GameObject("GameUI", typeof(RectTransform));
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCam;          // = Main Camera
        canvas.planeDistance = 0.3f;         // between near clip (0.15) and camera collision min distance (0.55)
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);   // 16:9 landscape reference canvas
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;
        canvasGo.AddComponent<GraphicRaycaster>();
        hud = canvasGo.AddComponent<GameHUD>();
        var root = (RectTransform)canvasGo.transform;

        Color navy = new Color(0.055f, 0.07f, 0.11f, 0.80f);
        Color orange = new Color(1.0f, 0.50f, 0.08f, 0.97f);

        // 1) full-screen invisible drag layer (mouse drag / touch drag camera orbit)
        var lookImg = NewImage("LookArea", root, circle, new Color(0f, 0f, 0f, 0f), true);
        Stretch((RectTransform)lookImg.transform);
        lookArea = lookImg.gameObject.AddComponent<TouchLookArea>();

        // 2) location pill (top center) - 1920x1080 reference units
        var pill = NewImage("LocationPill", root, round, navy, false, Image.Type.Sliced);
        Place((RectTransform)pill.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(380f, 68f));
        var locText = NewText("LocationText", pill.transform, font, "Bazaar", 30, Color.white, TextAnchor.MiddleCenter, true);
        Stretch((RectTransform)locText.transform);
        locText.rectTransform.offsetMin = new Vector2(20f, 0f);
        locText.rectTransform.offsetMax = new Vector2(-20f, 0f);

        // 3) hints / desktop prompt line
        var hint = NewText("HintText", root, font, "WASD / Arrows: walk   •   Drag mouse: look   •   E: door", 24,
            new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, false, true);
        Place((RectTransform)hint.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(1500f, 40f));

        // 4) joystick (bottom-left, mobile layout only)
        var joyImg = NewImage("Joystick", root, circle, new Color(0.06f, 0.08f, 0.13f, 0.44f), true);
        Place((RectTransform)joyImg.transform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(190f, 186f), new Vector2(250f, 250f));
        var ring = NewImage("Ring", joyImg.transform, circle, new Color(1f, 1f, 1f, 0.10f), false);
        Stretch((RectTransform)ring.transform);
        ring.rectTransform.offsetMin = new Vector2(9f, 9f);
        ring.rectTransform.offsetMax = new Vector2(-9f, -9f);
        var knob = NewImage("Knob", joyImg.transform, circle, new Color(1f, 1f, 1f, 0.92f), false);
        Place((RectTransform)knob.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
        var joy = joyImg.gameObject.AddComponent<TouchJoystick>();
        joy.baseRect = (RectTransform)joyImg.transform;
        joy.knob = (RectTransform)knob.transform;

        // 5) interact group (bottom-right, mobile layout only)
        var interactRoot = NewRect("InteractRoot", root);
        Stretch(interactRoot);
        var cg = interactRoot.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.interactable = false; cg.blocksRaycasts = false;

        // Column centre 205 units from the right edge of the 1920x1080 reference:
        // prompt pill 330 wide -> spans right-370..right-40, button 172 wide -> spans right-291..right-119, 18 gap.
        var promptPill = NewImage("PromptPill", interactRoot, round, navy, false, Image.Type.Sliced);
        Place((RectTransform)promptPill.transform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-205f, 296f), new Vector2(330f, 68f));
        var promptText = NewText("PromptText", promptPill.transform, font, "Enter Phone Shop", 27, Color.white, TextAnchor.MiddleCenter, true);
        Stretch((RectTransform)promptText.transform);
        promptText.rectTransform.offsetMin = new Vector2(14f, 0f);
        promptText.rectTransform.offsetMax = new Vector2(-14f, 0f);

        var btnImg = NewImage("InteractButton", interactRoot, circle, orange, true);
        Place((RectTransform)btnImg.transform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-205f, 158f), new Vector2(172f, 172f));
        var btn = btnImg.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
        var btnLabel = NewText("InteractLabel", btnImg.transform, font, "ENTER", 31, Color.white, TextAnchor.MiddleCenter, true, true);
        Stretch((RectTransform)btnLabel.transform);

        // 6) fade overlay (topmost)
        var fade = NewImage("Fade", root, null, new Color(0f, 0f, 0f, 0f), false);
        Stretch((RectTransform)fade.transform);

        hud.locationText = locText;
        hud.promptText = promptText;
        hud.buttonLabel = btnLabel;
        hud.hintText = hint;
        hud.interactGroup = cg;
        hud.interactButton = btn;
        hud.fadeImage = fade;
        hud.joystick = joy;
        return root;
    }

    // ----------------------------------------------------------------- zones
    static AreaZone[] BuildZones()
    {
        var parent = new GameObject("Zones");
        var list = new List<AreaZone>();

        list.Add(BoxZone(parent.transform, "shop_title", new Vector3(-45f, 2f, -20.5f), new Vector3(21.2f, 4f, 18.2f),
            "Phone Shop", 2, "", "", 0, Vector3.zero, 0f));
        list.Add(SphereZone(parent.transform, "shop_exit", new Vector3(-41f, 1f, -12.5f), 1.45f,
            "", 0, "Exit Phone Shop", "EXIT", 10, new Vector3(-41f, 0.32f, -8.4f), 0f));
        list.Add(SphereZone(parent.transform, "shop_enter", new Vector3(-41f, 1f, -8.6f), 2.1f,
            "", 0, "Enter Phone Shop", "ENTER", 10, new Vector3(-41f, 0.28f, -12.45f), 180f));

        list.Add(BoxZone(parent.transform, "home_title", new Vector3(58f, 2f, -48.2f), new Vector3(19.2f, 4f, 16.4f),
            "My Home", 2, "", "", 0, Vector3.zero, 0f));
        list.Add(SphereZone(parent.transform, "home_exit", new Vector3(58.2f, 1f, -41.3f), 1.35f,
            "", 0, "Exit Home", "EXIT", 10, new Vector3(57.9f, 0.32f, -36.0f), 0f));
        list.Add(SphereZone(parent.transform, "home_enter", new Vector3(57.9f, 1f, -36.0f), 2.25f,
            "", 0, "Enter Home", "ENTER", 10, new Vector3(58.2f, 0.28f, -41.45f), 180f));

        // NOTE: warehouse plot is at Blender y -42..-14  ->  Unity z +14..+42 (south side of town).
        // Outside apron is Unity z ~+11..+14, interior is +14..+42.
        list.Add(BoxZone(parent.transform, "ware_title", new Vector3(117f, 2f, 28f), new Vector3(29.2f, 4f, 27.2f),
            "Warehouse", 2, "", "", 0, Vector3.zero, 0f));
        list.Add(SphereZone(parent.transform, "ware_exit", new Vector3(115.5f, 1f, 16.4f), 2.2f,
            "", 0, "Exit Warehouse", "EXIT", 10, new Vector3(115.5f, 0.36f, 11.5f), 180f));
        list.Add(SphereZone(parent.transform, "ware_enter", new Vector3(115.5f, 1f, 11.7f), 2.4f,
            "", 0, "Enter Warehouse", "ENTER", 10, new Vector3(115.5f, 0.28f, 16.6f), 0f));

        return list.ToArray();
    }

    static AreaZone BoxZone(Transform parent, string id, Vector3 center, Vector3 size, string title, int titlePrio,
        string prompt, string button, int prio, Vector3 tp, float tpYaw)
    {
        var go = new GameObject("Zone_" + id);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size; bc.isTrigger = true;
        var z = go.AddComponent<AreaZone>();
        z.zoneId = id; z.areaTitle = title; z.titlePriority = titlePrio; z.prompt = prompt; z.buttonText = button;
        z.priority = prio; z.teleportPosition = tp; z.teleportYaw = tpYaw;
        return z;
    }

    static AreaZone SphereZone(Transform parent, string id, Vector3 center, float radius, string title, int titlePrio,
        string prompt, string button, int prio, Vector3 tp, float tpYaw)
    {
        var go = new GameObject("Zone_" + id);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var sc = go.AddComponent<SphereCollider>();
        sc.radius = radius; sc.isTrigger = true;
        var z = go.AddComponent<AreaZone>();
        z.zoneId = id; z.areaTitle = title; z.titlePriority = titlePrio; z.prompt = prompt; z.buttonText = button;
        z.priority = prio; z.teleportPosition = tp; z.teleportYaw = tpYaw;
        return z;
    }
}
