using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// App branding (Phase 7) - the game's own icon (phone + Rupee logo, Assets/Branding/AppIcon_*.png)
/// replaces the default Unity icon on the .exe / window / launcher, and the Unity splash screen
/// ("Made with Unity" logo) is turned off so the game opens straight into its own scene.
///
/// Icon APIs are invoked through reflection and probed in order (Unity 6.7 modern NamedBuildTarget /
/// IconKind API, then the legacy BuildTargetGroup API) and every step is logged with APP_BRANDING_* lines.
/// Called by PCBuild.BuildWindows and AndroidBuild.BuildApk.
/// </summary>
public static class AppBranding
{
    const string IconFolder = "Assets/Branding/";
    static readonly Dictionary<int, Texture2D> Cache = new Dictionary<int, Texture2D>();

    // ------------------------------------------------------------ icon textures
    static Texture2D LoadIcon(int size)
    {
        Texture2D cached;
        if (Cache.TryGetValue(size, out cached) && cached != null) return cached;
        string path = IconFolder + "AppIcon_" + size + ".png";
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return null;
        bool dirty = false;
        if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
        if (!ti.isReadable) { ti.isReadable = true; dirty = true; }
        if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
        if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
        if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
        if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
        if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
        if (!ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
        if (dirty) ti.SaveAndReimport();
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex != null) Cache[size] = tex;
        return tex;
    }

    static Texture2D[] LoadIcons(int[] sizes)
    {
        var list = new List<Texture2D>();
        foreach (int s in sizes)
        {
            Texture2D t = LoadIcon(s);
            if (t == null) { Debug.LogWarning("APP_BRANDING missing icon " + IconFolder + "AppIcon_" + s + ".png"); continue; }
            list.Add(t);
        }
        return list.ToArray();
    }

