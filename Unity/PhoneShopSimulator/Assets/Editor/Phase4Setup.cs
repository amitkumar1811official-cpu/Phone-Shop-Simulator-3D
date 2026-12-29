// Phase 4 - installs customers + staff into Assets/Scenes/Game.unity:
//   * copies the user's 20-NPC pack rigged FBX (NPC_01..17) + textures into Assets/Resources/Customers,
//     configures importers for low-end Android (no embedded materials/animation, 1024 textures, no read/write)
//     and saves one URP/Lit material asset per NPC under Resources/Customers/Materials
//   * CustomerSystem root: CustomerDirector + BargainUI + HudToast
//   * Zone_serve_customer: inactive action zone at the counter (priority 20, "SERVE") registered in AreaManager.zones
//     (the Phase 3 shop_computer zone is preserved).
// Run AFTER Phase2Setup.SetupAll and Phase3Setup.SetupAll (Phase 2 rebuilds Game.unity from scratch):
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod Phase4Setup.SetupAll -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Phase4Setup
{
    public const string ResourcesDir = "Assets/Resources/Customers";
    public const string MaterialsDir = "Assets/Resources/Customers/Materials";
    public const string CustomerSystemName = "CustomerSystem";
    public const string ServeZoneId = "serve_customer";
    public const int NpcAssetCount = 17;

    [MenuItem("Phone Shop/Phase 4 - Install Customers & Staff")]
    public static void SetupAll()
    {
        try
        {
            string sceneAbs = Path.Combine(Application.dataPath, "..", Phase3Setup.GameScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + Phase3Setup.GameScenePath + " (run Phase2Setup + Phase3Setup first)");
            var scene = EditorSceneManager.OpenScene(Phase3Setup.GameScenePath, OpenSceneMode.Single);

            // ---- 1) NPC assets (FBX + texture + URP material)
            string assetReport = ImportNpcAssets();

            // ---- 2) clean any previous Phase 4 install (idempotent)
            var oldRoot = GameObject.Find(CustomerSystemName);
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);
            foreach (var z in UnityEngine.Object.FindObjectsByType<AreaZone>(FindObjectsSortMode.None))
            {
                if (z == null) continue;
                if (z.name == "Zone_" + ServeZoneId || z.zoneId == ServeZoneId) UnityEngine.Object.DestroyImmediate(z.gameObject);
            }
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            var am = UnityEngine.Object.FindFirstObjectByType<AreaManager>();
            var mgr = UnityEngine.Object.FindFirstObjectByType<ShopManager>();
            if (hud == null || am == null || mgr == null)
                throw new Exception("Missing scene refs hud=" + (hud != null) + " areaMgr=" + (am != null) + " shopMgr=" + (mgr != null));
            var canvas = hud.GetComponent<Canvas>();
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

            // ---- 3) CustomerSystem root
            var root = new GameObject(CustomerSystemName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            var director = root.AddComponent<CustomerDirector>();
            var bargain = root.AddComponent<BargainUI>();
            var toast = root.AddComponent<HudToast>();
            var zone = BuildServeZone(root.transform);

            director.manager = mgr;
            director.hud = hud;
            director.area = am;
            director.bargain = bargain;
            director.serveZone = zone;
            director.autoSpawn = true;
            director.maxActive = 3;
            director.initialSpawnDelay = 12f;
            director.minSpawnInterval = 14f;
            director.maxSpawnInterval = 22f;
            director.walkSpeed = 1.25f;
            director.leaveSpeed = 1.5f;
            director.cashierDelay = 1.2f;
            director.payDuration = 1.5f;
            director.simSpeed = 1f;

            bargain.director = director;
            bargain.manager = mgr;
            bargain.hud = hud;

            // ---- 4) register the serve zone WITHOUT dropping the Phase 3 shop_computer zone
            var list = new List<AreaZone>();
            if (am.zones != null)
            {
                foreach (var z in am.zones)
                {
                    if (z == null) continue;
                    if (z.zoneId == ServeZoneId || z.action == CustomerDirector.ServeAction) continue;
                    if (!list.Contains(z)) list.Add(z);
                }
            }
            bool hasComputer = false;
            foreach (var z in list) if (z != null && (z.zoneId == Phase3Setup.ComputerZoneId || z.action == Phase3Setup.ComputerZoneId)) hasComputer = true;
            if (!hasComputer)
            {
                var compGo = GameObject.Find("Zone_" + Phase3Setup.ComputerZoneId);
                if (compGo != null)
                {
                    var cz = compGo.GetComponent<AreaZone>();
                    if (cz != null) { list.Add(cz); hasComputer = true; }
                }
            }
            if (!hasComputer) throw new Exception("Phase 3 shop_computer zone missing - run Phase3Setup.SetupAll before Phase4Setup");
            list.Add(zone);
            am.zones = list.ToArray();

            // ---- 5) save scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, Phase3Setup.GameScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int zoneCount = 0; foreach (var z in am.zones) if (z != null) zoneCount++;
            Debug.Log("PHASE4_SETUP_OK saved=" + saved + " zones=" + zoneCount + " hasComputer=" + hasComputer +
                      " serveZone=" + zone.transform.position.ToString("F2") + " r=" + zone.GetComponent<SphereCollider>().radius +
                      " serveActive=" + zone.gameObject.activeSelf + " assets=[" + assetReport + "]");
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE4_SETUP_FAILED " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    // ================================================================ NPC assets
    static string ImportNpcAssets()
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
        string srcBuild = Path.Combine(root, "Models", "20-npc-characters-pack-lowpoly", "build");
        string srcTex = Path.Combine(root, "Models", "20-npc-characters-pack-lowpoly", "textures");
        if (!Directory.Exists(srcBuild)) throw new Exception("NPC build folder missing: " + srcBuild);
        if (!Directory.Exists(srcTex)) throw new Exception("NPC textures folder missing: " + srcTex);

        Directory.CreateDirectory(ResourcesDir);
        Directory.CreateDirectory(MaterialsDir);

        int copiedFbx = 0, copiedTex = 0;
        for (int i = 1; i <= NpcAssetCount; i++)
        {
            string id = "NPC_" + i.ToString("00");
            string srcFbx = Path.Combine(srcBuild, id + ".fbx");
            string srcPng = Path.Combine(srcTex, "NPC " + i.ToString("00") + ".png");
            if (!File.Exists(srcFbx)) throw new Exception("Missing rigged NPC FBX: " + srcFbx);
            if (!File.Exists(srcPng)) throw new Exception("Missing NPC texture: " + srcPng);
            string dstFbx = Path.Combine(ResourcesDir, id + ".fbx");
            string dstPng = Path.Combine(ResourcesDir, id + "_tex.png");
            File.Copy(srcFbx, dstFbx, true);
            File.Copy(srcPng, dstPng, true);
            copiedFbx++;
            copiedTex++;
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (urpLit == null) throw new Exception("URP Lit shader not found");

        int impFbx = 0, impTex = 0, mats = 0;
        var report = new List<string>();
        for (int i = 1; i <= NpcAssetCount; i++)
        {
            string id = "NPC_" + i.ToString("00");
            string fbxAsset = ResourcesDir + "/" + id + ".fbx";
            string texAsset = ResourcesDir + "/" + id + "_tex.png";

            // ---- texture: 1024 cap, compressed, not readable, clamped
            var ti = AssetImporter.GetAtPath(texAsset) as TextureImporter;
            if (ti == null) throw new Exception("TextureImporter missing for " + texAsset);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.isReadable = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.anisoLevel = 1;
            ti.SaveAndReimport();
            impTex++;

            // ---- model: static rig (armature + skin weights), no embedded materials / animation / shapes / cameras / lights
            var mi = AssetImporter.GetAtPath(fbxAsset) as ModelImporter;
            if (mi == null) throw new Exception("ModelImporter missing for " + fbxAsset);
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationType = ModelImporterAnimationType.Generic;   // Generic keeps the skeleton + SkinnedMeshRenderer (None bakes it to a static MeshRenderer)
            mi.importAnimation = false;
            mi.optimizeGameObjects = false;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.SaveAndReimport();
            impFbx++;

            // ---- material asset (URP/Lit + pack texture) so the shader is included in Android builds
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAsset);
            if (tex == null) throw new Exception("Texture failed to import: " + texAsset);
            string matAsset = MaterialsDir + "/" + id + "_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matAsset);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matAsset);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.1f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Surface", 0f);
            mat.enableInstancing = false;
            EditorUtility.SetDirty(mat);
            mats++;

            if (i == 1 || i == 8 || i == 13) report.Add(id + " tex=" + tex.width + "x" + tex.height + " mat=" + matAsset);
        }

        AssetDatabase.SaveAssets();
        return "fbx=" + copiedFbx + " tex=" + copiedTex + " importedFbx=" + impFbx + " importedTex=" + impTex + " mats=" + mats + " " + string.Join("; ", report.ToArray());
    }

    // ================================================================ serve zone
    static AreaZone BuildServeZone(Transform parent)
    {
        var go = new GameObject("Zone_" + ServeZoneId);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.position = CustomerPlaces.ServeCenter;
        var sc = go.AddComponent<SphereCollider>();
        sc.radius = CustomerPlaces.ServeRadius;
        sc.isTrigger = true;
        var z = go.AddComponent<AreaZone>();
        z.zoneId = ServeZoneId;
        z.areaTitle = "";
        z.titlePriority = 0;
        z.prompt = "Serve customer";
        z.buttonText = "SERVE";
        z.priority = 20;
        z.teleportPosition = Vector3.zero;
        z.teleportYaw = 0f;
        z.action = CustomerDirector.ServeAction;
        go.SetActive(false);   // enabled by CustomerDirector only while a customer waits at the front counter slot
        return z;
    }
}
