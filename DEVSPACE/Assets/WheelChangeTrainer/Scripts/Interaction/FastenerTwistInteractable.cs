using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WheelChangeTrainer
{
    /// <summary>Bare-hand thread start: grab a nut that's on its stud and roll your wrist.
    /// Uses the hand's roll around the stud axis, so it works the same with controllers or tracked hands.
    /// Keep this component DISABLED in the inspector; Fastener toggles it.</summary>
    [RequireComponent(typeof(Fastener))]
    public class FastenerTwistInteractable : XRBaseInteractable
    {
        [SerializeField] float handTorqueLimit = 15f;
        [SerializeField] float maxDegreesPerFrame = 40f;
        [SerializeField] float hapticEveryDegrees = 30f;

        Fastener m_Fastener;
        Vector3 m_PrevRef;
        bool m_HasPrev;
        bool m_UsingRight;
        float m_HapticAccum;

        protected override void Awake()
        {
            base.Awake();
            m_Fastener = GetComponent<Fastener>();
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            m_HasPrev = false;
            FeedbackManager.Haptic(args.interactorObject, 0.2f, 0.04f);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            m_HasPrev = false;
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || !isSelected || m_Fastener == null) return;

            var interactor = firstInteractorSelecting;
            var attach = interactor.GetAttachTransform(this);
            Vector3 axis = m_Fastener.Axis;

            // Reference vector = hand "up" flattened onto the nut face. Fall back to "right" when the hand points along the axis.
            Vector3 refVec = Vector3.ProjectOnPlane(attach.up, axis);
            bool useRight = refVec.sqrMagnitude < 0.09f;
            if (useRight) refVec = Vector3.ProjectOnPlane(attach.right, axis);
            if (refVec.sqrMagnitude < 1e-4f) return;
            refVec.Normalize();

            if (!m_HasPrev || useRight != m_UsingRight)
            {
                m_PrevRef = refVec;
                m_UsingRight = useRight;
                m_HasPrev = true;
                return;
            }

            float delta = Vector3.SignedAngle(m_PrevRef, refVec, axis);
            m_PrevRef = refVec;
            delta = Mathf.Clamp(delta, -maxDegreesPerFrame, maxDegreesPerFrame);
            if (Mathf.Abs(delta) < 0.05f) return;

            float applied = m_Fastener.ApplyRotation(delta, TrainingManager.HandToolId, handTorqueLimit);

            m_HapticAccum += Mathf.Abs(applied);
            if (m_HapticAccum >= hapticEveryDegrees)
            {
                m_HapticAccum = 0f;
                FeedbackManager.Haptic(interactor, 0.12f, 0.02f);
            }
        }
    }
}
