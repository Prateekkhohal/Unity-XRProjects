using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

public enum NutState { Off, Threaded, Clamped }

// One wheel nut as a threaded fastener: how far it is down the thread, and once seated how far it is turned past
// seating (clamp torque = stiffness x clamp angle). Loosening a clamped nut needs more than its breakaway torque.
// In the hand it is a free part; held square against a stud tip and twisted clockwise, it starts on the thread.
public class LugNut : XRBaseGrabTransformer
{
    static readonly Dictionary<Collider, LugNut> s_ByCollider = new Dictionary<Collider, LugNut>();

    [SerializeField] Collider m_Collider;
    [SerializeField] XRGrabInteractable m_Grab;
    [SerializeField] Rigidbody m_Body;
    [SerializeField] WheelNuts m_Wheel;
    [SerializeField, Tooltip("Stud this nut starts on (1-5), 0 if it starts off the wheel.")] int m_StartStud;
    [SerializeField, Tooltip("Torque it was last tightened to (Nm), if it starts on a stud.")] float m_StartTorque = 110f;
    [SerializeField, Tooltip("Hold still until first picked up (e.g. laid out in the tray).")] bool m_StartAtRest;
    [SerializeField, Tooltip("Turn assist (trigger held): degrees per second.")] float m_AssistSpeed = 180f;

    Quaternion m_LastHand;
    bool m_HasHand;
    float m_Turned;
    bool m_DropReported;
    Collider[] m_Tool;
    RigidbodyInterpolation m_Interpolation;
    Coroutine m_Release;

    public int Stud { get; private set; }
    public float ThreadDeg { get; private set; }
    public float ClampDeg { get; private set; }
    public float Breakaway { get; private set; }
    public bool CrossThreaded { get; private set; }
    public bool InSocket { get; private set; }
    public NutState State => Stud == 0 ? NutState.Off : ClampDeg > 0f ? NutState.Clamped : NutState.Threaded;
    public float ClampTorque => ClampDeg * m_Wheel.ClampStiffness;
    public Vector3 Axis => transform.up;
    public bool IsHeld => m_Grab.isSelected;
    public Collider Collider => m_Collider;

    public static bool TryGet(Collider c, out LugNut nut) => s_ByCollider.TryGetValue(c, out nut);

    void Awake()
    {
        m_Interpolation = m_Body.interpolation;
        if (m_StartStud > 0)
        {
            PutOnStud(m_StartStud, m_Wheel.ThreadDegrees, false);
            ClampDeg = m_StartTorque / m_Wheel.ClampStiffness;
            Breakaway = m_StartTorque * m_Wheel.BreakawayFactor;
            m_Turned = ThreadDeg + ClampDeg;
            UpdatePose();
        }
        else
            m_Body.isKinematic = m_StartAtRest;
    }

    protected void OnEnable()
    {
        s_ByCollider[m_Collider] = this;
        m_Grab.selectEntered.AddListener(OnGrabbed);
        m_Grab.selectExited.AddListener(OnReleased);
    }

    protected void OnDisable()
    {
        s_ByCollider.Remove(m_Collider);
        m_Grab.selectEntered.RemoveListener(OnGrabbed);
        m_Grab.selectExited.RemoveListener(OnReleased);
    }

    // Torque (Nm) needed to turn the nut by d degrees (+ = tighten) from where it is now.
    public float Resistance(float d)
    {
        switch (State)
        {
            case NutState.Clamped:
                return d > 0f ? ClampTorque + d * m_Wheel.ClampStiffness : Breakaway;
            case NutState.Threaded:
                if (CrossThreaded && d > 0f && ThreadDeg >= m_Wheel.CrossThreadBind)
                    return float.PositiveInfinity;
                return m_Wheel.RunningTorque;
            default:
                return 0f;
        }
    }

    // Turns the nut on its thread. Called through WheelNuts, which reports what happened. Unscrewed by hand it
    // just rests on the stud tip (it comes off when pulled away); a wrench spins it right off into the socket.
    public NutChange Turn(float d, bool byHand = false)
    {
        if (byHand && State == NutState.Threaded && ThreadDeg + d < 0f)
            d = -ThreadDeg;
        var change = NutChange.None;
        m_Turned += d;
        if (State == NutState.Clamped)
        {
            if (d > 0f)
            {
                ClampDeg += d;
                Breakaway = Mathf.Max(Breakaway, ClampTorque * m_Wheel.BreakawayFactor, m_Wheel.RunningTorque);
            }
            else
            {
                ClampDeg = 0f;
                Breakaway = 0f;
                ThreadDeg += d;
                change = NutChange.Cracked;
            }
        }
        else if (State == NutState.Threaded)
        {
            ThreadDeg += d;
            if (ThreadDeg >= m_Wheel.ThreadDegrees)
            {
                ClampDeg = ThreadDeg - m_Wheel.ThreadDegrees;
                ThreadDeg = m_Wheel.ThreadDegrees;
                Breakaway = Mathf.Max(ClampTorque * m_Wheel.BreakawayFactor, m_Wheel.RunningTorque);
                change = NutChange.Seated;
            }
            else if (ThreadDeg <= 0f && !byHand)
            {
                TakeOffStud();
                return NutChange.CameOff;
            }
        }
        UpdatePose();
        return change;
    }

    public Pose StudPose()
    {
        var seat = m_Wheel.Seat(Stud);
        var height = (m_Wheel.ThreadDegrees - ThreadDeg) / 360f * m_Wheel.Pitch;
        return new Pose(seat.TransformPoint(Vector3.up * height), seat.rotation * Quaternion.AngleAxis(m_Turned, Vector3.up));
    }

