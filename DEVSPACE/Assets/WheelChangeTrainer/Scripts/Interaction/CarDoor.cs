using UnityEngine;
using UnityEngine.Events;

// The driver's door: Toggle() (wired to the handle's XRI select) swings it open or shut on its hinge.
public class CarDoor : MonoBehaviour
{
    [SerializeField] Transform m_Door;
    [SerializeField] Vector3 m_LocalAxis = Vector3.up;
    [SerializeField] float m_OpenAngle = 65f;
    [SerializeField] float m_Time = 0.9f;
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_OpenClip;
    [SerializeField] AudioClip m_CloseClip;

    public UnityEvent onOpened = new UnityEvent();
    public UnityEvent onClosed = new UnityEvent();

    Quaternion m_Closed;

    public bool IsOpen { get; private set; }

    void Awake() => m_Closed = m_Door.localRotation;

    public void Toggle() => SetOpen(!IsOpen);

    // Wired to the door-edge grab, which can only push the door shut.
    public void Close() => SetOpen(false);

    public void SetOpen(bool open)
    {
        if (open == IsOpen)
            return;
        IsOpen = open;
        LeanTween.cancel(m_Door.gameObject);
        var from = m_Door.localRotation;
        var to = open ? m_Closed * Quaternion.AngleAxis(m_OpenAngle, m_LocalAxis) : m_Closed;
        LeanTween.value(m_Door.gameObject, 0f, 1f, m_Time).setEase(open ? LeanTweenType.easeOutCubic : LeanTweenType.easeInCubic)
            .setOnUpdate(t => m_Door.localRotation = Quaternion.Slerp(from, to, t))
            .setOnComplete(() => (open ? onOpened : onClosed).Invoke());
        var clip = open ? m_OpenClip : m_CloseClip;
        if (clip != null)
            m_Audio.PlayOneShot(clip);
    }
}
