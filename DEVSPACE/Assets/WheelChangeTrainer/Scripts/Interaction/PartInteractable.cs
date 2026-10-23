using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    /// <summary>A grabbable part (wheel, jack, panel, battery...).
    /// Locks itself while fastened, feels heavy one-handed, reports drops.</summary>
    [RequireComponent(typeof(TrainingId))]
    public class PartInteractable : XRGrabInteractable
    {
        [Header("Training")]
        [SerializeField] string partType = "part";
        [Tooltip("Part can't be pulled out of its socket while any of these is still on its thread.")]
        [SerializeField] List<Fastener> lockingFasteners = new List<Fastener>();
        [SerializeField] bool lockOnlyWhileInSocket = true;
        [Tooltip("e.g. the jack can't be removed while the vehicle is raised.")]
        [SerializeField] ActuatorBase lockWhileActuatorAbove;
        [SerializeField] float actuatorLockThreshold = 0.02f;
        [SerializeField] string lockedMessage = "This part is still secured.";

        [Header("Physical feel")]
        [Tooltip("Heavy parts lag behind a single hand (needs Movement Type = Velocity Tracking). Use two hands to lift properly.")]
        [SerializeField] bool heavy;
        [SerializeField, Range(0.05f, 1f)] float oneHandVelocityScale = 0.3f;
        [SerializeField] float dropMistakeSpeed = 2.5f;
        [SerializeField] float dropWindowSeconds = 2f;

        TrainingId m_Id;
        float m_LastReleaseTime = -999f;
        float m_LastLockedNotice = -999f;
        bool m_DropFlagged;

        public string PartId => (m_Id != null ? m_Id : (m_Id = GetComponent<TrainingId>())).Id;
        public string PartType => partType;
        public PartSocket CurrentSocket { get; internal set; }
        public string CurrentSocketId => CurrentSocket != null ? CurrentSocket.SocketId : null;

        public bool IsLocked
        {
            get
            {
                if (lockWhileActuatorAbove != null && lockWhileActuatorAbove.Value > actuatorLockThreshold) return true;
                if (lockOnlyWhileInSocket && CurrentSocket == null) return false;
                foreach (var f in lockingFasteners)
                    if (f != null && f.State != FastenerState.Detached) return true;
                return false;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            m_Id = GetComponent<TrainingId>();
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            if (!(interactor is XRSocketInteractor) && IsLocked) return false;
            return base.IsSelectableBy(interactor);
        }

        protected override void OnHoverEntered(HoverEnterEventArgs args)
        {
            base.OnHoverEntered(args);
            if (args.interactorObject is XRSocketInteractor) return;
            if (IsLocked && Time.time - m_LastLockedNotice > 3f)
            {
                m_LastLockedNotice = Time.time;
                TrainingEvents.RaiseNotice(PartId, lockedMessage);
            }
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (args.interactorObject is XRSocketInteractor) return;

            m_DropFlagged = false;
            TrainingEvents.Raise(TrainingEventType.Grabbed, PartId);
            FeedbackManager.Haptic(args.interactorObject, 0.25f, 0.05f);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (args.interactorObject is XRSocketInteractor) return;

            m_LastReleaseTime = Time.time;
            TrainingEvents.Raise(TrainingEventType.Released, PartId);
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            if (heavy && updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic && isSelected)
            {
                int hands = 0;
                foreach (var i in interactorsSelecting) if (!(i is XRSocketInteractor)) hands++;
                float scale = hands >= 2 ? 1f : oneHandVelocityScale;
                velocityScale = scale;
                angularVelocityScale = scale;
            }
            base.ProcessInteractable(updatePhase);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (m_DropFlagged || isSelected) return;
            if (Time.time - m_LastReleaseTime > dropWindowSeconds) return;
            if (collision.relativeVelocity.magnitude < dropMistakeSpeed) return;

            m_DropFlagged = true;
            FeedbackManager.Play(FeedbackSound.Crack, transform.position, 0.6f);
            TrainingEvents.RaiseMistake(MistakeType.DroppedPart, PartId,
                $"{TrainingRegistry.GetDisplayName(PartId)} was dropped. Set parts down with control.", 5f);
        }
    }
}
