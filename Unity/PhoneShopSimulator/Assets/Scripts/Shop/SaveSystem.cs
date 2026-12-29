using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Phase 3 - JSON save/load in Application.persistentDataPath (Android: app-private files dir).
/// Writes atomically (tmp file then swap) so a crash mid-save cannot corrupt the shop.
/// </summary>
public static class SaveSystem
{
    public const string FileName = "phone_shop_save.json";
    public const int CurrentVersion = 3;   // v3 = Phase 5 upgrades + audio settings + time/weather (loads v1, v2, v3)

    public static string LastError { get; private set; }

    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, FileName); }
    }

    public static bool Exists { get { return File.Exists(SavePath); } }

    public static bool Save(SaveData data)
    {
        try
        {
            if (data == null) { LastError = "No save data"; return false; }
            data.version = CurrentVersion;
            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string json = JsonUtility.ToJson(data, true);
            string path = SavePath;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json, System.Text.Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            LastError = "";
            return true;
        }
        catch (Exception e)
        {
            LastError = e.Message;
            Debug.LogWarning("SHOP_SAVE_FAIL " + e.Message);
            return false;
        }
    }

    public static SaveData Load()
    {
        try
        {
            if (!Exists) return null;
            string json = File.ReadAllText(SavePath, System.Text.Encoding.UTF8);
            if (string.IsNullOrEmpty(json) || json.Trim().Length < 2) { LastError = "Save file is empty"; return null; }
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) { LastError = "Save file could not be parsed"; return null; }
            if (data.version < 1 || data.version > CurrentVersion) { LastError = "Unsupported save version " + data.version; return null; }
            if (data.items == null || data.items.Count == 0) { LastError = "Save file has no inventory"; return null; }
            LastError = "";
            return data;
        }
        catch (Exception e)
        {
            LastError = e.Message;
            Debug.LogWarning("SHOP_LOAD_FAIL " + e.Message);
            return null;
        }
    }

    public static bool Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            string tmp = SavePath + ".tmp";
            if (File.Exists(tmp)) File.Delete(tmp);
            LastError = "";
            return true;
        }
        catch (Exception e) { LastError = e.Message; return false; }
    }
}
