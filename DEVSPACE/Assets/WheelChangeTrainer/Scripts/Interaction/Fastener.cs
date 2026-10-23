using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    public enum FastenerState
    {
        Detached = 0, // loose part, grabbable
        Threaded = 1, // on the stud, turns freely
        Seated = 2,   // bottomed out, torque building
        Tight = 3     // at / above target torque
    }

    /// <summary>
    /// A nut/bolt on a stud with a real thread model:
    /// push it onto the stud -> it captures, twist clockwise -> it travels down the thread,
    /// seats, then torque builds per degree. Loosening needs breakaway torque (bare hands can't),
    /// a lifted wheel spins so it can't be broken loose or final-torqued, over-torque is flagged.
    ///
    /// Setup: the nut's local +Y must point OUT of the stud (towards the technician).
    /// threadStart: empty at the outer end of the thread, +Y pointing outward along the stud.
    /// Needs on the same GameObject: Rigidbody, XRGrabInteractable (enabled), FastenerTwistInteractable (disabled).
    /// </summary>
    [RequireComponent(typeof(TrainingId))]
    [DefaultExecutionOrder(10)]
    public class Fastener : MonoBehaviour
    {
        static readonly List<Fastener> s_All = new List<Fastener>();
        public static IReadOnlyList<Fastener> All => s_All;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();

        [Header("Mounting")]
        [SerializeField] Transform threadStart;
        [SerializeField] float threadLength = 0.02f;
        [Tooltip("Gameplay-compressed: real M12x1.5 would be ~13 turns.")]
        [SerializeField] float turnsToSeat = 3f;
        [Tooltip("Distance from the nut pivot to its outer face, where a socket engages.")]
        [SerializeField] float engageFaceOffset = 0.01f;
        [SerializeField] FastenerState initialState = FastenerState.Tight;
        [Tooltip("Tick for left-hand threads or if your model's axis is flipped.")]
        [SerializeField] bool invertDirection;

        [Header("Hand threading capture")]
        [SerializeField] float captureRadius = 0.025f;
        [SerializeField] float captureAngle = 35f;
        [Tooltip("Optional: the stud only accepts nuts while this socket holds a part (e.g. a wheel on the hub).")]
        [SerializeField] PartSocket requiresPartIn;

        [Header("Torque (Nm)")]
        [SerializeField] string sizeId = "19mm";
        [SerializeField] float seatedTorque = 8f;
        [SerializeField] float targetTorque = 110f;
        [SerializeField] float maxTorque = 140f;
        [SerializeField] float torquePerDegree = 1.2f;
        [SerializeField] float breakawayTorque = 70f;

        [Header("Safety")]
        [Tooltip("When this actuator is above the threshold the wheel spins freely (vehicle lifted).")]
        [SerializeField] ActuatorBase spinsWhenActuatorAbove;
        [SerializeField] float spinThreshold = 0.3f;
        [SerializeField] float maxTorqueWhileSpinning = 25f;

        [Header("References (auto-filled)")]
        [SerializeField] XRGrabInteractable grab;
        [SerializeField] FastenerTwistInteractable twist;

        public FastenerState State { get; private set; }
        public float Torque { get; private set; }
        public float Travel01 => threadLength > 0f ? m_Travel / threadLength : 0f;
        public string SizeId => sizeId;
        public float TargetTorque => targetTorque;
        public float MaxTorque => maxTorque;
        public string Id => (m_Id != null ? m_Id : (m_Id = GetComponent<TrainingId>())).Id;
        public Vector3 Axis => threadStart ? threadStart.up : transform.up;
        public Quaternion MountRotation => threadStart ? threadStart.rotation : transform.rotation;
        public Vector3 EngagePoint => transform.position + Axis * engageFaceOffset;
        public bool IsSpinning => spinsWhenActuatorAbove != null && spinsWhenActuatorAbove.Value > spinThreshold;

        public event Action<Fastener> StateChanged;

        TrainingId m_Id;
        Rigidbody m_Body;
        float m_Travel;
        float m_Angle;
        float m_LastRaisedTorque = -999f;
        float m_TickAccum;
        bool m_OverTorqueFlagged;
        bool m_CaptureArmed = true;
        bool m_PendingDetach;
        IXRSelectInteractor m_DetachHolder;
        float m_LastNoticeTime = -999f;
        float m_LastSafetyTime = -999f;

        float TravelPerDegree => threadLength / Mathf.Max(0.1f, turnsToSeat * 360f);

        void Awake()
        {
            m_Id = GetComponent<TrainingId>();
            m_Body = GetComponent<Rigidbody>();
            if (!grab) grab = GetComponent<XRGrabInteractable>();
            if (!twist) twist = GetComponent<FastenerTwistInteractable>();

            State = initialState;
            switch (State)
            {
                case FastenerState.Detached: m_Travel = 0f; Torque = 0f; break;
                case FastenerState.Threaded: m_Travel = threadLength * 0.5f; Torque = 0f; break;
                case FastenerState.Seated: m_Travel = threadLength; Torque = seatedTorque; break;
                case FastenerState.Tight: m_Travel = threadLength; Torque = targetTorque; break;
            }

            ApplyMode();
            if (State != FastenerState.Detached) SnapToStud();
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        void Update()
        {
            if (State == FastenerState.Detached) TryCapture();
        }

        void LateUpdate()
        {
            if (m_PendingDetach) FinishDetach();
            if (State != FastenerState.Detached) SnapToStud();
        }

        // ------------------------------------------------------------ rotation API (tools + hands call this)

        /// <summary>Positive = tightening (clockwise viewed from outside).
        /// Returns the degrees actually turned, 0 when blocked. Tools use this to stall.</summary>
        public float ApplyRotation(float deltaDegrees, string toolId, float toolTorqueLimit)
        {
            if (State == FastenerState.Detached || m_PendingDetach || Mathf.Approximately(deltaDegrees, 0f)) return 0f;
            if (invertDirection) deltaDegrees = -deltaDegrees;

            float applied = deltaDegrees > 0f
                ? Tighten(deltaDegrees, toolId, toolTorqueLimit)
                : -Loosen(-deltaDegrees, toolId, toolTorqueLimit);

            if (!Mathf.Approximately(applied, 0f))
            {
                m_Angle += applied;
                m_TickAccum += Mathf.Abs(applied);
                if (m_TickAccum >= 45f)
                {
                    m_TickAccum = 0f;
                    if (State == FastenerState.Threaded) FeedbackManager.Play(FeedbackSound.Thread, transform.position, 0.5f);
                }
            }

            return invertDirection ? -applied : applied;
        }

        float Tighten(float deg, string tool, float limit)
        {
            float used = 0f;

            if (State == FastenerState.Threaded)
            {
                float remainingDeg = (threadLength - m_Travel) / TravelPerDegree;
                float step = Mathf.Min(deg, remainingDeg);
                m_Travel += step * TravelPerDegree;
                used += step;
                deg -= step;

                if (m_Travel >= threadLength - 1e-5f)
                {
                    m_Travel = threadLength;
                    Torque = seatedTorque;
                    SetState(FastenerState.Seated, tool);
                    FeedbackManager.Play(FeedbackSound.Snap, transform.position, 0.6f);
                    RaiseTorque(tool, true);
                }
            }

            if (deg > 0f && (State == FastenerState.Seated || State == FastenerState.Tight))
            {
                float cap = limit;
                if (IsSpinning)
                {
                    cap = Mathf.Min(cap, maxTorqueWhileSpinning);
                    if (Torque >= cap - 0.01f) Notice("The wheel spins in the air. Lower the vehicle before final torque.");
                }
                if (Torque >= cap - 0.01f) return used;

                float newTorque = Mathf.Min(Torque + deg * torquePerDegree, cap);
                used += (newTorque - Torque) / torquePerDegree;
                SetTorque(newTorque, tool);
            }

            return used;
        }

        float Loosen(float deg, string tool, float limit)
        {
            float used = 0f;

            if (State == FastenerState.Seated || State == FastenerState.Tight)
            {
                if (IsSpinning)
                {
                    if (Time.time - m_LastSafetyTime > 4f)
                    {
                        m_LastSafetyTime = Time.time;
                        TrainingEvents.RaiseMistake(MistakeType.SafetyViolation, Id,
                            "Wheel spins. Break lug nuts loose BEFORE lifting the vehicle.", 10f);
                    }
                    return 0f;
                }

                float required = State == FastenerState.Tight ? Mathf.Max(breakawayTorque, Torque * 0.8f) : Torque * 0.8f;
                if (limit < required)
                {
                    Notice(tool == TrainingManager.HandToolId
                        ? "Too tight to turn by hand. Use a wrench."
                        : "This tool can't break it loose.");
                    return 0f;
                }

                Torque = 0f;
                m_OverTorqueFlagged = false;
                SetState(FastenerState.Threaded, tool);
                RaiseTorque(tool, true);
                FeedbackManager.Play(FeedbackSound.Crack, transform.position);
            }

            if (State == FastenerState.Threaded)
            {
                float remaining = deg - used;
                m_Travel -= remaining * TravelPerDegree;
                used = deg;
                if (m_Travel <= 0f)
                {
                    m_Travel = 0f;
                    BeginDetach(tool);
                }
            }

            return used;
        }

        void SetTorque(float value, string tool)
        {
            Torque = value;

            if (State == FastenerState.Seated && Torque >= targetTorque * 0.97f)
                SetState(FastenerState.Tight, tool);

            if (Torque > maxTorque && !m_OverTorqueFlagged)
            {
                m_OverTorqueFlagged = true;
                TrainingEvents.RaiseMistake(MistakeType.OverTorque, Id,
                    $"Over-torqued: {Torque:0} Nm (spec {targetTorque:0} Nm, max {maxTorque:0}). Risk of stretched studs.", 15f, tool);
            }

            RaiseTorque(tool, false);
        }

        void RaiseTorque(string tool, bool force)
        {
            bool crossedTarget = m_LastRaisedTorque < targetTorque && Torque >= targetTorque;
            if (!force && !crossedTarget && Mathf.Abs(Torque - m_LastRaisedTorque) < 1f) return;
            m_LastRaisedTorque = Torque;
            TrainingEvents.Raise(TrainingEventType.FastenerTorqueChanged, Id, tool, Torque);
        }

        void SetState(FastenerState newState, string tool)
        {
            if (State == newState) return;
            State = newState;
            TrainingEvents.Raise(TrainingEventType.FastenerStateChanged, Id, tool, (int)newState, newState.ToString());
            StateChanged?.Invoke(this);
        }

        void Notice(string message)
        {
            if (Time.time - m_LastNoticeTime < 3f) return;
            m_LastNoticeTime = Time.time;
            TrainingEvents.RaiseNotice(Id, message);
        }

        // ------------------------------------------------------------ capture / detach

        void TryCapture()
        {
            if (!threadStart) return;

            float dist = Vector3.Distance(transform.position, threadStart.position);
            if (!m_CaptureArmed)
            {
                if (dist > captureRadius * 2.5f) m_CaptureArmed = true;
                return;
            }

            if (dist > captureRadius) return;
            if (Vector3.Angle(transform.up, threadStart.up) > captureAngle) return;
            if (requiresPartIn != null && !requiresPartIn.hasSelection) return;

            IXRSelectInteractor holder = grab != null && grab.isSelected ? grab.firstInteractorSelecting : null;

            // Keep the nut's current spin so it doesn't visibly pop.
            var projected = Vector3.ProjectOnPlane(transform.forward, threadStart.up);
            m_Angle = projected.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(threadStart.forward, projected, threadStart.up) : 0f;
            m_Travel = 0f;
            Torque = 0f;
            m_OverTorqueFlagged = false;

            SetState(FastenerState.Threaded, holder != null ? TrainingManager.HandToolId : "");
            ApplyMode();
            SnapToStud();
            FeedbackManager.Play(FeedbackSound.Thread, transform.position);

            if (holder != null && twist != null)
            {
                FeedbackManager.Haptic(holder, 0.4f, 0.06f);
                StartCoroutine(TransferSelection(holder, twist));
            }
        }

        void BeginDetach(string tool)
        {
            m_DetachHolder = twist != null && twist.isSelected ? twist.firstInteractorSelecting : null;
            m_PendingDetach = true;
            SetState(FastenerState.Detached, tool);
        }

        void FinishDetach()
        {
            m_PendingDetach = false;
            m_CaptureArmed = false;
            Torque = 0f;

            if (threadStart) transform.position = threadStart.position + threadStart.up * 0.006f;
            ApplyMode();
            FeedbackManager.Play(FeedbackSound.Snap, transform.position, 0.4f);

            // If a hand was spinning it off, the nut stays in that hand.
            if (m_DetachHolder != null && grab != null) StartCoroutine(TransferSelection(m_DetachHolder, grab));
            m_DetachHolder = null;
        }

        void ApplyMode()
        {
            bool attached = State != FastenerState.Detached;
            // Order matters: disable before enable so the shared collider is re-registered cleanly.
            if (attached)
            {
                if (grab) grab.enabled = false;
                if (m_Body) { m_Body.isKinematic = true; m_Body.useGravity = false; }
                if (twist) twist.enabled = true;
            }
            else
            {
                if (twist) twist.enabled = false;
                if (m_Body) { m_Body.isKinematic = false; m_Body.useGravity = true; }
                if (grab) grab.enabled = true;
            }
        }

        void SnapToStud()
        {
            if (!threadStart) return;
            transform.SetPositionAndRotation(
                threadStart.position - threadStart.up * m_Travel,
                threadStart.rotation * Quaternion.AngleAxis(m_Angle, Vector3.up));
        }

        static IEnumerator TransferSelection(IXRSelectInteractor interactor, XRBaseInteractable target)
        {
            yield return null;
            if (interactor == null || target == null || !target.isActiveAndEnabled) yield break;
            if (!interactor.isSelectActive) yield break; // hand already let go
            var manager = target.interactionManager;
            if (manager != null && target.IsSelectableBy(interactor))
                manager.SelectEnter(interactor, (IXRSelectInteractable)target);
        }

        void OnDrawGizmosSelected()
        {
            if (!threadStart) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(threadStart.position, captureRadius);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(threadStart.position, threadStart.position - threadStart.up * threadLength);
        }
    }
}
