using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WheelChangeTrainer
{
    /// <summary>Hinged lever (pump handle, door, hood) or twist knob (valve, dial).
    /// Lever = follows hand position around the hinge. Knob = follows wrist roll.</summary>
    [RequireComponent(typeof(TrainingId))]
    public class RotaryInteractable : XRBaseInteractable
    {
        public enum Mode { Lever, Knob }

        [SerializeField] Mode mode = Mode.Lever;
        [Tooltip("Transform that rotates. Defaults to this transform.")]
        [SerializeField] Transform pivot;
        [SerializeField] Vector3 localAxis = Vector3.right;
        [SerializeField] float minAngle;
        [SerializeField] float maxAngle = 70f;
        [SerializeField] float startAngle;
        [SerializeField] bool returnToStartOnRelease;
        [SerializeField] float returnSpeed = 180f;
        [SerializeField] float maxDegreesPerFrame = 30f;
        [SerializeField] float hapticEveryDegrees = 10f;
        [SerializeField] bool clickAtLimits = true;

        public UnityEvent<float> onValueChanged = new UnityEvent<float>();
        public event Action<float> ValueChanged;

        public float Angle { get; private set; }
        public float Value => Mathf.InverseLerp(minAngle, maxAngle, Angle);

        Quaternion m_BaseLocalRot;
        Vector3 m_PrevVec;
        bool m_HasPrev;
        float m_HapticAccum;
        bool m_AtLimit;

        Vector3 WorldAxis
        {
            get
            {
                var parentRot = pivot.parent ? pivot.parent.rotation : Quaternion.identity;
                return parentRot * (m_BaseLocalRot * localAxis.normalized);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (!pivot) pivot = transform;
            m_BaseLocalRot = pivot.localRotation;
            SetAngle(startAngle, true);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            m_HasPrev = false;
            FeedbackManager.Haptic(args.interactorObject, 0.2f, 0.03f);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            m_HasPrev = false;
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;

            if (!isSelected)
            {
                if (returnToStartOnRelease && !Mathf.Approximately(Angle, startAngle))
                    SetAngle(Mathf.MoveTowards(Angle, startAngle, returnSpeed * Time.deltaTime), false);
                return;
            }

            var interactor = firstInteractorSelecting;
            var attach = interactor.GetAttachTransform(this);
            Vector3 axis = WorldAxis;

            Vector3 v = mode == Mode.Lever
                ? Vector3.ProjectOnPlane(attach.position - pivot.position, axis)
                : Vector3.ProjectOnPlane(attach.up, axis);

            if (v.sqrMagnitude < 1e-5f) return;
            v.Normalize();

            if (!m_HasPrev)
            {
                m_PrevVec = v;
                m_HasPrev = true;
                return;
            }

            float delta = Mathf.Clamp(Vector3.SignedAngle(m_PrevVec, v, axis), -maxDegreesPerFrame, maxDegreesPerFrame);
            m_PrevVec = v;
            if (Mathf.Abs(delta) < 0.01f) return;

            float before = Angle;
            SetAngle(Angle + delta, false);

            m_HapticAccum += Mathf.Abs(Angle - before);
            if (m_HapticAccum >= hapticEveryDegrees)
            {
                m_HapticAccum = 0f;
                FeedbackManager.Haptic(interactor, 0.12f, 0.015f);
            }

            bool atLimit = Mathf.Approximately(Angle, minAngle) || Mathf.Approximately(Angle, maxAngle);
            if (atLimit && !m_AtLimit && clickAtLimits)
            {
                FeedbackManager.Play(FeedbackSound.Click, pivot.position, 0.6f);
                FeedbackManager.Haptic(interactor, 0.4f, 0.04f);
            }
            m_AtLimit = atLimit;
        }

        public void SetAngle(float angle, bool force)
        {
            float clamped = Mathf.Clamp(angle, Mathf.Min(minAngle, maxAngle), Mathf.Max(minAngle, maxAngle));
            if (!force && Mathf.Approximately(clamped, Angle)) return;
            Angle = clamped;
            pivot.localRotation = m_BaseLocalRot * Quaternion.AngleAxis(Angle, localAxis.normalized);
            onValueChanged?.Invoke(Value);
            ValueChanged?.Invoke(Value);
        }

        public void SetValue(float normalized) => SetAngle(Mathf.Lerp(minAngle, maxAngle, Mathf.Clamp01(normalized)), false);
    }
}
