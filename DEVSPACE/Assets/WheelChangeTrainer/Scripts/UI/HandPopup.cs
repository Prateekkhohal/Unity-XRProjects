using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small panel riding above the left controller (or the left hand when hand tracking), or parked on a dock mount while
// the player works at a spot (DockZone): the current step and what to do, live readings for whatever is in use (torque on a nut, the jack), the last feedback, score and time, and a
// Hint button for the right hand to press.
public class HandPopup : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField, Tooltip("Optional: live torque readings.")] WheelNuts m_Nuts;
    [SerializeField, Tooltip("Optional: live jack readings.")] FloorJack m_Jack;
    [SerializeField] Transform m_ControllerAnchor;
    [SerializeField] Transform m_HandAnchor;
    [SerializeField] Vector3 m_ControllerOffset = new Vector3(0f, 0.085f, 0.03f);
    [SerializeField] Vector3 m_ControllerEuler = new Vector3(40f, 0f, 0f);
    [SerializeField] Vector3 m_HandOffset = new Vector3(0f, 0.07f, -0.02f);
    [SerializeField] Vector3 m_HandEuler = new Vector3(30f, 0f, 0f);
    [SerializeField, Tooltip("Size on a dock mount, read from about a metre away.")] float m_DockScale = 2.2f;
    [SerializeField, Min(0.05f)] float m_DockTime = 0.35f;

    [Header("UI")]
    [SerializeField] TMP_Text m_Step;
    [SerializeField] TMP_Text m_Action;
    [SerializeField] GameObject m_LiveRow;
    [SerializeField] TMP_Text m_Live;
    [SerializeField] Image m_LiveBar;
    [SerializeField] TMP_Text m_Feedback;
    [SerializeField] TMP_Text m_Status;
    [SerializeField] Button m_HintButton;
    [SerializeField] TMP_Text m_HintLabel;
    [SerializeField, Tooltip("Thin bar under the header: how far through the chapter.")] Image m_ChapterBar;
    [SerializeField] Button m_ReplayButton;
    [SerializeField] Color m_OkColor = new Color(0.45f, 0.9f, 0.5f);
    [SerializeField] Color m_MistakeColor = new Color(1f, 0.5f, 0.4f);
    [SerializeField] Color m_BarColor = new Color(1f, 0.78f, 0.15f);
    [SerializeField] Color m_HintColor = new Color(0.31f, 0.85f, 1f);

    Transform m_Home;
    Vector3 m_HomeOffset;
    Vector3 m_HomeEuler;
    Transform m_Dock;
    Coroutine m_HideLive;
    Coroutine m_ClearFeedback;

    void OnEnable()
    {
        m_Flow.StepStarted += OnStepStarted;
        m_Flow.StepCompleted += OnStepCompleted;
        m_Flow.MistakeMade += OnMistake;
        m_Flow.HintShown += OnHint;
        m_Flow.ChapterCompleted += OnChapterCompleted;
        TrainingSession.ScoreChanged += UpdateStatus;
        m_HintButton.onClick.AddListener(m_Flow.RequestHint);
        m_ReplayButton.onClick.AddListener(m_Flow.ReplayNarration);
        if (m_Nuts != null)
        {
            m_Nuts.TorqueApplied += OnTorque;
            m_Nuts.NutChanged += OnNutChanged;
        }
        if (m_Jack != null)
            m_Jack.Changed += OnJack;
    }

    void OnDisable()
    {
        m_Flow.StepStarted -= OnStepStarted;
        m_Flow.StepCompleted -= OnStepCompleted;
        m_Flow.MistakeMade -= OnMistake;
        m_Flow.HintShown -= OnHint;
        m_Flow.ChapterCompleted -= OnChapterCompleted;
        TrainingSession.ScoreChanged -= UpdateStatus;
        m_HintButton.onClick.RemoveListener(m_Flow.RequestHint);
        m_ReplayButton.onClick.RemoveListener(m_Flow.ReplayNarration);
        if (m_Nuts != null)
        {
            m_Nuts.TorqueApplied -= OnTorque;
            m_Nuts.NutChanged -= OnNutChanged;
        }
        if (m_Jack != null)
            m_Jack.Changed -= OnJack;
    }

    IEnumerator Start()
    {
        m_Step.text = m_Flow.ChapterTitle;
        m_Action.text = "Get ready...";
        m_Feedback.text = "";
        m_LiveRow.SetActive(false);
        var settings = TrainingSession.Settings;
        m_HintLabel.text = settings.Scored && settings.HintCost > 0 ? $"Hint  (costs {settings.HintCost} pts)" : "Hint";
        var wait = new WaitForSeconds(1f);
        while (true)
        {
            UpdateStatus();
            yield return wait;
        }
    }

    // Wired to the rig's XRInputModalityManager mode events.
    public void AttachToController() => Attach(m_ControllerAnchor, m_ControllerOffset, m_ControllerEuler);
    public void AttachToHand() => Attach(m_HandAnchor, m_HandOffset, m_HandEuler);

    void Attach(Transform anchor, Vector3 offset, Vector3 euler)
    {
        m_Home = anchor;
        m_HomeOffset = offset;
        m_HomeEuler = euler;
        if (m_Dock != null)
            return;
        transform.SetParent(anchor, false);
        transform.localPosition = offset;
        transform.localRotation = Quaternion.Euler(euler);
    }

    // Parks the panel on a fixed mount at the work (e.g. the bumper by the wheel) while the player works there.
    public void Dock(Transform mount)
    {
        m_Dock = mount;
        Tween(mount, Vector3.zero, Vector3.zero, m_DockScale);
    }

    // Back onto the controller or hand, unless it has since docked somewhere else.
    public void Undock(Transform mount)
    {
        if (m_Dock != mount)
            return;
        m_Dock = null;
        if (m_Home != null)
            Tween(m_Home, m_HomeOffset, m_HomeEuler, 1f);
    }

    void Tween(Transform parent, Vector3 position, Vector3 euler, float scale)
    {
        LeanTween.cancel(gameObject);
        transform.SetParent(parent, true);
        LeanTween.moveLocal(gameObject, position, m_DockTime).setEaseOutCubic();
        LeanTween.rotateLocal(gameObject, euler, m_DockTime).setEaseOutCubic();
        LeanTween.scale(gameObject, Vector3.one * scale, m_DockTime).setEaseOutCubic();
    }

    int m_StepIndex;
    int m_StepCount = 1;

    void OnStepStarted(ChapterFlow.StepDefinition step, int index, int count)
    {
        m_StepIndex = index;
        m_StepCount = count;
        m_ChapterBar.fillAmount = index / (float)count;
        UpdateHeader();
        var action = string.IsNullOrEmpty(step.action) ? step.title : step.action;
        m_Action.text = string.IsNullOrEmpty(step.why) ? action : $"{action}\n<size=62%><color=#4FD8FF>Why: {step.why}</color></size>";
    }

    // A hint spells out the full instruction, not just the glow and arrows.
    void OnHint(ChapterFlow.StepDefinition step) => ShowFeedback(step.instruction, m_HintColor, 12f);

    // Header: chapter, step and, on the nut steps, a tally of nuts done (●●●○○ 3/5).
    void UpdateHeader()
    {
        var tally = "";
        var done = m_Nuts != null ? m_Nuts.DoneCount() : -1;
        if (done >= 0)
        {
            var total = m_Nuts.NutCount;
            tally = $"   ·   <color=#73E680>{new string('●', done)}</color><color=#5A6270>{new string('○', total - done)}</color> {done}/{total}";
        }
        m_Step.text = $"{m_Flow.ChapterTitle}   ·   Step {m_StepIndex + 1}/{m_StepCount}{tally}";
    }

    void OnNutChanged(LugNut nut) => UpdateHeader();

    void OnStepCompleted(ChapterFlow.StepDefinition step)
    {
        m_ChapterBar.fillAmount = (m_StepIndex + 1) / (float)m_StepCount;
        ShowFeedback($"✓  {step.title}", m_OkColor, 2f);
    }

    void OnMistake(MistakeCatalog.Entry entry) => ShowFeedback($"✗  {entry.Title}\n<size=75%>{entry.Fix}</size>", m_MistakeColor);

    // A short end-of-chapter card: how long it took, how clean it was and what comes next.
    void OnChapterCompleted()
    {
        var t = Time.time - m_Flow.ChapterStartTime;
        var mistakes = TrainingSession.Mistakes.Count(m => m_Flow.Contains(m.Step));
        var verdict = mistakes == 0 ? "<color=#73E680>no mistakes</color>" : $"<color=#FF8066>{mistakes} mistake{(mistakes == 1 ? "" : "s")}</color>";
        var next = string.IsNullOrEmpty(m_Flow.NextChapterTitle) ? "" : $"\n<size=80%>Next: {m_Flow.NextChapterTitle}</size>";
        m_Step.text = $"{m_Flow.ChapterTitle}   ·   Complete";
        m_Action.text = $"<color=#73E680>Chapter complete</color>   {(int)t / 60}m {(int)t % 60:00}s   ·   {verdict}{next}";
        m_LiveRow.SetActive(false);
    }

    void OnTorque(LugNut nut, float applied, bool torqueWrench)
    {
        var spec = m_Nuts.SpecTorque;
        var clamp = nut.State == NutState.Clamped ? $"   ·   nut {nut.ClampTorque:F0} Nm" : nut.State == NutState.Threaded ? "   ·   loose" : "";
        ShowLive($"Nut {nut.Stud}: pulling {applied:F0} Nm{clamp}{(torqueWrench ? $"   ·   click at {spec:F0}" : "")}", Mathf.Clamp01(applied / (spec * 1.3f)));
    }

    void OnJack()
    {
        string text;
        if (m_Jack.Blocked)
            text = "Jack: saddle on the body, not the jack point. Lower it.";
        else if (m_Jack.Loaded)
            text = $"Jack holding the car   ·   tyre {Mathf.Max(0f, m_Jack.TyreClearance) * 100f:F1} cm up";
        else
            text = $"Jack: saddle {m_Jack.PointError * 100f:F0} cm from the jack point, {Mathf.Max(0f, m_Jack.SaddleGap) * 100f:F0} cm below it";
        if (m_Jack.ValveOpening > 0.02f)
            text += $"   ·   valve {m_Jack.ValveOpening * 100f:F0}% open";
        ShowLive(text, Mathf.Clamp01(m_Jack.TyreClearance / 0.05f));
    }

    void ShowLive(string text, float fill)
    {
        m_LiveRow.SetActive(true);
        m_Live.text = text;
        m_LiveBar.fillAmount = fill;
        m_LiveBar.color = fill > 0.95f ? m_MistakeColor : m_BarColor;
        if (m_HideLive != null)
            StopCoroutine(m_HideLive);
        m_HideLive = StartCoroutine(HideLive());
    }

    IEnumerator HideLive()
    {
        yield return new WaitForSeconds(4f);
        m_LiveRow.SetActive(false);
    }

    void UpdateStatus()
    {
        var t = TrainingSession.Duration;
        var mistakes = TrainingSession.Mistakes.Count;
        var score = TrainingSession.Settings.Scored ? $"  ·  {TrainingSession.Score} pts" : "";
        var slips = mistakes == 0 ? "" : $"  ·  <color=#FF8066>{mistakes} to fix</color>";
        m_Status.text = $"{TrainingSession.Settings.Title}{score}{slips}  ·  {(int)t / 60}:{(int)t % 60:00}";
    }

    void ShowFeedback(string text, Color color, float seconds = 6f)
    {
        m_Feedback.text = text;
        m_Feedback.color = color;
        if (m_ClearFeedback != null)
            StopCoroutine(m_ClearFeedback);
        m_ClearFeedback = StartCoroutine(ClearFeedback(seconds));
    }

    IEnumerator ClearFeedback(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        m_Feedback.text = "";
    }
}
