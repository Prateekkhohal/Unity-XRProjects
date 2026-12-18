using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// The five front-left wheel nuts: thread constants (M12 x 1.5), turning them by wrench or by hand (the hub turns
// instead when the nut resists more than the hub is held), and judging the job: crack order, star pattern,
// final torque, over-torque, wrong tool, cross-threading, dropped nuts.
public class WheelNuts : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] WheelHub m_Hub;
    [SerializeField] WheelMount m_Mount;
    [SerializeField] LugNut[] m_Nuts;
    [SerializeField, Tooltip("Each nut's glow, same order as the nuts: turns green once that nut is done for the step.")] Highlightable[] m_Glows;
    [SerializeField, Tooltip("NutSeat_1..5: +Y points out of each stud.")] Transform[] m_Seats;
    [SerializeField] Collider m_Floor;
    [SerializeField, Tooltip("Tightening-order labels on the hub, shown in modes that teach the star pattern.")] GameObject m_OrderLabels;

    [Header("Thread (M12 x 1.5)")]
    [SerializeField] float m_Pitch = 0.0015f;
    [SerializeField] float m_ThreadTurns = 6f;
    [SerializeField, Tooltip("Nm per degree turned past seating.")] float m_ClampStiffness = 1.5f;
    [SerializeField] float m_RunningTorque = 3f;
    [SerializeField, Tooltip("Breakaway = this x the torque it was tightened to.")] float m_BreakawayFactor = 1.1f;
    [SerializeField] float m_FingerTorque = 5f;
    [SerializeField, Tooltip("A cross-threaded nut binds after this many degrees.")] float m_CrossThreadBind = 200f;

    [Header("Specification")]
    [SerializeField] float m_SnugTorque = 20f;
    [SerializeField, Tooltip("Hex of this car's wheel nuts (Toyota M12x1.5: 21 mm).")] int m_NutHexMm = 21;
    [SerializeField, Tooltip("Owner's manual: 103 N·m.")] float m_SpecTorque = 103f;
    [SerializeField, Tooltip("Lowest acceptable final torque (torque-wrench tolerance).")] float m_SpecMin = 98f;
    [SerializeField, Tooltip("Owner's manual: slightly loosen each nut (one turn) before jacking.")] float m_LoosenDegrees = 300f;
    [SerializeField] float m_OverTorque = 125f;
    [SerializeField, Tooltip("Tightening past this with a plain spanner is guessing, not torquing.")] float m_SpannerLimit = 60f;

    [Header("Feedback")]
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_CrackClip;
    [SerializeField] AudioClip m_SeatClip;
    [SerializeField, Tooltip("Soft metal tick while a nut runs on its thread.")] AudioClip m_TurnClip;
    [SerializeField, Min(1f)] float m_TurnTickDegrees = 30f;

    public UnityEvent onAllCracked = new UnityEvent();
    public UnityEvent onAllRemoved = new UnityEvent();
    public UnityEvent onAllStarted = new UnityEvent();
    public UnityEvent onAllSnug = new UnityEvent();
    public UnityEvent onAllTorqued = new UnityEvent();

    public event Action<LugNut> NutChanged;
    public event Action<LugNut, float, bool> TorqueApplied;

    float m_LastThread;
    float m_TurnSinceTick;
    readonly List<int> m_SnugOrder = new List<int>();
    readonly List<int> m_TorqueOrder = new List<int>();
    readonly HashSet<LugNut> m_CrossWarned = new HashSet<LugNut>();
    readonly HashSet<LugNut> m_OverWarned = new HashSet<LugNut>();
    bool m_Cracked, m_Removed, m_Started, m_Snug, m_Torqued, m_StarSnugWarned, m_StarTorqueWarned, m_AirWarned, m_ToolWarned, m_SlipWarned;

    public float Pitch => m_Pitch;
    public float ThreadDegrees => m_ThreadTurns * 360f;
    public float ClampStiffness => m_ClampStiffness;
    public float RunningTorque => m_RunningTorque;
    public float BreakawayFactor => m_BreakawayFactor;
    public float CrossThreadBind => m_CrossThreadBind;
    public int NutHexMm => m_NutHexMm;
    public float SpecTorque => m_SpecTorque;
    public float SpecMin => m_SpecMin;
    public Collider WheelHull => m_Mount != null ? m_Mount.Hull : null;
    public float OverTorque => m_OverTorque;
    public Collider Floor => m_Floor;
    public WheelHub Hub => m_Hub;
    public IReadOnlyList<LugNut> Nuts => m_Nuts;
    public IReadOnlyList<int> SnugOrder => m_SnugOrder;
    public IReadOnlyList<int> TorqueOrder => m_TorqueOrder;
    public Transform Seat(int stud) => m_Seats[stud - 1];
    DifficultySettings Settings => TrainingSession.Settings;
    TrainingStep CurrentStep => m_Flow.Current != null ? m_Flow.Current.step : TrainingStep.CrackNuts;
    public TrainingStep Step => CurrentStep;
    public float LoosenDegrees => m_LoosenDegrees;

    readonly HashSet<LugNut> m_Loosened = new HashSet<LugNut>();

    // Loosened a turn on the ground; latched, so the wrench nudging it back as it comes off doesn't undo it.
    bool Loosened(LugNut n)
    {
        if (n.State == NutState.Off || n.State == NutState.Threaded && n.ThreadDeg <= ThreadDegrees - m_LoosenDegrees)
            m_Loosened.Add(n);
        return m_Loosened.Contains(n);
    }

    // Whether a nut is done for the current step.
    bool NutDone(LugNut n) => CurrentStep switch
    {
        TrainingStep.CrackNuts => Loosened(n),
        TrainingStep.RemoveNuts => n.State == NutState.Off,
        TrainingStep.HandStartNuts => n.Stud > 0 && (n.ThreadDeg >= 360f || n.State == NutState.Clamped),
        TrainingStep.SnugNuts => n.State == NutState.Clamped && n.ClampTorque >= m_SnugTorque,
        TrainingStep.TorqueNuts => n.State == NutState.Clamped && n.ClampTorque >= m_SpecMin,
        _ => false,
    };

    // Each nut's glow turns green once it is done for this step, so the player sees which are finished.
    void ShowDone()
    {
        for (var i = 0; i < m_Nuts.Length && i < m_Glows.Length; i++)
            if (m_Glows[i] != null)
                m_Glows[i].SetDone(NutDone(m_Nuts[i]));
    }

    // How many nuts are done for the current step (for the popup's tally); -1 when the step is not about nuts.
    public int DoneCount()
    {
        var done = 0;
        foreach (var n in m_Nuts)
            if (NutDone(n))
                done++;
        var nutStep = CurrentStep == TrainingStep.CrackNuts || CurrentStep == TrainingStep.RemoveNuts || CurrentStep == TrainingStep.HandStartNuts || CurrentStep == TrainingStep.SnugNuts || CurrentStep == TrainingStep.TorqueNuts;
        return nutStep ? done : -1;
    }

    public int NutCount => m_Nuts.Length;
    public float SnugTorque => m_SnugTorque;

    // Which way an assisted turn goes in the current step: -1 loosens (taking the wheel off), +1 tightens.
    // Turn assist: undo the nuts while taking the wheel off, do them up while fitting it, nothing in the other steps.
    public float AssistDirection => CurrentStep switch
    {
        TrainingStep.CrackNuts or TrainingStep.RemoveNuts => -1f,
        TrainingStep.HandStartNuts or TrainingStep.SnugNuts or TrainingStep.TorqueNuts => 1f,
        _ => 0f,
    };

    void OnEnable() => m_Flow.StepStarted += OnStepStarted;
    void OnDisable() => m_Flow.StepStarted -= OnStepStarted;

    void OnStepStarted(ChapterFlow.StepDefinition step, int index, int count)
    {
        ShowDone();
        if (m_OrderLabels != null)
            m_OrderLabels.SetActive(Settings.ShowNutOrder && (step.step == TrainingStep.SnugNuts || step.step == TrainingStep.TorqueNuts));
    }

    // Resistance a wrench feels for turning the nut by d degrees: the nut's own, unless the hub gives first.
    public float Resistance(LugNut nut, float d, out bool hubTurns)
    {
        var r = nut.Resistance(d);
        // with the strength assist (Easy/Medium) a relaxing hand must not undo a tightened nut outside the loosening steps
        if (d < 0f && nut.State == NutState.Clamped && Settings.HandStrength > 1f && CurrentStep != TrainingStep.CrackNuts && CurrentStep != TrainingStep.RemoveNuts)
            r = float.PositiveInfinity;
        var hold = m_Hub.HoldTorque;
        hubTurns = r > hold;
        return hubTurns ? hold : r;
    }

    // A wrench turned the nut (or the whole wheel) by d degrees.
    public NutChange TurnByWrench(LugNut nut, float d, bool hubTurns, bool torqueWrench)
    {
        if (hubTurns)
        {
            m_Hub.Rotate(d);
            // only a mistake while taking the wheel off: tightening in the air just turns the wheel
            if (d < 0f && nut.State == NutState.Clamped && !m_AirWarned && (CurrentStep == TrainingStep.CrackNuts || CurrentStep == TrainingStep.RemoveNuts))
            {
                m_AirWarned = true;
                m_Flow.Mistake(CurrentStep, MistakeType.CrackedInAir);
            }
            return NutChange.None;
        }
        var change = nut.Turn(d);
        if (change == NutChange.Cracked)
            Debug.Log($"[Nuts] Nut {nut.Stud} cracked loose by {(torqueWrench ? "torque wrench" : "spanner")}");
        Judge(nut, d, torqueWrench);
        Report(nut, change);
        return change;
    }

    // Fingers turned the nut by d degrees (they can only manage a few Nm).
    public void TurnByHand(LugNut nut, float d)
    {
        if (Settings.AutoRunNuts && nut.State == NutState.Threaded && d > 0f)
            d *= 4f;
        var r = nut.Resistance(d);
        if (float.IsPositiveInfinity(r) && m_CrossWarned.Add(nut))
            m_Flow.Mistake(CurrentStep, MistakeType.CrossThreaded);
        if (r > m_FingerTorque)
            return;
        Report(nut, nut.Turn(d, true));
    }

    public void ReportTorque(LugNut nut, float nm, bool torqueWrench) => TorqueApplied?.Invoke(nut, nm, torqueWrench);

    // How far a socket (or a hand-held nut) is from snapping on: centre offset (m) and tilt (deg), for the on-screen rule.
    public event Action<LugNut, float, float, bool> AlignmentChanged;
    public void ReportAlignment(LugNut target, float radial, float angle, bool socket) => AlignmentChanged?.Invoke(target, radial, angle, socket);

    // Can this hand-held nut start on a stud? It must be square to the stud and right at its tip, with a wheel fitted.
    public bool TryStart(LugNut nut, Pose held, out int stud, out bool crossThreaded)
    {
        stud = 0;
        crossThreaded = false;
        if (m_Mount != null && !m_Mount.Seated)
            return false;
        var best = float.MaxValue;
        var nearest = float.MaxValue;
        var nearestAngle = 0f;
        for (var i = 1; i <= m_Seats.Length; i++)
        {
            if (Occupied(i))
                continue;
            var seat = m_Seats[i - 1];
            var tip = seat.TransformPoint(Vector3.up * (ThreadDegrees / 360f * m_Pitch));
            var offset = held.position - tip;
            var axial = Vector3.Dot(offset, seat.up);
            var radial = (offset - seat.up * axial).magnitude;
            var angle = Vector3.Angle(held.rotation * Vector3.up, seat.up);
            // easier modes snap a nut that is near the stud tip and roughly lined up, like a socket
            var reach = Mathf.Max(0f, Settings.CaptureDistance - 0.012f);
            if (axial > -0.03f - reach && axial < 0.04f + reach && radial < 0.08f && radial < nearest)
            {
                nearest = radial;
                nearestAngle = angle;
            }
            if (radial > Settings.CaptureDistance || axial < -0.006f - reach || axial > 0.012f + reach || angle > Settings.AlignmentTolerance || radial >= best)
                continue;
            best = radial;
            stud = i;
            crossThreaded = Settings.Mode == TrainingMode.Hard && angle > Settings.AlignmentTolerance * 0.5f;
        }
        if (stud == 0 && nearest < float.MaxValue)
            ReportAlignment(nut, nearest, nearestAngle, false);
        return stud > 0;
    }

    public void NutDropped(LugNut nut) => m_Flow.Mistake(CurrentStep, MistakeType.DroppedNut);

    public void SocketSlipped(LugNut nut)
    {
        if (!m_SlipWarned)
            m_Flow.Mistake(CurrentStep, MistakeType.WrongSocket);
        m_SlipWarned = true;
    }

    public bool AnyOnStuds()
    {
        foreach (var nut in m_Nuts)
            if (nut.Stud > 0)
                return true;
        return false;
    }

    bool Occupied(int stud)
    {
        foreach (var nut in m_Nuts)
            if (nut.Stud == stud)
                return true;
        return false;
    }

    void Judge(LugNut nut, float d, bool torqueWrench)
    {
        if (d <= 0f || nut.State != NutState.Clamped)
            return;
        var t = nut.ClampTorque;
        if (t >= m_SnugTorque && !m_SnugOrder.Contains(nut.Stud))
            Ordered(m_SnugOrder, nut.Stud, ref m_StarSnugWarned);
        if (t >= m_SpecMin && !m_TorqueOrder.Contains(nut.Stud))
            Ordered(m_TorqueOrder, nut.Stud, ref m_StarTorqueWarned);
        if (!torqueWrench && t > m_SpannerLimit && !m_ToolWarned)
        {
            m_ToolWarned = true;
            m_Flow.Mistake(CurrentStep, MistakeType.WrongToolFinalTorque);
        }
        // belongs to the torque step even when the last nut's pull carries on after the step has completed
        if (t > m_OverTorque && m_OverWarned.Add(nut))
            m_Flow.Mistake(TrainingStep.TorqueNuts, MistakeType.OverTorque);
    }

    // Star pattern: each nut tightened should be across the wheel (two studs on) from the previous one.
    void Ordered(List<int> order, int stud, ref bool warned)
    {
        if (order.Count > 0)
        {
            var gap = (stud - order[order.Count - 1] + 5) % 5;
            if (gap != 2 && gap != 3 && !warned)
            {
                warned = true;
                m_Flow.Mistake(CurrentStep, MistakeType.StarPattern);
            }
        }
        order.Add(stud);
    }

    void Report(LugNut nut, NutChange change)
    {
        Tick(nut);
        if (change == NutChange.Cracked)
            Play(m_CrackClip);
        else if (change == NutChange.Seated)
            Play(m_SeatClip);
        NutChanged?.Invoke(nut);
        Evaluate();
    }

    void Evaluate()
    {
        ShowDone();
        bool cracked = true, removed = true, started = true, snug = true, torqued = true;
        foreach (var n in m_Nuts)
        {
            // on the ground every nut is loosened about a turn, not just cracked
            cracked &= Loosened(n);
            removed &= n.State == NutState.Off;
            started &= n.Stud > 0 && (n.ThreadDeg >= 360f || n.State == NutState.Clamped);
            snug &= n.State == NutState.Clamped && n.ClampTorque >= m_SnugTorque;
            torqued &= n.State == NutState.Clamped && n.ClampTorque >= m_SpecMin;
        }
        Fire(cracked, ref m_Cracked, onAllCracked);
        Fire(removed, ref m_Removed, onAllRemoved);
        Fire(started, ref m_Started, onAllStarted);
        Fire(snug, ref m_Snug, onAllSnug);
        if (torqued && !m_Torqued)
            SaveReport();
        Fire(torqued, ref m_Torqued, onAllTorqued);
    }

    static void Fire(bool now, ref bool fired, UnityEvent e)
    {
        if (!now || fired)
            return;
        fired = true;
        e.Invoke();
    }

    void SaveReport()
    {
        var records = new List<TrainingSession.NutRecord>();
        foreach (var n in m_Nuts)
            records.Add(new TrainingSession.NutRecord { Stud = n.Stud, TorqueNm = n.ClampTorque, SnugOrder = m_SnugOrder.IndexOf(n.Stud) + 1, TorqueOrder = m_TorqueOrder.IndexOf(n.Stud) + 1 });
        TrainingSession.SetNutReport(records, m_SpecMin, m_OverTorque);
    }

    // A tick every few degrees a nut turns on its thread, so the player hears it running.
    void Tick(LugNut nut)
    {
        var turned = Mathf.Abs(nut.ThreadDeg - m_LastThread);
        m_LastThread = nut.ThreadDeg;
        if (nut.State != NutState.Threaded || turned > 90f)
            return;
        m_TurnSinceTick += turned;
        if (m_TurnSinceTick < m_TurnTickDegrees)
            return;
        m_TurnSinceTick = 0f;
        Play(m_TurnClip);
    }

    void Play(AudioClip clip)
    {
        if (clip != null)
            m_Audio.PlayOneShot(clip);
    }
}
