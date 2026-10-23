using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneVisitTracker
{
    static readonly List<string> s_History = new List<string>();
    static readonly Dictionary<string, int> s_VisitCounts = new Dictionary<string, int>();

    public static event Action<string, string> SceneChanged; // (from, to); from is null for the first scene
    public static event Action<string> FirstVisit;           // e.g. show a tutorial only the first time

    public static IReadOnlyList<string> History => s_History;
    public static string CurrentScene => s_History.Count > 0 ? s_History[^1] : null;
    public static string PreviousScene => s_History.Count > 1 ? s_History[^2] : null;
    public static IEnumerable<string> VisitedScenes => s_VisitCounts.Keys;

    public static bool HasVisited(string sceneName) => s_VisitCounts.ContainsKey(sceneName);
    public static int VisitCount(string sceneName) => s_VisitCounts.TryGetValue(sceneName, out var count) ? count : 0;

    // AfterSceneLoad: the first scene is already loaded before sceneLoaded can be hooked.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        s_History.Clear();
        s_VisitCounts.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Record(SceneManager.GetActiveScene().name);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            Record(scene.name);
    }

    static void Record(string sceneName)
    {
        var from = CurrentScene;
        Debug.Log($"[SVT] Scene Changed From \"{from ?? "none"}\" to \"{sceneName}\"");
        s_History.Add(sceneName);
        var visits = VisitCount(sceneName) + 1;
        s_VisitCounts[sceneName] = visits;
        SceneChanged?.Invoke(from, sceneName);
        if (visits == 1)
            FirstVisit?.Invoke(sceneName);
    }
}
