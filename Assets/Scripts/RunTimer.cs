using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Total play time across all levels. It's a static class, so it survives
/// scene loads (restarts, level changes) with no GameObject needed.
///
/// It measures game time (Time.time), so it does NOT count while the game is
/// paused or frozen (pause menu, T-Rex visual novel, game over screen).
///
///   RunTimer.Begin()  - reset to 0 and start   (MainMenu calls this)
///   RunTimer.Stop()   - freeze the clock       (FinalNest / MainMenu call this)
///   RunTimer.Elapsed  - seconds so far
/// </summary>
public static class RunTimer
{
    private static float accumulated;
    private static float segmentStart;
    private static bool running;

    public static bool HasStarted { get; private set; }
    public static bool IsRunning { get { return running; } }

    public static float Elapsed
    {
        get { return running ? accumulated + (Time.time - segmentStart) : accumulated; }
    }

    // Statics survive between Play sessions when Domain Reload is disabled
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        accumulated = 0f;
        segmentStart = 0f;
        running = false;
        HasStarted = false;
    }

    public static void Begin()
    {
        accumulated = 0f;
        segmentStart = Time.time;
        running = true;
        HasStarted = true;
    }

    public static void Stop()
    {
        if (!running)
            return;

        accumulated += Time.time - segmentStart;
        running = false;
    }

    public static void Reset()
    {
        ResetStatics();
    }

    /// <summary>Formats seconds as mm:ss.ff (e.g. 03:21.45).</summary>
    public static string Format(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float secs = seconds - minutes * 60f;
        return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00.00}", minutes, secs);
    }
}

/// <summary>
/// Best completion times, saved on this computer with PlayerPrefs.
/// Lower is better. Keeps the top 5.
/// </summary>
public static class ScoreBoard
{
    private const string Key = "TRexBestTimes";
    public const int MaxEntries = 5;

    /// <summary>Best times, fastest first.</summary>
    public static List<float> Load()
    {
        List<float> list = new List<float>();
        string raw = PlayerPrefs.GetString(Key, "");

        if (string.IsNullOrEmpty(raw))
            return list;

        foreach (string part in raw.Split(','))
        {
            float value;
            if (float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                list.Add(value);
        }

        list.Sort();
        return list;
    }

    /// <summary>
    /// Adds a time. Returns its 0-based rank on the board, or -1 if it
    /// didn't make the top 5.
    /// </summary>
    public static int Submit(float seconds)
    {
        List<float> list = Load();

        int index = list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            if (seconds < list[i])
            {
                index = i;
                break;
            }
        }

        list.Insert(index, seconds);

        if (list.Count > MaxEntries)
            list.RemoveRange(MaxEntries, list.Count - MaxEntries);

        Save(list);

        return index < MaxEntries ? index : -1;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    private static void Save(List<float> list)
    {
        string[] parts = new string[list.Count];
        for (int i = 0; i < list.Count; i++)
            parts[i] = list[i].ToString("R", CultureInfo.InvariantCulture);

        PlayerPrefs.SetString(Key, string.Join(",", parts));
        PlayerPrefs.Save();
    }
}
