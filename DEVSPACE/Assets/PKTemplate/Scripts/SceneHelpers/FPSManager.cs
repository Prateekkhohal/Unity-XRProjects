using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;

// Physics step matches the frame rate so grabbed objects never stutter.
public class FPSManager : MonoBehaviour
{
    [SerializeField, Range(30, 144)] int m_TargetFPS = 90;
    [SerializeField] bool m_SyncPhysicsToTarget = true;
    [SerializeField] PerformanceLevelHint m_CpuLevel = PerformanceLevelHint.SustainedHigh;
    [SerializeField] PerformanceLevelHint m_GpuLevel = PerformanceLevelHint.SustainedHigh;
    [SerializeField, Range(0f, 1f)] float m_FoveationLevel = 0.5f;

    public int TargetFPS => m_TargetFPS;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = m_TargetFPS;
        if (m_SyncPhysicsToTarget)
            Time.fixedDeltaTime = 1f / m_TargetFPS;

        var display = XRGeneralSettings.Instance?.Manager?.activeLoader?.GetLoadedSubsystem<XRDisplaySubsystem>();
        if (display == null || !display.running)
            return;

        if (display.TryGetDisplayRefreshRate(out var refreshRate) && refreshRate > 0f && refreshRate < m_TargetFPS)
            Debug.LogWarning($"[FPS] Headset display runs at {refreshRate:F0} Hz, below target {m_TargetFPS}: FPS caps at {refreshRate:F0}. Raise the refresh rate in the headset settings.");

        var cpuOk = XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Cpu, m_CpuLevel);
        var gpuOk = XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Gpu, m_GpuLevel);
        if (!cpuOk || !gpuOk)
            Debug.LogWarning($"[FPS] Runtime ignored performance hints (CPU {(cpuOk ? "ok" : "unsupported")}, GPU {(gpuOk ? "ok" : "unsupported")}): device uses its default clocks.");

        display.foveatedRenderingLevel = m_FoveationLevel;
        display.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed;
    }
}
