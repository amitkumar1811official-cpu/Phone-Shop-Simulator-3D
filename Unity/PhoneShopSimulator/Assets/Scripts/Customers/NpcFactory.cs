using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Phase 4 - creates NPC-pack characters from Resources/Customers/NPC_XX (rigged FBX exported by
/// Blender/scripts/npc_rig_build.py) and applies the URP/Lit material built from the pack texture.
/// Prefabs + materials are cached, so spawning a customer only instantiates the model.
/// </summary>
public static class NpcFactory
{
    static readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

    public static void ClearCache() { prefabCache.Clear(); matCache.Clear(); }

    public static bool HasModel(string modelId) { return Resources.Load<GameObject>("Customers/" + modelId) != null; }

    /// <summary>Creates a wrapper GameObject (parented to <paramref name="parent"/>) holding an instance of NPC_XX, facing +Z.</summary>
    public static GameObject Create(string modelId, Transform parent)
    {
        var wrapper = new GameObject("NpcModel_" + modelId);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.localPosition = Vector3.zero;
        wrapper.transform.localRotation = Quaternion.identity;
        wrapper.transform.localScale = Vector3.one;

        GameObject prefab;
        if (!prefabCache.TryGetValue(modelId, out prefab))
        {
            prefab = Resources.Load<GameObject>("Customers/" + modelId);
            prefabCache[modelId] = prefab;
        }
        if (prefab == null)
        {
            Debug.LogWarning("NPC_MODEL_MISSING " + modelId);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var col = cap.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            cap.name = "FallbackCapsule";
            cap.transform.SetParent(wrapper.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var fallbackMat = Resources.Load<Material>("Customers/Materials/NPC_01_Mat");
            if (fallbackMat != null) cap.GetComponent<Renderer>().sharedMaterial = fallbackMat;
            return wrapper;
        }

        var inst = Object.Instantiate(prefab, wrapper.transform);
        inst.name = modelId;
        inst.transform.localPosition = prefab.transform.localPosition;
        inst.transform.localRotation = prefab.transform.localRotation;
        inst.transform.localScale = prefab.transform.localScale;

        var mat = LoadMaterial(modelId);
        var rends = inst.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = false;
        }
        return wrapper;
    }

    public static Material LoadMaterial(string modelId)
    {
        Material m;
        if (matCache.TryGetValue(modelId, out m)) return m;
        m = Resources.Load<Material>("Customers/Materials/" + modelId + "_Mat");
        if (m == null)
        {
            var tex = Resources.Load<Texture2D>("Customers/" + modelId + "_tex");
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh != null && tex != null)
            {
                m = new Material(sh);
                m.name = modelId + "_RuntimeMat";
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.12f);
                m.SetFloat("_Metallic", 0f);
            }
        }
        matCache[modelId] = m;
        return m;
    }
}
