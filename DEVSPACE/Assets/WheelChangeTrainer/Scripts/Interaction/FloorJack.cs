using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Trolley floor jack. Grabbed by its body it rolls on the floor (it cannot be dragged while it holds the car).
// Each full stroke of the pump handle raises the arm hydraulically, unless the release valve is open. The saddle
// lifts the car only where it meets the jack point; anywhere else under the car it is a safety stop. Twisting the
// valve open lowers the arm, faster the more it is opened.
public class FloorJack : XRBaseGrabTransformer
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] XRGrabInteractable m_Interactable;

    [Header("Arm")]
    [SerializeField] Transform m_LiftArm;
    [SerializeField] Vector3 m_ArmAxis = Vector3.back;
    [SerializeField] float m_ArmMaxAngle = 45f;
    [SerializeField] float m_DegreesPerStroke = 4.5f;
    [SerializeField, Tooltip("Top of the saddle, in lift-arm space.")] Vector3 m_SaddleLocal;

    [Header("Car")]
    [SerializeField] Transform m_Car;
    [SerializeField] Transform m_CarPivot;
    [SerializeField] Vector3 m_CarAxis = Vector3.back;
    [SerializeField] Transform m_JackPoint;
    [SerializeField] Transform m_Hub;
    [SerializeField, Tooltip("Car body footprint half-size (x, z) in car space.")] Vector2 m_Footprint = new Vector2(0.85f, 2.1f);
    [SerializeField, Tooltip("Hard-mode distance the saddle may be off the jack point; easier modes widen it.")] float m_PointTolerance = 0.05f;
    [SerializeField, Tooltip("Scene starts with the jack in place holding the car up this much at the jack point (m).")] float m_StartLift;

    [Header("Release valve")]
    [SerializeField] Knob m_Valve;
    [SerializeField, Tooltip("Valve opening above which pump strokes just bypass.")] float m_BypassOpening = 0.1f;
    [SerializeField, Tooltip("Arm degrees per second with the valve fully open.")] float m_LowerRate = 14f;
    [SerializeField, Tooltip("Opening above which a loaded jack drops dangerously fast.")] float m_FastOpening = 0.6f;

    [Header("Feedback")]
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_PumpClip;
    [SerializeField] AudioClip m_ContactClip;
    [SerializeField] AudioClip m_LowerClip;

    public UnityEvent onPositioned = new UnityEvent();
    public UnityEvent onRaised = new UnityEvent();
    public UnityEvent onLowered = new UnityEvent();
    public event Action Changed;

    Quaternion m_ArmRest;
    Quaternion m_CarRest;
    float m_JackRestY;
    float m_HubRestY;
    float m_Lever;
    float m_Arm;
    bool m_Raised;
    bool m_BypassWarned, m_FastWarned;
    Coroutine m_Lowering;
    Vector3 m_GrabHand, m_GrabPos;
    float m_GrabHandYaw, m_GrabYaw;

    public bool Loaded { get; private set; }
    public bool Blocked { get; private set; }
    public float TyreClearance => m_Hub.position.y - m_HubRestY;
    public bool TyreClear => TyreClearance > 0.01f;
    public float ValveOpening => m_Valve.Value;
    public float SaddleGap => Loaded ? 0f : m_JackPoint.position.y - Saddle.y;
    public float PointError => Vector3.ProjectOnPlane(Saddle - m_JackPoint.position, Vector3.up).magnitude;
    Vector3 Saddle => m_LiftArm.TransformPoint(m_SaddleLocal);
    float Tolerance => m_PointTolerance * Mathf.Max(1f, TrainingSession.Settings.CaptureDistance / 0.012f);

    void Awake()
    {
        m_ArmRest = m_LiftArm.localRotation;
        m_CarRest = m_CarPivot.localRotation;
        m_JackRestY = m_JackPoint.position.y;
        m_HubRestY = m_Hub.position.y;
        m_Lever = Vector3.ProjectOnPlane(m_JackPoint.position - m_CarPivot.position, m_CarPivot.TransformDirection(m_CarAxis)).magnitude;
        if (m_StartLift <= 0f)
            return;
        // raise the arm until the saddle holds the car up by the start lift
        while (m_Arm < m_ArmMaxAngle && Saddle.y < m_JackRestY + m_StartLift)
            SetArmRotation(m_Arm + 0.25f);
        Loaded = true;
        m_Raised = true;
        UpdateCar();
    }

    protected void OnEnable()
    {
        m_Valve.onValueChanged.AddListener(OnValve);
        m_Interactable.selectExited.AddListener(OnReleased);
    }

    protected void OnDisable()
    {
        m_Valve.onValueChanged.RemoveListener(OnValve);
        m_Interactable.selectExited.RemoveListener(OnReleased);
    }

    // Wired to the pump handle Lever's onReachedMin (end of a down-stroke).
    public void Stroke()
    {
        if (m_Valve.Value > m_BypassOpening)
        {
            if (!m_BypassWarned)
                m_Flow.Mistake(CurrentStep, MistakeType.ValveOpenPumping);
            m_BypassWarned = true;
            return;
        }
        if (Blocked || m_Arm >= m_ArmMaxAngle)
            return;
        Play(m_PumpClip);
        LeanTween.cancel(m_LiftArm.gameObject);
        LeanTween.value(m_LiftArm.gameObject, m_Arm, Mathf.Min(m_Arm + m_DegreesPerStroke, m_ArmMaxAngle), 0.35f).setEaseOutSine().setOnUpdate(SetArm);
    }

    void SetArm(float angle)
    {
        SetArmRotation(angle);
        if (!Loaded && !Blocked && Saddle.y >= m_JackPoint.position.y - 0.002f)
            Contact();
        if (Loaded)
            UpdateCar();
        if (Loaded && !m_Raised && TyreClearance >= 0.03f)
        {
            m_Raised = true;
            onRaised.Invoke();
        }
        Changed?.Invoke();
    }

    void SetArmRotation(float angle)
    {
        m_Arm = angle;
        m_LiftArm.localRotation = m_ArmRest * Quaternion.AngleAxis(angle, m_ArmAxis);
    }

    // The saddle has reached the car's underside: on the jack point it takes the load, elsewhere it must stop.
    void Contact()
    {
        var local = m_Car.InverseTransformPoint(Saddle);
        if (PointError <= Tolerance)
        {
            Loaded = true;
            Play(m_ContactClip);
            Debug.Log($"[Jack] Saddle on the jack point ({PointError * 100f:F1} cm off)");
        }
        else if (Mathf.Abs(local.x) < m_Footprint.x && Mathf.Abs(local.z) < m_Footprint.y)
        {
            Blocked = true;
            LeanTween.cancel(m_LiftArm.gameObject);
            Play(m_ContactClip);
            m_Flow.Mistake(CurrentStep, MistakeType.WrongJackPoint);
            Debug.Log($"[Jack] Saddle hit the body {PointError * 100f:F0} cm from the jack point");
        }
    }

    // Under load the arm's arc would drag the saddle along the sill; a real trolley jack rolls on its wheels instead.
    void UpdateCar()
    {
        transform.position += Vector3.ProjectOnPlane(m_JackPoint.position - Saddle, Vector3.up);
        var lift = Mathf.Clamp(Saddle.y - m_JackRestY, 0f, m_Lever * 0.15f);
        m_CarPivot.localRotation = m_CarRest * Quaternion.AngleAxis(Mathf.Asin(lift / m_Lever) * Mathf.Rad2Deg, m_CarAxis);
    }

    void OnValve(float opening)
    {
        if (opening > 0.02f && m_Arm > 0f && m_Lowering == null)
            m_Lowering = StartCoroutine(Lower());
    }

    IEnumerator Lower()
    {
        Play(m_LowerClip);
        Blocked = false;
        while (m_Valve.Value > 0.02f && m_Arm > 0f)
        {
            var opening = m_Valve.Value;
            if (Loaded && opening >= m_FastOpening && !m_FastWarned)
            {
                m_FastWarned = true;
                m_Flow.Mistake(CurrentStep, MistakeType.LoweredTooFast);
            }
            SetArmRotation(Mathf.Max(0f, m_Arm - m_LowerRate * opening * opening * Time.deltaTime));
            if (Loaded && Saddle.y < m_JackRestY)
            {
                Loaded = false;
                m_CarPivot.localRotation = m_CarRest;
                Debug.Log("[Jack] Car back on its wheels");
                if (m_Raised)
                {
                    m_Raised = false;
                    onLowered.Invoke();
                }
            }
            else if (Loaded)
                UpdateCar();
            Changed?.Invoke();
            yield return null;
        }
        m_Lowering = null;
    }

    // Rolling the jack: it follows the hand across the floor and turns with it, staying on its wheels.
    public override void OnGrab(XRGrabInteractable grabInteractable)
    {
        var hand = grabInteractable.interactorsSelecting[0].transform;
        m_GrabHand = hand.position;
        m_GrabHandYaw = hand.eulerAngles.y;
        m_GrabPos = transform.position;
        m_GrabYaw = transform.eulerAngles.y;
    }

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        if (Loaded || Blocked)
        {
            targetPose = new Pose(transform.position, transform.rotation);
            return;
        }
        var hand = grabInteractable.interactorsSelecting[0].transform;
        var yaw = Mathf.DeltaAngle(m_GrabHandYaw, hand.eulerAngles.y);
        var turn = Quaternion.Euler(0f, yaw, 0f);
        var position = hand.position + turn * (m_GrabPos - m_GrabHand);
        position.y = m_GrabPos.y;
        targetPose = new Pose(position, Quaternion.Euler(0f, m_GrabYaw + yaw, 0f));
        Changed?.Invoke();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (m_Interactable.isSelected || Loaded)
            return;
        var snap = TrainingSession.Settings.PlacementSnap;
        if (snap > 0f && PointError > 0.005f && PointError <= snap)
        {
            var delta = Vector3.ProjectOnPlane(m_JackPoint.position - Saddle, Vector3.up);
            LeanTween.move(gameObject, transform.position + delta, 0.35f).setEaseOutCubic().setOnComplete(CheckPositioned);
            return;
        }
        CheckPositioned();
    }

    void CheckPositioned()
    {
        Changed?.Invoke();
        if (PointError <= Tolerance)
        {
            Debug.Log("[Jack] Positioned under the jack point");
            onPositioned.Invoke();
        }
    }

    TrainingStep CurrentStep => m_Flow.Current != null ? m_Flow.Current.step : TrainingStep.RaiseCar;

    void Play(AudioClip clip)
    {
        if (clip != null)
            m_Audio.PlayOneShot(clip);
    }
}