    // ------------------------------------------------------------ reflection helpers
    static MethodInfo FindMethod(string name, params Type[] args)
    {
        foreach (MethodInfo m in typeof(PlayerSettings).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name != name) continue;
            ParameterInfo[] ps = m.GetParameters();
            if (ps.Length != args.Length) continue;
            bool ok = true;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != null && ps[i].ParameterType != args[i]) { ok = false; break; }
            }
            if (ok) return m;
        }
        return null;
    }

    static MethodInfo FindIconMethod(string name)
    {
        foreach (MethodInfo m in typeof(PlayerSettings).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name != name) continue;
            ParameterInfo[] ps = m.GetParameters();
            if (ps.Length == 2 && ps[0].ParameterType == typeof(NamedBuildTarget) && ps[1].ParameterType.IsEnum) return m;
            if (ps.Length == 3 && ps[0].ParameterType == typeof(NamedBuildTarget) && ps[1].ParameterType == typeof(Texture2D[]) && ps[2].ParameterType.IsEnum) return m;
        }
        return null;
    }

    static string InnerMsg(Exception e)
    {
        return e is TargetInvocationException && e.InnerException != null ? e.InnerException.Message : e.Message;
    }

    static void LogIconApi()
    {
        var sb = new StringBuilder();
        foreach (MethodInfo m in typeof(PlayerSettings).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (!m.Name.StartsWith("Get") && !m.Name.StartsWith("Set")) continue;
            sb.Append(m.ReturnType.Name).Append(' ').Append(m.Name).Append('(');
            ParameterInfo[] ps = m.GetParameters();
            for (int i = 0; i < ps.Length; i++) { if (i > 0) sb.Append(", "); sb.Append(ps[i].ParameterType.Name); }
            sb.Append("); ");
        }
        Debug.Log("APP_BRANDING_API " + sb);
    }

    // ------------------------------------------------------------ modern API: SetIcons(NamedBuildTarget, Texture2D[], IconKind)
    static bool ApplyModern(NamedBuildTarget nbt, string label, string[] preferKinds, bool probeOnly)
    {
        MethodInfo miKinds = FindMethod("GetSupportedIconKinds", typeof(NamedBuildTarget));
        MethodInfo miSizes = FindIconMethod("GetIconSizes");
        MethodInfo miSet = FindIconMethod("SetIcons");
        MethodInfo miGet = FindIconMethod("GetIcons");
        if (miSet == null || miSizes == null)
        {
            Debug.Log("APP_BRANDING_MODERN " + label + " api-missing set=" + (miSet != null) + " sizes=" + (miSizes != null));
            return false;
        }
        Type kindType = miSet.GetParameters()[2].ParameterType;
        string[] enumNames = Enum.GetNames(kindType);
        string supported = "?";
        var supportedKinds = new List<string>();
        if (miKinds != null)
        {
            try
            {
                Array arr = miKinds.Invoke(null, new object[] { nbt }) as Array;
                if (arr == null) supported = "null";
                else
                {
                    foreach (object o in arr) supportedKinds.Add(o.ToString());
                    supported = supportedKinds.Count == 0 ? "empty" : string.Join(",", supportedKinds.ToArray());
                }
            }
            catch (Exception e) { supported = "ERR " + InnerMsg(e); }
        }
        Debug.Log("APP_BRANDING_MODERN " + label + " enum=[" + string.Join(",", enumNames) + "] supported=" + supported);

        var tryKinds = new List<string>();
        if (supportedKinds.Count > 0)
        {
            foreach (string pref in preferKinds) if (supportedKinds.Contains(pref)) tryKinds.Add(pref);
        }
        else
        {
            foreach (string pref in preferKinds) if (Array.IndexOf(enumNames, pref) >= 0) tryKinds.Add(pref);
            if (tryKinds.Count == 0 && enumNames.Length > 0) tryKinds.Add(enumNames[0]);
        }

        bool any = false;
        foreach (string kindName in tryKinds)
        {
            try
            {
                object kind = Enum.Parse(kindType, kindName);
                int[] sizes = miSizes.Invoke(null, new object[] { nbt, kind }) as int[];
                if (sizes == null || sizes.Length == 0)
                {
                    Debug.Log("APP_BRANDING_SET " + label + " kind=" + kindName + " sizes=none");
                    continue;
                }
                string sizeStr = string.Join(",", Array.ConvertAll(sizes, x => x.ToString()));
                if (probeOnly)
                {
                    Debug.Log("APP_BRANDING_PROBE " + label + " kind=" + kindName + " sizes=[" + sizeStr + "]");
                    continue;
                }
                Texture2D[] icons = LoadIcons(sizes);
                if (icons.Length != sizes.Length)
                {
                    Debug.LogWarning("APP_BRANDING_SET " + label + " kind=" + kindName + " missing icons need=[" + sizeStr + "] have=" + icons.Length);
                    continue;
                }
                miSet.Invoke(null, new object[] { nbt, icons, kind });
                string verify = "";
                if (miGet != null)
                {
                    Array got = miGet.Invoke(null, new object[] { nbt, kind }) as Array;
                    int nonNull = 0, total = got != null ? got.Length : 0;
                    if (got != null) foreach (object t in got) if (t != null) nonNull++;
                    verify = " verify=" + nonNull + "/" + total;
                    if (nonNull > 0) any = true;
                }
                else any = true;
                Debug.Log("APP_BRANDING_SET " + label + " kind=" + kindName + " sizes=[" + sizeStr + "]" + verify);
            }
            catch (Exception e)
            {
                Debug.LogWarning("APP_BRANDING_SET_FAIL " + label + " kind=" + kindName + " : " + InnerMsg(e));
            }
        }
        return any;
    }

    // ------------------------------------------------------------ legacy API: SetIconsForTargetGroup(BuildTargetGroup, Texture2D[])
    static bool ApplyLegacy(BuildTargetGroup group, string label)
    {
        try
        {
            MethodInfo miSizes = FindMethod("GetIconSizesForTargetGroup", typeof(BuildTargetGroup));
            MethodInfo miSet = FindMethod("SetIconsForTargetGroup", typeof(BuildTargetGroup), typeof(Texture2D[]));
            MethodInfo miGet = FindMethod("GetIconsForTargetGroup", typeof(BuildTargetGroup));
            if (miSet == null) { Debug.Log("APP_BRANDING_LEGACY " + label + " set=null"); return false; }
            int[] sizes = null;
            if (miSizes != null) sizes = miSizes.Invoke(null, new object[] { group }) as int[];
            string sizeStr = sizes != null ? "[" + string.Join(",", Array.ConvertAll(sizes, x => x.ToString())) + "]" : "null";
            Texture2D[] icons = (sizes != null && sizes.Length > 0) ? LoadIcons(sizes) : LoadIcons(new[] { 256, 128, 64, 48, 32, 24, 16 });
            if (icons.Length == 0) { Debug.Log("APP_BRANDING_LEGACY " + label + " sizes=" + sizeStr + " no icons"); return false; }
            miSet.Invoke(null, new object[] { group, icons });
            string verify = "";
            bool any = false;
            if (miGet != null)
            {
                Array got = miGet.Invoke(null, new object[] { group }) as Array;
                int nonNull = 0, total = got != null ? got.Length : 0;
                if (got != null) foreach (object t in got) if (t != null) nonNull++;
                verify = " verify=" + nonNull + "/" + total;
                any = nonNull > 0;
            }
            Debug.Log("APP_BRANDING_LEGACY " + label + " sizes=" + sizeStr + " set=" + icons.Length + verify);
            return any;
        }
        catch (Exception e)
        {
            Debug.LogWarning("APP_BRANDING_LEGACY_FAIL " + label + " : " + InnerMsg(e));
            return false;
        }
    }

    static void ApplySplashOff()
    {
        bool splashBefore = PlayerSettings.SplashScreen.show;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        Debug.Log("APP_BRANDING_SPLASH before=" + splashBefore + " splashShow=" + PlayerSettings.SplashScreen.show + " showUnityLogo=" + PlayerSettings.SplashScreen.showUnityLogo);
    }

    // ------------------------------------------------------------ entry points
    /// <summary>Windows standalone exe + window icon (game logo) + Unity splash off.</summary>
    public static void ApplyPc()
    {
        LogIconApi();
        bool ok = ApplyModern(NamedBuildTarget.Standalone, "PC/Standalone", new[] { "Application", "Any" }, false);
        if (!ok) ok = ApplyModern(NamedBuildTarget.Unknown, "PC/Default", new[] { "Application", "Any" }, false);
        if (!ok) ok = ApplyLegacy(BuildTargetGroup.Unknown, "PC/Default");
        Debug.Log("APP_BRANDING_PC ok=" + ok);
        ApplySplashOff();
    }

    /// <summary>Android launcher icon (game logo) + Unity splash off.</summary>
    public static void ApplyAndroid()
    {
        bool ok = ApplyModern(NamedBuildTarget.Android, "Android", new[] { "Application", "Round", "Any" }, false);
        if (!ok) ok = ApplyLegacy(BuildTargetGroup.Android, "Android");
        Debug.Log("APP_BRANDING_ANDROID ok=" + ok);
        ApplySplashOff();
    }

    [MenuItem("Phone Shop/Apply App Branding")]
    public static void ApplyMenu()
    {
        ApplyPc();
        ApplyAndroid();
        AssetDatabase.SaveAssets();
    }
}
