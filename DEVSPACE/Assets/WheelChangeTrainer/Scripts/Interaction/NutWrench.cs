using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// A socket wrench. Once a socket is pushed square onto a nut the wrench is locked to that nut, and the hands drive
// it like real arms: each hand pulls its grip point with a stiff, strength-limited spring, the torque is lever arm
// x force about the nut axis, and the nut (or the hub) only turns while that torque beats its resistance.
// A torque wrench clicks and breaks over at its set torque. Let go, the wrench stays on the nut.
public class NutWrench : XRBaseGrabTransformer
{
    [SerializeField] XRGrabInteractable m_Interactable;
    [SerializeField] Rigidbody m_Body;
    [SerializeField] WheelNuts m_Nuts;
    [SerializeField] bool m_IsTorqueWrench;
    [SerializeField] float m_ClickTorque = 103f;
    [SerializeField] float m_BreakAngle = 6f;
    [SerializeField, Tooltip("N per metre the hand is ahead of its grip point.")] float m_HandStiffness = 4000f;
    [SerializeField, Tooltip("Most force one adult hand pulls with (N), before the difficulty's strength assist.")] float m_MaxHandForce = 450f;
    [SerializeField, Tooltip("A held wrench snagged this far behind the hands (on the cart, the car) jumps back to them.")] float m_CatchUpDistance = 0.35f;
    [SerializeField, Tooltip("Optional: the nut tray. In modes with placement snapping, a nut carried in the socket drops into it when held over it.")] Transform m_Tray;
    [SerializeField] float m_PullOffDistance = 0.08f;
    [SerializeField, Tooltip("Turn assist (trigger held): fastest it turns a free-running nut, degrees per second.")] float m_AssistSpeed = 120f;
    [SerializeField] float m_SeatDepth = 0.004f;
    [SerializeField, Tooltip("An oversize socket slips (rounding the nut) above this torque (Nm).")] float m_SlipTorque = 25f;
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_ClickClip;
    [SerializeField] AudioClip m_SlipClip;

    const float k_Step = 0.25f;

    readonly List<(WrenchSocket socket, LugNut nut)> m_Candidates = new List<(WrenchSocket, LugNut)>();
    readonly Dictionary<IXRSelectInteractor, Vector3> m_Grips = new Dictionary<IXRSelectInteractor, Vector3>();
    readonly HashSet<IXRSelectInteractor> m_Assisting = new HashSet<IXRSelectInteractor>();
    float m_AssistSign;
    LugNut m_Nut;
    WrenchSocket m_Socket;
    Vector3 m_LocalPosition;
    Quaternion m_LocalRotation;
    float m_Break;
    bool m_Clicked;
    LugNut m_Carried;
    float m_TipTime;
    float m_Stuck;

    protected override RegistrationMode registrationMode => RegistrationMode.SingleAndMultiple;

    public bool IsEngaged => m_Nut != null;
    public bool IsTorqueWrench => m_IsTorqueWrench;
    public float AppliedTorque { get; private set; }

    protected void OnEnable()
    {
        m_Interactable.selectExited.AddListener(OnReleased);
        m_Interactable.activated.AddListener(OnActivated);
        m_Interactable.deactivated.AddListener(OnDeactivated);
    }

    protected void OnDisable()
    {
        m_Interactable.selectExited.RemoveListener(OnReleased);
        m_Interactable.activated.RemoveListener(OnActivated);
        m_Interactable.deactivated.RemoveListener(OnDeactivated);
    }

    // Turn assist: while a hand holds its trigger it pushes the wrench round at full strength instead of following the hand.
    void OnActivated(ActivateEventArgs args)
    {
        // the direction is fixed when the trigger goes down: the step finishing mid-turn must not reverse it
        if (TrainingSession.Settings.TurnAssist && args.interactorObject is IXRSelectInteractor hand && m_Nuts.AssistDirection != 0f)
        {
            if (m_Assisting.Count == 0)
                m_AssistSign = m_Nuts.AssistDirection;
            m_Assisting.Add(hand);
        }
    }

    void OnDeactivated(DeactivateEventArgs args)
    {
        if (!(args.interactorObject is IXRSelectInteractor hand) || !m_Assisting.Remove(hand) || !IsEngaged || !m_Grips.ContainsKey(hand))
            return;
        // re-anchor where the hand is now, or its spring would yank the wrench back
        var pose = EngagedPose();
        m_Grips[hand] = Quaternion.Inverse(pose.rotation) * (hand.transform.position - pose.position);
    }

