using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Work spots: a step that needs the player somewhere (at the cart, kneeling at the wheel, by the jack) moves them there
// when it starts: a short pause for the success feedback, fade, face the work, stand or kneel, fade in. The popup's Go
// button takes them back to the current step's spot after wandering off. A spot can also have a carry spot: picking
// up the step's part (the chock) takes the player, part in hand, to where it goes.
public class WorkSpots : MonoBehaviour
{
    [Serializable]
    public class Spot
    {
        public TrainingStep step;
        [Tooltip("Where the player stands; its forward faces the work.")] public Transform point;
        public bool kneel;
        [Tooltip("Optional: where the instructions park while working here (beside the work, facing the player).")] public Transform panel;
        [Tooltip("Optional: grabbing this during the step moves the player, holding it, to the carry spot.")] public XRGrabInteractable carry;
        public Transform carryTo;
        public bool carryKneel;
    }

    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] XROrigin m_Origin;
    [SerializeField] SceneFader m_Fader;
    [SerializeField] PlayerHeight m_Height;
    [SerializeField] HandPopup m_Popup;
    [SerializeField] Spot[] m_Spots = Array.Empty<Spot>();
    [SerializeField, Tooltip("Move the player when a step starts or a carry part is picked up; otherwise only the Go button does.")] bool m_AutoMove;
    [SerializeField, Min(0f), Tooltip("Pause after a step completes so its success feedback is seen.")] float m_Delay = 0.8f;
    [SerializeField, Min(0f)] float m_FadeTime = 0.3f;

    Coroutine m_Move;
    Transform m_Docked;

    void OnEnable()
    {
        m_Flow.StepStarted += OnStepStarted;
        foreach (var s in m_Spots)
            if (s.carry != null)
                s.carry.selectEntered.AddListener(OnCarryGrabbed);
    }

    void OnDisable()
    {
        m_Flow.StepStarted -= OnStepStarted;
        foreach (var s in m_Spots)
            if (s.carry != null)
                s.carry.selectEntered.RemoveListener(OnCarryGrabbed);
    }

    void OnCarryGrabbed(SelectEnterEventArgs args)
    {
        var spot = Array.Find(m_Spots, s => s.carry != null && (IXRSelectInteractable)s.carry == args.interactableObject);
        if (!m_AutoMove || spot == null || !m_Flow.IsCurrent(spot.step) || spot.carryTo == null)
            return;
        if (m_Move != null)
            StopCoroutine(m_Move);
        m_Move = StartCoroutine(Move(spot.carryTo, spot.carryKneel, 0.2f, spot.carry, spot.step, null));
    }

    void OnStepStarted(ChapterFlow.StepDefinition step, int index, int count)
    {
        // the instructions park on the step's mount at the work (with or without moving the player); a step with none hands them back to the controller
        var spot = Array.Find(m_Spots, s => s.step == step.step);
        if (spot != null && spot.panel != null)
        {
            m_Popup.Dock(spot.panel);
            m_Docked = spot.panel;
        }
        else if (m_Docked != null)
        {
            m_Popup.Undock(m_Docked);
            m_Docked = null;
        }
        if (m_AutoMove && index > 0)
            GoTo(step.step, m_Delay);
    }

    // Wired to the popup's Go button.
    public void GoToCurrent()
    {
        if (m_Flow.Current != null)
            GoTo(m_Flow.Current.step, 0f);
    }

    void GoTo(TrainingStep step, float delay)
    {
        var spot = Array.Find(m_Spots, s => s.step == step);
        if (spot == null)
            return;
        if (m_Move != null)
            StopCoroutine(m_Move);
        m_Move = StartCoroutine(Move(spot.point, spot.kneel, delay, null, step, spot.panel));
    }

    IEnumerator Move(Transform point, bool kneel, float delay, XRGrabInteractable carried, TrainingStep step, Transform panel)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        yield return m_Fader.FadeToBlack(m_FadeTime);
        // a held part travels with the head, exactly (it follows the hand by physics and would otherwise fly through the car)
        var head = m_Origin.Camera.transform;
        var holding = carried != null && carried.isSelected;
        var relPos = holding ? head.InverseTransformPoint(carried.transform.position) : Vector3.zero;
        var relRot = holding ? Quaternion.Inverse(head.rotation) * carried.transform.rotation : Quaternion.identity;
        var forward = Vector3.ProjectOnPlane(point.forward, Vector3.up);
        var camForward = Vector3.ProjectOnPlane(m_Origin.Camera.transform.forward, Vector3.up);
        m_Origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camForward, forward, Vector3.up));
        // feet on the spot, real head height kept; kneeling is the rig's camera offset
        var cam = m_Origin.Camera.transform.position;
        m_Origin.transform.position += new Vector3(point.position.x - cam.x, 0f, point.position.z - cam.z);
        if (holding)
        {
            var body = carried.GetComponent<Rigidbody>();
            var pos = head.TransformPoint(relPos);
            var rot = head.rotation * relRot;
            carried.transform.SetPositionAndRotation(pos, rot);
            body.position = pos;
            body.rotation = rot;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        m_Height.SetKneeling(kneel);
        if (panel != null)
        {
            m_Popup.Dock(panel);
            m_Docked = panel;
        }
        else if (m_Docked != null)
        {
            m_Popup.Undock(m_Docked);
            m_Docked = null;
        }
        Debug.Log($"[Spot] {step}: {point.name}{(kneel ? ", kneeling" : "")}");
        yield return m_Fader.FadeFromBlack(m_FadeTime);
        m_Move = null;
    }
}
