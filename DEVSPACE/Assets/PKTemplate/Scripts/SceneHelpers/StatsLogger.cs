using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;

// Silent while on target; warns on drops (throttled) and logs once on recovery.
public class StatsLogger : MonoBehaviour
{
    [SerializeField] FPSManager m_FPSManager;
    [SerializeField, Min(1f)] float m_Interval = 5f;
    [SerializeField, Min(5f)] float m_RepeatAfter = 30f;
    [SerializeField] bool m_LogInEditor;

    readonly FrameTiming[] m_Timings = new FrameTiming[1];
    bool m_BelowTarget;
    float m_LastWarnTime = float.NegativeInfinity;

    IEnumerator Start()
    {
        if (Application.isEditor && !m_LogInEditor)
            yield break;

        var wait = new WaitForSecondsRealtime(m_Interval);
        while (true)
        {
            var frames = Time.frameCount;
            var start = Time.realtimeSinceStartup;
            yield return wait;
            Evaluate((Time.frameCount - frames) / (Time.realtimeSinceStartup - start));
        }
    }

    void Evaluate(float fps)
    {
        var target = m_FPSManager.TargetFPS;
        if (fps >= target * 0.95f)
        {
            if (m_BelowTarget)
                Debug.Log($"[Stats] Recovered: {fps:F1} fps (target {target})");
            m_BelowTarget = false;
            return;
        }

        m_BelowTarget = true;
        if (Time.unscaledTime - m_LastWarnTime < m_RepeatAfter)
            return;
        m_LastWarnTime = Time.unscaledTime;

        FrameTimingManager.CaptureFrameTimings();
        var hasTimings = FrameTimingManager.GetLatestTimings(1, m_Timings) > 0;
        var cpuMs = hasTimings ? m_Timings[0].cpuFrameTime : 0d;
        var gpuMs = hasTimings ? m_Timings[0].gpuFrameTime : 0d;
        var budget = 1000f / target;
        var cause = !hasTimings ? "frame timings unavailable"
            : gpuMs > budget && gpuMs >= cpuMs ? $"GPU bound ({gpuMs:F1} ms > {budget:F1} ms budget): reduce draw calls/overdraw/shadows"
            : cpuMs > budget ? $"CPU bound ({cpuMs:F1} ms > {budget:F1} ms budget): check scripts/physics/GC"
            : "hitches: check GC or loading";

        Debug.LogWarning($"[Stats] BELOW TARGET {fps:F1} fps (target {target}) | " +
                         $"memory {Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F0} MB | likely {cause}");
    }
}
