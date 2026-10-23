using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    /// <summary>Snap point that only accepts specific parts (by id or type) and reports placement.</summary>
    [RequireComponent(typeof(TrainingId))]
    public class PartSocket : XRSocketInteractor
    {
        [Header("Training")]
        [SerializeField] string[] acceptedPartIds = new string[0];
        [SerializeField] string[] acceptedPartTypes = new string[0];
        [Tooltip("Hold parts rigidly (prevents physics jitter on heavy velocity-tracked parts).")]
        [SerializeField] bool holdInstantaneous = true;

        TrainingId m_Id;

        public string SocketId => (m_Id != null ? m_Id : (m_Id = GetComponent<TrainingId>())).Id;
        public PartInteractable HeldPart { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            m_Id = GetComponent<TrainingId>();
        }

        // XRI 3.x: read-only virtual. null = use the part's own movement type.
        public override XRBaseInteractable.MovementType? selectedInteractableMovementTypeOverride =>
            holdInstantaneous ? XRBaseInteractable.MovementType.Instantaneous : null;

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && Accepts(interactable.transform);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return base.CanSelect(interactable) && Accepts(interactable.transform);
        }

        public bool Accepts(Transform t)
        {
            if (t == null) return false;
            var part = t.GetComponent<PartInteractable>();
            if (part == null) return false;

            bool idOk = acceptedPartIds == null || acceptedPartIds.Length == 0;
            if (!idOk) foreach (var id in acceptedPartIds) if (id == part.PartId) { idOk = true; break; }

            bool typeOk = acceptedPartTypes == null || acceptedPartTypes.Length == 0;
            if (!typeOk) foreach (var ty in acceptedPartTypes) if (ty == part.PartType) { typeOk = true; break; }

            return idOk && typeOk;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            HeldPart = args.interactableObject.transform.GetComponent<PartInteractable>();
            if (HeldPart == null) return;

            HeldPart.CurrentSocket = this;
            TrainingEvents.Raise(TrainingEventType.Placed, HeldPart.PartId, SocketId);
            FeedbackManager.Play(FeedbackSound.Snap, GetAttachTransform(args.interactableObject).position);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            var part = args.interactableObject.transform.GetComponent<PartInteractable>();
            if (part != null && part.CurrentSocket == this)
            {
                part.CurrentSocket = null;
                TrainingEvents.Raise(TrainingEventType.Removed, part.PartId, SocketId);
            }
            HeldPart = null;
            base.OnSelectExited(args);
        }
    }
}
