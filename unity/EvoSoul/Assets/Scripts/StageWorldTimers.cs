using System;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>Persistent UTC deadlines for renewable world targets in each scene.</summary>
public static class StageWorldTimers
{
    public static string Key(Component owner, string kind)
    {
        var path = new StringBuilder();
        for (Transform t = owner.transform; t != null; t = t.parent)
            path.Insert(0, "/" + t.name + "[" + t.GetSiblingIndex() + "]");
        return "EvoSoul.WorldTimer.v1:" + owner.gameObject.scene.path + ":" + kind + ":" + path;
    }

    public static long Now => DateTime.UtcNow.Ticks;
    public static long Schedule(string key, float seconds)
    {
        long due = DateTime.UtcNow.AddSeconds(Math.Max(0d, seconds)).Ticks;
        PlayerPrefs.SetString(key, due.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        return due;
    }
    public static long Read(string key)
    {
        return long.TryParse(PlayerPrefs.GetString(key, ""), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out long ticks) && ticks > 0 ? ticks : 0;
    }
    public static void Clear(string key)
    {
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
}
