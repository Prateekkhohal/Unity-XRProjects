using UnityEngine;
using UnityEngine.Events;

// A dashboard switch: Press() (wired to XRI select, by fingertip poke or ray click) pushes it in and springs it back.
public class PushButton : MonoBehaviour
{
    [SerializeField] Transform m_Cap;
    [SerializeField, Tooltip("Press direction in the cap's parent space.")] Vector3 m_LocalPressDirection = Vector3.forward;
    [SerializeField] float m_Travel = 0.004f;
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_Clip;

    public UnityEvent onPressed = new UnityEvent();

    Vector3 m_Rest;

    void Awake() => m_Rest = m_Cap.localPosition;

    public void Press()
    {
        LeanTween.cancel(m_Cap.gameObject);
        m_Cap.localPosition = m_Rest;
        LeanTween.moveLocal(m_Cap.gameObject, m_Rest + m_LocalPressDirection.normalized * m_Travel, 0.08f).setLoopPingPong(1);
        if (m_Clip != null)
            m_Audio.PlayOneShot(m_Clip);
        onPressed.Invoke();
    }
}