    public void AddCandidate(WrenchSocket socket, LugNut nut)
    {
        if (!m_Candidates.Contains((socket, nut)))
            m_Candidates.Add((socket, nut));
    }

    public void RemoveCandidate(WrenchSocket socket, LugNut nut) => m_Candidates.Remove((socket, nut));

    public override void OnGrabCountChanged(XRGrabInteractable grabInteractable, Pose targetPose, Vector3 localScale) => SyncGrips(new Pose(transform.position, transform.rotation));

    void SyncGrips(Pose pose)
    {
        var hands = m_Interactable.interactorsSelecting;
        var stale = new List<IXRSelectInteractor>();
        foreach (var g in m_Grips.Keys)
            if (!hands.Contains(g))
                stale.Add(g);
        foreach (var g in stale)
            m_Grips.Remove(g);
        foreach (var h in hands)
            if (!m_Grips.ContainsKey(h))
                m_Grips[h] = Quaternion.Inverse(pose.rotation) * (h.transform.position - pose.position);
    }

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            if (IsEngaged)
                targetPose = EngagedPose();
            return;
        }
        TipOutCarriedNut();
        if (!IsEngaged && CatchUp(targetPose))
            return;
        if (!IsEngaged && !TryEngage(targetPose))
            return;
        if (PulledOff())
        {
            Disengage();
            return;
        }
        Solve();
        if (IsEngaged)
            targetPose = EngagedPose();
    }

    // A held wrench caught on scenery stays behind the hands (velocity tracking can't pass through): after a moment it jumps back to them.
    bool CatchUp(Pose target)
    {
        m_Stuck = Vector3.Distance(target.position, transform.position) > m_CatchUpDistance ? m_Stuck + Time.deltaTime : 0f;
        if (m_Stuck < 0.4f)
            return false;
        m_Stuck = 0f;
        // back to the hands but keeping its own orientation, so a nut sitting in a socket stays in
        m_Body.position = target.position;
        m_Body.linearVelocity = Vector3.zero;
        m_Body.angularVelocity = Vector3.zero;
        transform.position = target.position;
        return true;
    }

    // Quasi-static: step the wrench while the hands' torque beats the resistance of the next half degree.
    void Solve()
    {
        var tau = 0f;
        var felt = float.PositiveInfinity;
        var steps = m_Assisting.Count > 0 ? Mathf.Max(1, Mathf.RoundToInt(m_AssistSpeed * Time.deltaTime / k_Step)) : 120;
        for (var i = 0; i < steps && IsEngaged; i++)
        {
            tau = Torque();
            if (Mathf.Abs(tau) < 0.5f)
                break;
            var d = Mathf.Sign(tau) * k_Step;
            // the wrench only feels the torque the nut resists with, so it clicks once that reaches the setting
            if (m_IsTorqueWrench && d > 0f && m_Nut.State == NutState.Clamped && (m_Clicked || m_Nuts.Resistance(m_Nut, d, out _) >= m_ClickTorque))
            {
                if (!m_Clicked && tau >= m_ClickTorque)
                    Click();
                if (m_Clicked && m_Break < m_BreakAngle)
                {
                    if (tau < m_ClickTorque * 0.97f)
                        break;
                    m_Break += k_Step;
                    continue;
                }
            }
            // a hand is a stiff spring on a long lever: never step past it, or the torque flips and the nut chatters
            if (Mathf.Sign(Torque(d)) != Mathf.Sign(tau))
                break;
            var resistance = m_Nuts.Resistance(m_Nut, d, out var hubTurns);
            // a socket bigger than the nut only grips the corners: it slips and rounds the nut
            if (m_Socket.SizeMm > m_Nuts.NutHexMm && resistance > m_SlipTorque && !hubTurns)
            {
                Slip();
                return;
            }
            felt = resistance;
            if (Mathf.Abs(tau) < resistance)
                break;
            if (m_Nuts.TurnByWrench(m_Nut, d, hubTurns, m_IsTorqueWrench) == NutChange.CameOff)
            {
                CarryOff();
                return;
            }
        }
        if (m_Clicked && tau < m_ClickTorque * 0.5f)
        {
            m_Clicked = false;
            m_Break = 0f;
        }
        // a turning nut pushes back with its resistance, a held one with all the hand gives
        AppliedTorque = Mathf.Min(Mathf.Abs(tau), felt);
        m_Nuts.ReportTorque(m_Nut, AppliedTorque, m_IsTorqueWrench);
    }

    // Sum over hands of (grip - nut centre) x spring force, about the outward nut axis; + tightens (clockwise from outside).
    // 'ahead' evaluates it with the wrench turned that many more degrees.
    float Torque(float ahead = 0f)
    {
        var pose = EngagedPose();
        var axis = m_Nut.Axis;
        var centre = m_Nut.transform.position;
        var turn = Quaternion.AngleAxis(ahead, axis);
        var strength = TrainingSession.Settings.HandStrength;
        var tau = 0f;
        foreach (var h in m_Interactable.interactorsSelecting)
        {
            if (!m_Grips.TryGetValue(h, out var local))
                continue;
            var grip = centre + turn * (pose.position + pose.rotation * local - centre);
            var force = m_Assisting.Contains(h)
                ? Vector3.Cross(axis, grip - centre).normalized * (m_MaxHandForce * strength * m_AssistSign)
                : Vector3.ClampMagnitude((h.transform.position - grip) * m_HandStiffness, m_MaxHandForce) * strength;
            tau += Vector3.Dot(Vector3.Cross(grip - centre, force), axis);
        }
        return tau;
    }

    Pose EngagedPose()
    {
        var turn = Quaternion.AngleAxis(m_Break, m_Nut.Axis);
        var rotation = turn * (m_Nut.transform.rotation * m_LocalRotation);
        var position = m_Nut.transform.position + turn * (m_Nut.transform.rotation * m_LocalPosition);
        return new Pose(position, rotation);
    }

    // The socket slides on when it is square to the nut, centred on it and pushed over it.
    bool TryEngage(Pose proposed)
    {
        var settings = TrainingSession.Settings;
        WrenchSocket bestSocket = null;
        LugNut bestNut = null;
        var bestScore = float.MaxValue;
        var bestUp = Vector3.up;
        LugNut nearNut = null;
        float nearRadial = float.MaxValue, nearAngle = 0f;
        foreach (var (socket, nut) in m_Candidates)
        {
            if (nut.Stud == 0 || nut.IsHeld || socket.SizeMm < m_Nuts.NutHexMm)
                continue;
            var socketPos = proposed.position + proposed.rotation * socket.LocalPosition;
            var socketUp = proposed.rotation * socket.LocalRotation * Vector3.up;
            var offset = socketPos - nut.transform.position;
            var axial = Vector3.Dot(offset, nut.Axis);
            var radial = (offset - nut.Axis * axial).magnitude;
            var angle = Vector3.Angle(socketUp, nut.Axis);
            if (radial < nearRadial && axial > -0.03f - settings.CaptureDistance && axial < 0.06f + settings.CaptureDistance)
            {
                nearNut = nut;
                nearRadial = radial;
                nearAngle = angle;
            }
            // easier modes behave like a socket: near enough and roughly lined up, it snaps square onto the nut
            if (angle > settings.AlignmentTolerance || radial > settings.CaptureDistance || axial < -0.01f - settings.CaptureDistance || axial > 0.035f + settings.CaptureDistance)
                continue;
            // with wide capture two nuts (or two ends of the spanner) can qualify: take the closest, best lined-up one
            var score = radial / Mathf.Max(0.001f, settings.CaptureDistance) + angle / Mathf.Max(1f, settings.AlignmentTolerance);
            if (score >= bestScore)
                continue;
            bestScore = score;
            bestSocket = socket;
            bestNut = nut;
            bestUp = socketUp;
        }
        if (bestNut == null)
        {
            // show the player how far off the snap they are (the rule for this mode)
            if (nearNut != null)
                m_Nuts.ReportAlignment(nearNut, nearRadial, nearAngle, true);
            return false;
        }
        var rotation = Quaternion.FromToRotation(bestUp, bestNut.Axis) * proposed.rotation;
        var position = bestNut.transform.position + bestNut.Axis * m_SeatDepth - rotation * bestSocket.LocalPosition;
        m_Nut = bestNut;
        m_Socket = bestSocket;
        m_LocalRotation = Quaternion.Inverse(bestNut.transform.rotation) * rotation;
        m_LocalPosition = Quaternion.Inverse(bestNut.transform.rotation) * (position - bestNut.transform.position);
        m_Break = 0f;
        m_Clicked = false;
        m_Grips.Clear();
        SyncGrips(new Pose(position, rotation));
        IgnoreWork(true);
        Debug.Log($"[Wrench] {name} {bestSocket.SizeMm} mm socket on nut {bestNut.Stud}");
        return true;
    }

    bool PulledOff()
    {
        var pose = EngagedPose();
        foreach (var h in m_Interactable.interactorsSelecting)
            if (m_Grips.TryGetValue(h, out var local) && Vector3.Dot(h.transform.position - (pose.position + pose.rotation * local), m_Nut.Axis) > m_PullOffDistance)
                return true;
        return false;
    }

    void Disengage()
    {
        IgnoreWork(false);
        m_Nut = null;
        m_Socket = null;
        m_Clicked = false;
        m_Break = 0f;
        AppliedTorque = 0f;
        m_Grips.Clear();
        SyncGrips(new Pose(transform.position, transform.rotation));
    }

    // A socket sits over its nut and against the wheel: the held wrench must not collide with either while on it.
    void IgnoreWork(bool ignore)
    {
        if (m_Nut == null)
            return;
        var hull = m_Nuts.WheelHull;
        foreach (var c in m_Interactable.colliders)
        {
            if (c == null || c.isTrigger)
                continue;
            Physics.IgnoreCollision(c, m_Nut.Collider, ignore);
            if (hull != null)
                Physics.IgnoreCollision(c, hull, ignore);
        }
    }

    void Click()
    {
        m_Clicked = true;
        Play(m_ClickClip);
        Haptics(1f, 0.08f);
    }

    void Slip()
    {
        Play(m_SlipClip);
        Haptics(0.8f, 0.2f);
        m_Nuts.SocketSlipped(m_Nut);
        Disengage();
    }

    void CarryOff()
    {
        m_Carried = m_Nut;
        m_Carried.CarryIn(m_Socket.transform);
        Disengage();
    }

    // A nut sitting in a socket falls out when the socket opening is held pointing down.
    void TipOutCarriedNut()
    {
        if (m_Carried == null)
            return;
        if (!m_Carried.InSocket)
        {
            m_Carried = null;
            return;
        }
        // over the tray (modes with placement snapping): it drops straight in, no tipping needed
        var socket = m_Carried.transform.parent;
        var snap = TrainingSession.Settings.PlacementSnap;
        if (m_Tray != null && socket != null && snap > 0f)
        {
            var offset = socket.position - m_Tray.position;
            if (new Vector2(offset.x, offset.z).magnitude < snap * 0.6f && offset.y > -0.05f && offset.y < 0.45f)
            {
                var nut = m_Carried;
                m_Carried = null;
                nut.DropAt(m_Tray.position + Vector3.up * 0.05f);
                return;
            }
        }
        // it falls out only when the opening points well down for a moment, not on a wobble while turning the wrench over
        // with tray snapping (Easy/Medium) only a deliberate upside-down tip spills it; Hard tips at 45 degrees
        var spill = snap > 0f ? 0.9f : 0.7f;
        m_TipTime = socket != null && Vector3.Dot(-socket.up, Vector3.down) > spill ? m_TipTime + Time.deltaTime : 0f;
        if (m_TipTime > (snap > 0f ? 0.5f : 0.2f))
        {
            m_TipTime = 0f;
            m_Carried.DropFromSocket();
            m_Carried = null;
        }
    }

    void OnReleased(SelectExitEventArgs args)
    {
        m_Assisting.Remove(args.interactorObject);
        if (m_Interactable.isSelected)
            return;
        m_Grips.Clear();
        if (!IsEngaged)
            return;
        // left hanging on the nut
        m_Body.isKinematic = true;
        var pose = EngagedPose();
        transform.SetPositionAndRotation(pose.position, pose.rotation);
        transform.SetParent(m_Nut.transform, true);
    }

    void Haptics(float amplitude, float duration)
    {
        foreach (var h in m_Interactable.interactorsSelecting)
            if (h is XRBaseInputInteractor input)
                input.SendHapticImpulse(amplitude, duration);
    }

    void Play(AudioClip clip)
    {
        if (clip != null)
            m_Audio.PlayOneShot(clip);
    }
}
