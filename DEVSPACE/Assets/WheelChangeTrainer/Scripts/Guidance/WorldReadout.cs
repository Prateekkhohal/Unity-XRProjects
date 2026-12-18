using System.Collections;
using TMPro;
using UnityEngine;

// A small live reading floating at the work (torque above the nut being turned, tyre lift above the wheel), facing
// the player, because with both hands on a tool the hand popup is out of sight. Moves only when a reading changes
// and hides itself a moment after the last one.
public class WorldReadout : MonoBehaviour
{
    [SerializeField, Tooltip("Optional: torque readings.")] WheelNuts m_Nuts;
    [SerializeField, Tooltip("Optional: jack readings.")] FloorJack m_Jack;
    [SerializeField] Transform m_JackAnchor;
    [SerializeField] Vector3 m_NutOffset = new Vector3(0f, 0.14f, 0f);
    [SerializeField] Vector3 m_JackOffset = new Vector3(0f, 0.45f, 0f);
    [SerializeField] Transform m_Viewer;
    [SerializeField] Transform m_Root;
    [SerializeField] TMP_Text m_Text;
    [SerializeField, Tooltip("Progress bar under the text: the fill quad scales from the left.")] GameObject m_Bar;
    [SerializeField] Transform m_BarFill;
    [SerializeField] Renderer m_BarFillRenderer;
    [SerializeField] Material m_BarActive;
    [SerializeField] Material m_BarDone;
    [SerializeField] float m_BarWidth = 0.14f;
    [SerializeField, Min(0f)] float m_HideAfter = 2.5f;
    [SerializeField, Min(0.1f), Tooltip("Base size; it also grows with distance so it stays readable.")] float m_Size = 1.6f;
    [SerializeField] Color m_Normal = Color.white;
    [SerializeField] Color m_Good = new Color(0.45f, 0.9f, 0.5f);
    [SerializeField] Color m_Bad = new Color(1f, 0.5f, 0.4f);

    Coroutine m_Hide;

    void OnEnable()
    {
        if (m_Nuts != null)
        {
            m_Nuts.TorqueApplied += OnTorque;
            m_Nuts.AlignmentChanged += OnAlignment;
            m_Nuts.NutChanged += OnNutTurned;
        }
        if (m_Jack != null)
            m_Jack.Changed += OnJack;
    }

    void OnDisable()
    {
        if (m_Nuts != null)
        {
            m_Nuts.TorqueApplied -= OnTorque;
            m_Nuts.AlignmentChanged -= OnAlignment;
            m_Nuts.NutChanged -= OnNutTurned;
        }
        if (m_Jack != null)
            m_Jack.Changed -= OnJack;
    }

    void Start() => m_Root.gameObject.SetActive(false);

    void OnTorque(LugNut nut, float applied, bool torqueWrench)
    {
        // only a tight nut is worth a number (cracking, snugging, final torque); spinning one on or off is not
        if (nut.State != NutState.Clamped)
            return;
        var clamp = nut.ClampTorque;
        var color = clamp > m_Nuts.OverTorque ? m_Bad : clamp >= m_Nuts.SpecMin ? m_Good : m_Normal;
        var hint = torqueWrench ? $"\n<size=55%>clicks at {m_Nuts.SpecTorque:F0}</size>" : "";
        // the bar: loosening = how close to cracking it, tightening = how close to the target torque
        var loosening = m_Nuts.Step == TrainingStep.CrackNuts || m_Nuts.Step == TrainingStep.RemoveNuts;
        var target = m_Nuts.Step == TrainingStep.SnugNuts ? m_Nuts.SnugTorque : m_Nuts.SpecTorque;
        var progress = loosening ? applied / Mathf.Max(1f, nut.Breakaway) : clamp / target;
        Show($"{applied:F0} Nm{hint}", color, nut.transform.position + m_NutOffset, progress);
    }

    // The snap rule, live: how far off centre and how tilted, against this mode's limits.
    void OnAlignment(LugNut target, float radial, float angle, bool socket)
    {
        var s = TrainingSession.Settings;
        var cm = radial * 100f;
        var limitCm = s.CaptureDistance * 100f;
        var centred = cm <= limitCm;
        var square = angle <= s.AlignmentTolerance;
        var title = socket ? "Line up the socket" : "Hold the nut square on the stud";
        var off = $"<color={(centred ? "#73E680" : "#FFC726")}>{cm:F1} cm off (≤ {limitCm:F1})</color>";
        var tilt = $"<color={(square ? "#73E680" : "#FFC726")}>{angle:F0}° (≤ {s.AlignmentTolerance:F0}°)</color>";
        Show($"{title}\n<size=55%>{off}  ·  {tilt}</size>", m_Normal, target.transform.position + m_NutOffset);
    }

    // A nut running on its thread: how far through this step's turning it is.
    void OnNutTurned(LugNut nut)
    {
        if (nut.State != NutState.Threaded)
            return;
        var full = m_Nuts.ThreadDegrees;
        switch (m_Nuts.Step)
        {
            case TrainingStep.CrackNuts:
                var loosened = (full - nut.ThreadDeg) / m_Nuts.LoosenDegrees;
                Show(loosened >= 1f ? "Loose: next nut" : "Keep turning: about one turn", loosened >= 1f ? m_Good : m_Normal, nut.transform.position + m_NutOffset, loosened);
                break;
            case TrainingStep.RemoveNuts:
                Show("Spinning off", m_Normal, nut.transform.position + m_NutOffset, 1f - nut.ThreadDeg / full);
                break;
            case TrainingStep.HandStartNuts:
            case TrainingStep.SnugNuts:
                Show("Threading on", m_Normal, nut.transform.position + m_NutOffset, nut.ThreadDeg / full);
                break;
        }
    }

    void OnJack()
    {
        var lift = Mathf.Max(0f, m_Jack.TyreClearance) * 100f;
        var text = m_Jack.Blocked ? "Wrong spot: lower it" : m_Jack.Loaded ? $"Tyre {lift:F1} cm up" : "Under the jack point?";
        Show(text, m_Jack.Blocked ? m_Bad : lift > 1f ? m_Good : m_Normal, m_JackAnchor.position + m_JackOffset, m_Jack.Loaded ? lift / 5f : -1f);
    }

    void Show(string text, Color color, Vector3 position, float progress = -1f)
    {
        m_Bar.SetActive(progress >= 0f);
        if (progress >= 0f)
        {
            var p = Mathf.Clamp01(progress);
            m_BarFill.localScale = new Vector3(m_BarWidth * Mathf.Max(0.001f, p), m_BarFill.localScale.y, 1f);
            m_BarFill.localPosition = new Vector3(-m_BarWidth * 0.5f * (1f - p), m_BarFill.localPosition.y, m_BarFill.localPosition.z);
            m_BarFillRenderer.sharedMaterial = p >= 1f ? m_BarDone : m_BarActive;
        }
        m_Text.text = text;
        m_Text.color = color;
        m_Root.position = position;
        m_Root.rotation = Quaternion.LookRotation(position - m_Viewer.position, Vector3.up);
        m_Root.localScale = Vector3.one * (m_Size * Mathf.Clamp((position - m_Viewer.position).magnitude / 0.8f, 1f, 2.5f));
        m_Root.gameObject.SetActive(true);
        if (m_Hide != null)
            StopCoroutine(m_Hide);
        m_Hide = StartCoroutine(HideLater());
    }

    IEnumerator HideLater()
    {
        yield return new WaitForSeconds(m_HideAfter);
        m_Root.gameObject.SetActive(false);
        m_Hide = null;
    }
}
