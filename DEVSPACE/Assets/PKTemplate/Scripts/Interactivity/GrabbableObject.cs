using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

[Flags]
public enum AxisLock { None = 0, X = 1, Y = 2, Z = 4, XY = X | Y, XZ = X | Z, YZ = Y | Z, XYZ = X | Y | Z }

public enum GrabPoint { WhereGrabbed, AtAttachPoint }

// Also an XRI hover/select filter: disallowed sources can't highlight or grab (sockets are always allowed).
public class GrabbableObject : XRBaseGrabTransformer, IXRSelectFilter, IXRHoverFilter
{
    [SerializeField] XRGrabInteractable m_Interactable;

    [Header("Who can grab")]
    [SerializeField] XRInputSource m_AllowedSources = XRInputSource.Any;
    [Tooltip("Moves only while grabbed twice (any allowed sources); one grab just holds it in place. Forces Select Mode = Multiple.")]
    [FormerlySerializedAs("m_RequireBothHands")]
    [SerializeField] bool m_TwoHanded;

    [Header("Grab point")]
    [Tooltip("WhereGrabbed keeps the hand's offset; AtAttachPoint snaps the object's Attach Point into the hand.")]
    [SerializeField] GrabPoint m_GrabPoint = GrabPoint.WhereGrabbed;
    [SerializeField] Transform m_AttachPoint;

    [Header("Axis lock (parent space)")]
    [SerializeField] AxisLock m_LockPosition;
    [SerializeField] AxisLock m_LockRotation;
    [Tooltip("Clamp the local position to Min/Max on the unlocked axes (e.g. a slider's travel).")]
    [SerializeField] bool m_LimitPosition;
    [SerializeField] Vector3 m_MinPosition = new Vector3(-0.5f, -0.5f, -0.5f);
    [SerializeField] Vector3 m_MaxPosition = new Vector3(0.5f, 0.5f, 0.5f);

    [Header("Events (first grab / last release)")]
    public UnityEvent onGrabbed = new UnityEvent();
    public UnityEvent onReleased = new UnityEvent();

    // Per hand: a two-hand grab fires twice.
    public event Action<InteractorInfo> HandGrabbed;
    public event Action<InteractorInfo> HandReleased;

    Vector3 m_GrabLocalPosition;
    Vector3 m_GrabLocalEuler;

    // Run for one- and two-hand grabs, so locks and Two Handed apply in both.
    protected override RegistrationMode registrationMode => RegistrationMode.SingleAndMultiple;

    public XRGrabInteractable Interactable => m_Interactable;
    public XRInputSource AllowedSources => m_AllowedSources;
    public bool TwoHanded => m_TwoHanded;
    public InteractorInfo LastGrab { get; private set; }
    public bool IsHeld => m_Interactable.isSelected;
    public int HandCount => m_Interactable.interactorsSelecting.Count;

    // IsHeldBy(XRInputSource.Left) = either left device; IsHeldBy(XRInputSource.LeftController) = exactly that.
    public bool IsHeldBy(XRInputSource mask)
    {
        foreach (var interactor in m_Interactable.interactorsSelecting)
            if (InteractorInfo.From(interactor, m_Interactable).Is(mask))
                return true;
        return false;
    }

    public bool CanBeGrabbedBy(InteractorInfo info) =>
        info.IsSocket || m_AllowedSources == XRInputSource.Any || info.Is(m_AllowedSources);

    public void SetAllowedSources(XRInputSource mask)
    {
        m_AllowedSources = mask;
        foreach (var interactor in m_Interactable.interactorsSelecting.ToArray())
            if (!CanBeGrabbedBy(InteractorInfo.From(interactor, m_Interactable)))
                m_Interactable.interactionManager.SelectExit(interactor, (IXRSelectInteractable)m_Interactable);
    }

    public void SetGrabEnabled(bool enabled) => m_Interactable.enabled = enabled;

    public void Release()
    {
        if (m_Interactable.isSelected)
            m_Interactable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)m_Interactable);
    }

    // Editor-time: push these settings onto the XRGrabInteractable so it is configured in the scene, not at runtime.
    void OnValidate()
    {
        if (m_Interactable == null)
            return;
        if (m_TwoHanded)
            m_Interactable.selectMode = InteractableSelectMode.Multiple;
        m_Interactable.useDynamicAttach = m_GrabPoint == GrabPoint.WhereGrabbed;
        m_Interactable.attachTransform = m_GrabPoint == GrabPoint.AtAttachPoint ? m_AttachPoint : null;
    }

    void OnEnable()
    {
        m_Interactable.selectFilters.Add(this);
        m_Interactable.hoverFilters.Add(this);
        m_Interactable.selectEntered.AddListener(OnSelectEntered);
        m_Interactable.selectExited.AddListener(OnSelectExited);
    }

    void OnDisable()
    {
        m_Interactable.selectEntered.RemoveListener(OnSelectEntered);
        m_Interactable.selectExited.RemoveListener(OnSelectExited);
        m_Interactable.selectFilters.Remove(this);
        m_Interactable.hoverFilters.Remove(this);
    }

    bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
        m_AllowedSources == XRInputSource.Any || CanBeGrabbedBy(InteractorInfo.From(interactor, interactable));

    bool IXRHoverFilter.Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) =>
        m_AllowedSources == XRInputSource.Any || CanBeGrabbedBy(InteractorInfo.From(interactor, interactable));

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        LastGrab = InteractorInfo.From(args.interactorObject, args.interactableObject);
        HandGrabbed?.Invoke(LastGrab);
        if (HandCount == 1)
            onGrabbed.Invoke();
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        HandReleased?.Invoke(InteractorInfo.From(args.interactorObject, args.interactableObject));
        if (!IsHeld)
            onReleased.Invoke();
    }

    public override void OnGrab(XRGrabInteractable grabInteractable)
    {
        m_GrabLocalPosition = transform.localPosition;
        m_GrabLocalEuler = transform.localEulerAngles;
    }

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        if (m_TwoHanded && HandCount < 2)
        {
            targetPose = new Pose(transform.position, transform.rotation);
            return;
        }

        var parent = transform.parent;
        var localPos = parent ? parent.InverseTransformPoint(targetPose.position) : targetPose.position;
        var localRot = parent ? Quaternion.Inverse(parent.rotation) * targetPose.rotation : targetPose.rotation;

        localPos = Lock(localPos, m_GrabLocalPosition, m_LockPosition);
        if (m_LimitPosition)
            localPos = Vector3.Max(m_MinPosition, Vector3.Min(m_MaxPosition, localPos));
        localRot = Quaternion.Euler(Lock(localRot.eulerAngles, m_GrabLocalEuler, m_LockRotation));

        targetPose.position = parent ? parent.TransformPoint(localPos) : localPos;
        targetPose.rotation = parent ? parent.rotation * localRot : localRot;
    }

    static Vector3 Lock(Vector3 value, Vector3 locked, AxisLock axes)
    {
        if ((axes & AxisLock.X) != 0) value.x = locked.x;
        if ((axes & AxisLock.Y) != 0) value.y = locked.y;
        if ((axes & AxisLock.Z) != 0) value.z = locked.z;
        return value;
    }
}
