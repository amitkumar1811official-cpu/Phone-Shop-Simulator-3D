// Phase 6 - installs the supplier delivery system into Assets/Scenes/Game.unity:
//   * imports Assets/Delivery/Models/Van (european delivery van FBX + textures), builds a scaled
//     URP-materialised van prefab with wheel references (Assets/Delivery/VanDelivery.prefab)
//   * DeliverySystem root: DeliveryManager (order queue, van pipeline, warehouse worker, boxes)
//   * route points: VanSpawn/VanApproach/VanStop (warehouse shutter) /VanExit on the east street,
//     WorkerIdle beside the shutter, BoxStack inside the warehouse where boxes get stacked
// The warehouse worker NPC (NPC_15) is spawned at runtime by DeliveryManager.
// Idempotent. Run AFTER Phase2Setup -> Phase3Setup -> Phase4Setup -> Phase5Setup:
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod Phase6Setup.SetupAll -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class Phase6Setup
{
    public const string RootName = "DeliverySystem";
    public const string VanFbx = "Assets/Delivery/Models/Van/Van_European_Delivery.fbx";
    public const string VanPrefabPath = "Assets/Delivery/VanDelivery.prefab";
    public const string VanTexDir = "Assets/Delivery/Models/Van/Textures";
    public const string VanMatDir = "Assets/Delivery/Materials";

    // warehouse shutter spans Unity x 109.5..121.5 at z=+14 (Phase 2); the van parks in front of it
    static readonly Vector3 VanSpawnPos = new Vector3(146f, 0f, 4.5f);
    static readonly Vector3 VanApproachPos = new Vector3(124f, 0f, 4.5f);
    static readonly Vector3 VanStopPos = new Vector3(117.5f, 0f, 6.6f);
    static readonly Vector3 VanExitPos = new Vector3(150f, 0f, 4.5f);
    static readonly Vector3 WorkerIdlePos = new Vector3(111.0f, 0.30f, 9.8f);
    static readonly Vector3 BoxStackPos = new Vector3(114.4f, 0.30f, 17.4f);

    [MenuItem("Phone Shop/Phase 6 - Install Supplier Deliveries")]
    public static void SetupAll()
    {
        try
        {
            AssetDatabase.Refresh();   // import the van FBX + textures (and compile the new scripts)

            string sceneAbs = Path.Combine(Application.dataPath, "..", Phase3Setup.GameScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + Phase3Setup.GameScenePath);
            var scene = EditorSceneManager.OpenScene(Phase3Setup.GameScenePath, OpenSceneMode.Single);

            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            var mgr = UnityEngine.Object.FindFirstObjectByType<ShopManager>();
            var director = UnityEngine.Object.FindFirstObjectByType<CustomerDirector>();
            if (hud == null || mgr == null || director == null)
                throw new Exception("Missing refs hud=" + (hud != null) + " shop=" + (mgr != null) + " director=" + (director != null));

            // ---- idempotent: remove any previous Phase 6 install
            var old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            // ---- van prefab
            GameObject vanPrefab = BuildVanPrefab();
            var dv = vanPrefab != null ? vanPrefab.GetComponent<DeliveryVan>() : null;
            int wheelCount = dv != null && dv.wheels != null ? dv.wheels.Length : 0;

            // ---- DeliverySystem root + manager
            var root = new GameObject(RootName);
            var dm = root.AddComponent<DeliveryManager>();
            dm.manager = mgr;
            dm.hud = hud;
            dm.customers = director;
            dm.vanPrefab = vanPrefab;
            dm.workerModelId = DeliveryCatalog.WorkerModelId;
            dm.vanSpeed = 7f;
            dm.workerSpeed = 1.8f;
            dm.timeScale = 1f;
            dm.maxBoxesInWorld = 18;

            dm.vanSpawn = MakePoint(root.transform, "VanSpawn", VanSpawnPos, 270f);
            dm.vanApproach = MakePoint(root.transform, "VanApproach", VanApproachPos, 270f);
            dm.vanStop = MakePoint(root.transform, "VanStop", VanStopPos, 0f);
            dm.vanExit = MakePoint(root.transform, "VanExit", VanExitPos, 90f);
            dm.workerIdle = MakePoint(root.transform, "WorkerIdle", WorkerIdlePos, 116f);
            dm.boxStack = MakePoint(root.transform, "BoxStack", BoxStackPos, 180f);

            bool saved = EditorSceneManager.SaveScene(scene, Phase3Setup.GameScenePath);
            Debug.Log("PHASE6_SETUP_OK saved=" + saved + " vanPrefab=" + (vanPrefab != null) + " wheels=" + wheelCount +
                      " workerModel=" + dm.workerModelId + " stop=" + VanStopPos + " workerIdle=" + WorkerIdlePos);
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE6_SETUP_FAIL " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            EditorApplication.Exit(4);
        }
    }

    static Transform MakePoint(Transform parent, string name, Vector3 pos, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go.transform;
    }

    // ------------------------------------------------------------ van prefab
    static GameObject BuildVanPrefab()
    {
        string fbxAbs = Path.Combine(Application.dataPath, "..", VanFbx.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fbxAbs)) throw new Exception("Van FBX missing: " + VanFbx + " (copy the delivery van model first)");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(VanFbx);
        if (model == null) throw new Exception("Van FBX did not import: " + VanFbx);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(VanPrefabPath) != null)
            AssetDatabase.DeleteAsset(VanPrefabPath);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        if (inst == null) inst = UnityEngine.Object.Instantiate(model);
        inst.name = "VanModel";

        // uniform scale to a ~5.4 m van, then centre on the origin with wheels on the ground (y=0)
        Bounds b = MergedBounds(inst);
        float len = Mathf.Max(b.size.x, b.size.z);
        if (len < 0.05f) throw new Exception("Van model has no measurable size");
        float scale = 5.4f / len;
        inst.transform.localScale = inst.transform.localScale * scale;
        b = MergedBounds(inst);
        inst.transform.position = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        b = MergedBounds(inst);

        int matsFixed = EnsureUrpMaterials(inst);
        var wheels = CollectWheels(inst);
        float radius = EstimateWheelRadius(wheels);

        var root = new GameObject("VanDelivery");
        inst.transform.SetParent(root.transform, true);
        foreach (var col in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);

        var dv = root.AddComponent<DeliveryVan>();
        dv.speed = 7f;
        dv.wheels = wheels.ToArray();
        dv.wheelRadius = radius;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, VanPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        var wheelNames = new List<string>();
        foreach (var w in wheels) wheelNames.Add(w != null ? w.name : "null");
        Debug.Log("PHASE6_VAN size=" + b.size.x.ToString("F2") + "x" + b.size.y.ToString("F2") + "x" + b.size.z.ToString("F2") +
                  " scale=" + scale.ToString("F3") + " wheels=" + wheels.Count + " wheelRadius=" + radius.ToString("F2") +
                  " matsFixed=" + matsFixed + " wheelNodes=" + string.Join(",", wheelNames.ToArray()));
        return prefab;
    }

    static Bounds MergedBounds(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) throw new Exception("No renderers under " + go.name);
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }

    /// <summary>
    /// The FBX imports its own embedded materials (URP Lit without any textures -> flat grey van).
    /// Force-rebuild every renderer's material as a project URP Lit material asset textured from the pack
    /// (van_&lt;body|trim|wheels|undercarriage&gt;_col.png; glass gets a dark tinted material - the pack has no glass texture).
    /// </summary>
    static int EnsureUrpMaterials(GameObject inst)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) throw new Exception("URP Lit shader not found");
        if (!AssetDatabase.IsValidFolder("Assets/Delivery/Materials"))
            AssetDatabase.CreateFolder("Assets/Delivery", "Materials");
        int replaced = 0;
        var summary = new List<string>();
        var rends = inst.GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            string oldMat = r.sharedMaterial != null ? r.sharedMaterial.name : "null";
            string oldShader = r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "null";
            string key = VanKeyFor(r);
            Material nm = MakeVanMat(sh, key);
            r.sharedMaterial = nm;
            replaced++;
            if (summary.Count < 14) summary.Add(r.name + "<-" + oldMat + "[" + oldShader + "]=>" + key);
        }
        Debug.Log("PHASE6_VAN_MATS " + string.Join(" | ", summary.ToArray()));
        return replaced;
    }

    static string VanKeyFor(Renderer r)
    {
        string mat = r.sharedMaterial != null ? r.sharedMaterial.name.ToLowerInvariant() : "";
        string node = (r.name + " " + (r.transform.parent != null ? r.transform.parent.name : "")).ToLowerInvariant();
        string k = VanKeyFromText(mat);
        if (k != null) return k;
        k = VanKeyFromText(node);
        return k ?? "body";
    }

    static string VanKeyFromText(string s)
    {
        if (s.Contains("wheel") || s.Contains("tyre") || s.Contains("tire")) return "wheels";
        if (s.Contains("undercarriage") || s.Contains("chassis")) return "undercarriage";
        if (s.Contains("trim")) return "trim";
        if (s.Contains("glass")) return "glass";
        if (s.Contains("body") || s.Contains("paint")) return "body";
        if (s.Contains("bumper") || s.Contains("grill") || s.Contains("mirror") || s.Contains("seat") || s.Contains("interior")) return "trim";
        return null;
    }

    static Material MakeVanMat(Shader sh, string key)
    {
        string path = VanMatDir + "/P6_Van_" + key + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != sh)
        {
            mat.shader = sh;
        }
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
        Texture2D tex = key == "glass" ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(VanTexDir + "/van_" + key + "_col.png");
        if (key != "glass" && tex == null) Debug.LogWarning("PHASE6_VAN_TEX_MISSING " + VanTexDir + "/van_" + key + "_col.png");
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
        }
        else
        {
            mat.SetTexture("_BaseMap", null);
            // tinted dark glass (no alpha - URP Lit opaque keeps it cheap and avoids sorting issues)
            mat.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.18f, 1f));
        }
        mat.SetFloat("_Smoothness", key == "glass" ? 0.90f : (key == "wheels" ? 0.28f : (key == "trim" ? 0.34f : 0.42f)));
        mat.SetFloat("_Metallic", key == "body" ? 0.05f : (key == "glass" ? 0.20f : 0f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static List<Transform> CollectWheels(GameObject go)
    {
        var list = new List<Transform>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLowerInvariant();
            // the FBX also has a steeringWheel_ply node - only the road wheels
            if (n.Contains("wheel") && !n.Contains("steer")) list.Add(r.transform);
        }
        return list;
    }

    static float EstimateWheelRadius(List<Transform> wheels)
    {
        if (wheels.Count == 0) return 0.34f;
        float sum = 0f; int n = 0;
        for (int i = 0; i < wheels.Count; i++)
        {
            var rr = wheels[i] != null ? wheels[i].GetComponent<Renderer>() : null;
            if (rr == null) continue;
            var wb = rr.bounds;
            float r = Mathf.Min(wb.extents.x, wb.extents.y, wb.extents.z);
            if (r > 0.05f && r < 0.9f) { sum += r; n++; }
        }
        float avg = n > 0 ? sum / n : 0.34f;
        return Mathf.Clamp(avg, 0.15f, 0.50f);
    }
}
