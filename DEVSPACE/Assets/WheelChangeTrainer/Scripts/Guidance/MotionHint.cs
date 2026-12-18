using TMPro;
using UnityEngine;

// Animated arrow + label at a part showing the movement to make (pull up, twist, pump...). Slide arrows move
// along their local -Y; turn arrows swing around their local Z. The label sits beside the part (joined by a
// leader line), always faces the trainee and grows with distance so it reads the same size. Starts hidden.
public class MotionHint : MonoBehaviour
{
    [SerializeField] Transform m_Arrow;
    [SerializeField] TMP_Text m_Label;
    [SerializeField, Tooltip("Label text + backing plate; billboarded and distance-scaled.")] Transform m_LabelRoot;
    [SerializeField] Transform m_Viewer;
    [SerializeField] string m_Text = "Pull up";
    [SerializeField] bool m_Rotary;
    [SerializeField] float m_Distance = 0.06f;
    [SerializeField] float m_Angle = 50f;
    [SerializeField] float m_Period = 0.9f;
    [SerializeField, Tooltip("Optional: a loose part the hint stays with (e.g. the chock to pick up).")] Transform m_Follow;
    [SerializeField] Vector3 m_FollowOffset;

    Vector3 m_RestPosition;
    Quaternion m_RestRotation;

    void Awake()
    {
        m_RestPosition = m_Arrow.localPosition;
        m_RestRotation = m_Arrow.localRotation;
        m_Label.text = m_Text;
    }

    void OnEnable()
    {
        LeanTween.cancel(m_Arrow.gameObject);
        m_Arrow.localPosition = m_RestPosition;
        m_Arrow.localRotation = m_RestRotation;
        Track();
        LeanTween.value(m_Arrow.gameObject, 0f, 1f, m_Period).setEaseInOutSine().setLoopClamp().setOnUpdate(Animate);
    }

    void OnDisable() => LeanTween.cancel(m_Arrow.gameObject);

    public void Show(bool on) => gameObject.SetActive(on);

    void Animate(float t)
    {
        Track();
        if (m_Rotary)
            m_Arrow.localRotation = m_RestRotation * Quaternion.AngleAxis(m_Angle * t, Vector3.forward);
        else
            m_Arrow.localPosition = m_RestPosition + m_RestRotation * Vector3.down * (m_Distance * t);
    }

    // Runs with the arrow tween, so only while the hint is showing.
    void Track()
    {
        if (m_Follow != null)
            transform.position = m_Follow.position + m_FollowOffset;
        if (m_Viewer == null)
            return;
        var toLabel = m_LabelRoot.position - m_Viewer.position;
        m_LabelRoot.rotation = Quaternion.LookRotation(toLabel, Vector3.up);
        m_LabelRoot.localScale = Vector3.one * Mathf.Clamp(toLabel.magnitude / 0.8f, 1f, 3f) / Mathf.Max(0.01f, transform.lossyScale.x);
    }
}
