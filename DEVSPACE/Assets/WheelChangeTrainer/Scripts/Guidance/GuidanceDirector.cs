using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

// Shows the current step's glow and motion arrows. Easy shows them straight away, Medium after an idle nudge
// or a hint, Hard only when a (paid) hint is requested. Everything is switched off when the step completes, with a
// little payoff: a green ring burst on the part and a short haptic tick on both controllers.
public class GuidanceDirector : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] Transform m_Burst;
    [SerializeField] HapticImpulsePlayer[] m_Haptics;

    ChapterFlow.StepDefinition m_Shown;

    void OnEnable()
    {
        m_Flow.StepStarted += OnStepStarted;
        m_Flow.StepCompleted += OnStepCompleted;
        m_Flow.HintShown += OnHint;
    }

    void OnDisable()
    {
        m_Flow.StepStarted -= OnStepStarted;
        m_Flow.StepCompleted -= OnStepCompleted;
        m_Flow.HintShown -= OnHint;
    }

    void OnStepStarted(ChapterFlow.StepDefinition step, int index, int count)
    {
        Hide();
        m_Shown = step;
        Show(step, m_Flow.Settings.HighlightAtStart, m_Flow.Settings.MotionHintAtStart);
    }

    void OnHint(ChapterFlow.StepDefinition step) => Show(step, true, true);

    void OnStepCompleted(ChapterFlow.StepDefinition step)
    {
        Celebrate(step);
        Hide();
    }

    void Celebrate(ChapterFlow.StepDefinition step)
    {
        foreach (var h in m_Haptics)
            h.SendHapticImpulse(0.3f, 0.04f);
        Transform at = step.highlights.Length > 0 ? step.highlights[0].transform : step.motions.Length > 0 ? step.motions[0].transform : null;
        if (at == null || m_Burst == null)
            return;
        LeanTween.cancel(m_Burst.gameObject);
        m_Burst.position = at.position;
        m_Burst.localScale = Vector3.one * 0.05f;
        m_Burst.gameObject.SetActive(true);
        LeanTween.scale(m_Burst.gameObject, Vector3.one * 0.3f, 0.45f).setEaseOutCubic().setOnComplete(() => m_Burst.gameObject.SetActive(false));
    }

    void Show(ChapterFlow.StepDefinition step, bool glow, bool motion)
    {
        m_Shown = step;
        if (glow)
            foreach (var h in step.highlights)
                h.SetTarget(true);
        if (motion)
            foreach (var m in step.motions)
                m.Show(true);
    }

    void Hide()
    {
        if (m_Shown == null)
            return;
        foreach (var h in m_Shown.highlights)
            h.SetTarget(false);
        foreach (var m in m_Shown.motions)
            m.Show(false);
        m_Shown = null;
    }
}