    void UpdatePose()
    {
        if (Stud == 0 || IsHeld)
            return;
        var pose = StudPose();
        transform.SetPositionAndRotation(pose.position, pose.rotation);
    }

    void PutOnStud(int stud, float threadDeg, bool crossThreaded)
    {
        Stud = stud;
        ThreadDeg = threadDeg;
        m_Turned = threadDeg;
        ClampDeg = 0f;
        CrossThreaded = crossThreaded;
        InSocket = false;
        m_Body.isKinematic = true;
        if (!IsHeld)
            transform.SetParent(m_Wheel.Seat(stud), true);
    }

    void TakeOffStud()
    {
        Stud = 0;
        ThreadDeg = 0f;
        ClampDeg = 0f;
        CrossThreaded = false;
        m_DropReported = false;
        if (!IsHeld)
            transform.SetParent(null, true);
    }

    // A nut spun off the end of the thread inside a socket stays in the socket until tipped out or taken.
    // A nut riding in a socket overlaps the tool's colliders; it must not collide with them while inside, or the
    // moment it falls free the physics pushes it out of the overlap and flings it across the bay.
    public void CarryIn(Transform socket)
    {
        InSocket = true;
        m_Body.isKinematic = true;
        // an interpolated kinematic body does not follow a moving parent
        m_Body.interpolation = RigidbodyInterpolation.None;
        transform.SetParent(socket, true);
        if (m_Release != null)
            StopCoroutine(m_Release);
        m_Tool = socket.GetComponentInParent<Rigidbody>().GetComponentsInChildren<Collider>();
        IgnoreTool(true);
    }

    // Out of the socket and set down at a point (the nut tray): body moved with it and still, so physics doesn't fling it.
    public void DropAt(Vector3 position)
    {
        DropFromSocket();
        transform.position = position;
        m_Body.position = position;
        m_Body.linearVelocity = Vector3.zero;
        m_Body.angularVelocity = Vector3.zero;
    }

    public void DropFromSocket()
    {
        InSocket = false;
        transform.SetParent(null, true);
        m_Body.interpolation = m_Interpolation;
        m_Body.isKinematic = false;
        m_Release = StartCoroutine(ReleaseFromTool());
    }

    IEnumerator ReleaseFromTool()
    {
        yield return new WaitForSeconds(0.5f);
        IgnoreTool(false);
        m_Release = null;
    }

    void IgnoreTool(bool ignore)
    {
        if (m_Tool == null)
            return;
        foreach (var c in m_Tool)
            Physics.IgnoreCollision(m_Collider, c, ignore);
        if (!ignore)
            m_Tool = null;
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (InSocket)
            m_Release = StartCoroutine(ReleaseFromTool());
        InSocket = false;
        m_HasHand = false;
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (IsHeld)
            return;
        if (Stud > 0)
        {
            transform.SetParent(m_Wheel.Seat(Stud), true);
            m_Body.isKinematic = true;
            UpdatePose();
        }
        else
        {
            transform.SetParent(null, true);
            m_Body.isKinematic = false;
        }
    }

    public override void OnGrab(XRGrabInteractable grabInteractable) => m_HasHand = false;

    // Held: free until it meets a stud tip square-on, then it rides the thread and turns with the wrist.
    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        var hand = grabInteractable.interactorsSelecting[0].transform;
        if (Stud == 0)
        {
            if (!m_Wheel.TryStart(this, targetPose, out var stud, out var cross))
                return;
            PutOnStud(stud, 0f, cross);
            m_HasHand = false;
        }

        if (m_HasHand && updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            var seat = m_Wheel.Seat(Stud);
            var twist = TwistAngle(hand.rotation * Quaternion.Inverse(m_LastHand), seat.up);
            // clockwise seen from outside (positive about the outward axis in Unity's left-handed space) tightens
            m_Wheel.TurnByHand(this, twist);
            // turn assist: the trigger spins the nut on (or off, while taking the wheel off) without twisting the wrist
            if (TrainingSession.Settings.TurnAssist && grabInteractable.interactorsSelecting[0] is XRBaseInputInteractor input && input.activateInput.ReadIsPerformed())
                m_Wheel.TurnByHand(this, m_Wheel.AssistDirection * m_AssistSpeed * Time.deltaTime);
            if (Stud > 0 && ThreadDeg < 30f && Vector3.Dot(hand.position - seat.position, seat.up) > 0.06f)
                TakeOffStud();
        }
        if (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            m_LastHand = hand.rotation;
            m_HasHand = true;
        }
        if (Stud > 0)
            targetPose = StudPose();
    }

    static float TwistAngle(Quaternion q, Vector3 axis)
    {
        var p = Vector3.Project(new Vector3(q.x, q.y, q.z), axis);
        var twist = new Quaternion(p.x, p.y, p.z, q.w);
        if (twist.w < 0f)
            twist = new Quaternion(-twist.x, -twist.y, -twist.z, -twist.w);
        twist.ToAngleAxis(out var angle, out var a);
        if (angle > 180f)
            angle -= 360f;
        return Vector3.Dot(a, axis) < 0f ? -angle : angle;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (m_Wheel == null || collision.collider == null)
        {
            Debug.LogWarning($"[Nut] {name} collision without wheel ({m_Wheel == null}) or collider ({collision.collider == null})");
            return;
        }
        if (Stud != 0 || IsHeld || m_DropReported || collision.collider != m_Wheel.Floor || collision.relativeVelocity.magnitude < 0.6f)
            return;
        m_DropReported = true;
        m_Wheel.NutDropped(this);
    }
}

public enum NutChange { None, Cracked, Seated, CameOff }
