using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;

// Gets the trainee into and out of the driver's seat: fade out, place the head at the seat's eye point facing
// forward (movement off while seated), fade in. Getting out puts them back by the door.
public class SeatPlayer : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] XROrigin m_Origin;
    [SerializeField] SceneFader m_Fader;
    [SerializeField] Transform m_SeatEye;
    [SerializeField] Transform m_ExitPoint;
    [SerializeField, Tooltip("The seat's own click collider: off while seated, or every ray from inside the cabin hits it before the dashboard.")] Collider m_SeatCollider;
    [SerializeField, Min(0f)] float m_FadeTime = 0.4f;

    public UnityEvent onSeated = new UnityEvent();
    public UnityEvent onExited = new UnityEvent();

    bool m_Busy;

    public bool Seated { get; private set; }

    // Only when the job card says so: in before the safety steps, out after them.
    public void SitIn()
    {
        if (!Seated && !m_Busy && m_Flow.IsCurrent(TrainingStep.GetIn))
            StartCoroutine(Move(true));
    }

    public void GetOut()
    {
        if (Seated && !m_Busy && m_Flow.IsCurrent(TrainingStep.GetOut))
            StartCoroutine(Move(false));
    }

    IEnumerator Move(bool sit)
    {
        m_Busy = true;
        yield return m_Fader.FadeToBlack(m_FadeTime);
        var move = MovePlayer.Instance;
        move.MoveEnabled(!sit);
        move.TeleportEnabled(!sit);
        move.GravityEnabled(!sit);
        var target = sit ? m_SeatEye : m_ExitPoint;
        var forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
        var camForward = Vector3.ProjectOnPlane(m_Origin.Camera.transform.forward, Vector3.up);
        m_Origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camForward, forward, Vector3.up));
        if (sit)
            m_Origin.MoveCameraToWorldLocation(target.position);
        else
        {
            // standing: keep the real head height, put the feet on the exit point
            var cam = m_Origin.Camera.transform.position;
            m_Origin.transform.position += new Vector3(target.position.x - cam.x, target.position.y - m_Origin.transform.position.y, target.position.z - cam.z);
        }
        Seated = sit;
        m_SeatCollider.enabled = !sit;
        Debug.Log(sit ? "[Seat] Seated in driver's seat" : "[Seat] Out of the car");
        yield return m_Fader.FadeFromBlack(m_FadeTime);
        m_Busy = false;
        (sit ? onSeated : onExited).Invoke();
    }
}
