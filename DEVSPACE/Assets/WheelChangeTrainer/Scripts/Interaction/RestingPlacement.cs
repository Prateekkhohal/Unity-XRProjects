using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Judges where a released physics part comes to rest (wheel chock, removed wheel, stowed tool): once it has
// settled, the first zone it is in (close enough, oriented right) fires. Easier modes nudge a part released near
// its correct zone into place.
public class RestingPlacement : MonoBehaviour
{
    [Serializable]
    public class Zone
    {
        public string name;
        public Transform point;
        [Tooltip("Horizontal distance (m) from the point.")] public float radius = 0.15f;
        [Tooltip("Axis on the part (local).")] public Vector3 partAxis = Vector3.forward;
        [Tooltip("Axis it must line up with (in the zone point's space).")] public Vector3 zoneAxis = Vector3.forward;
        public float maxAngle = 40f;
        [Tooltip("Either direction of the axis is fine (e.g. a wheel lying on either face).")] public bool eitherWay;
        [Tooltip("Correct zones may be snapped to in easier modes.")] public bool correct = true;
        public UnityEvent onPlaced = new UnityEvent();
    }

    [SerializeField] XRGrabInteractable m_Interactable;
    [SerializeField] Rigidbody m_Body;
    [SerializeField] Zone[] m_Zones = Array.Empty<Zone>();
    [SerializeField, Tooltip("Fired when it settles in no zone.")] UnityEvent m_OnElsewhere = new UnityEvent();

    Coroutine m_Settle;

    void OnEnable() => m_Interactable.selectExited.AddListener(OnReleased);
    void OnDisable() => m_Interactable.selectExited.RemoveListener(OnReleased);

    void OnReleased(SelectExitEventArgs args)
    {
        if (m_Interactable.isSelected)
            return;
        if (m_Settle != null)
            StopCoroutine(m_Settle);
        m_Settle = StartCoroutine(Settle());
    }

    IEnumerator Settle()
    {
        // a part let go onto a fixture (a wheel on its studs, a wrench on a nut) is not resting anywhere
        yield return null;
        if (m_Body.isKinematic)
            yield break;
        var snap = TrainingSession.Settings.PlacementSnap;
        if (snap > 0f && TrySnap(snap))
            yield return new WaitForSeconds(0.5f);
        var wait = new WaitForSeconds(0.1f);
        for (var t = 0f; t < 6f; t += 0.1f)
        {
            yield return wait;
            if (m_Interactable.isSelected)
                yield break;
            if (m_Body.isKinematic || (m_Body.linearVelocity.sqrMagnitude < 0.0025f && m_Body.angularVelocity.sqrMagnitude < 0.04f))
                break;
        }
        Evaluate();
        m_Settle = null;
    }

    void Evaluate()
    {
        foreach (var zone in m_Zones)
        {
            if (!Inside(zone))
                continue;
            Debug.Log($"[Placement] {name} rests at {zone.name}");
            zone.onPlaced.Invoke();
            return;
        }
        m_OnElsewhere.Invoke();
    }

    bool Inside(Zone zone)
    {
        var flat = Vector3.ProjectOnPlane(transform.position - zone.point.position, Vector3.up);
        if (flat.magnitude > zone.radius)
            return false;
        var angle = Vector3.Angle(transform.TransformDirection(zone.partAxis), zone.point.TransformDirection(zone.zoneAxis));
        return (zone.eitherWay ? Mathf.Min(angle, 180f - angle) : angle) <= zone.maxAngle;
    }

    // Glide a part released near a correct zone onto the zone point, lined up.
    bool TrySnap(float distance)
    {
        foreach (var zone in m_Zones)
        {
            if (!zone.correct || Vector3.Distance(transform.position, zone.point.position) > distance)
                continue;
            m_Body.isKinematic = true;
            var axis = transform.TransformDirection(zone.partAxis);
            var target = zone.point.TransformDirection(zone.zoneAxis);
            if (zone.eitherWay && Vector3.Dot(axis, target) < 0f)
                target = -target;
            var rotation = Quaternion.FromToRotation(axis, target) * transform.rotation;
            LeanTween.move(gameObject, zone.point.position, 0.4f).setEaseOutCubic();
            LeanTween.rotate(gameObject, rotation.eulerAngles, 0.4f).setEaseOutCubic();
            return true;
        }
        return false;
    }
}
