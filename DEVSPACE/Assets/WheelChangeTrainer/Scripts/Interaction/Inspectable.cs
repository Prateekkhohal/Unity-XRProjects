using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WheelChangeTrainer
{
    /// <summary>Visual inspection point. Point at it (ray/finger hover) and hold,
    /// or select it, to "inspect". Reports a finding to the trainee.</summary>
    [RequireComponent(typeof(TrainingId))]
    public class Inspectable : XRSimpleInteractable
    {
        [SerializeField] float dwellSeconds = 1.2f;
        [TextArea(2, 4)]
        [SerializeField] string finding = "Inspection complete.";
        [Tooltip("Scales 0..1 while dwelling (e.g. a ring).")]
        [SerializeField] Transform progressVisual;
        [SerializeField] GameObject hideWhenInspected;
        [SerializeField] GameObject showWhenInspected;

        public bool IsInspected { get; private set; }
        public string Finding => finding;

        float m_Dwell;
        Vector3 m_ProgressScale = Vector3.one;

        protected override void Awake()
        {
            base.Awake();
            if (progressVisual)
            {
                m_ProgressScale = progressVisual.localScale;
                progressVisual.localScale = Vector3.zero;
            }
            if (showWhenInspected) showWhenInspected.SetActive(false);
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || IsInspected) return;

            m_Dwell = isHovered
                ? m_Dwell + Time.deltaTime
                : Mathf.Max(0f, m_Dwell - Time.deltaTime * 2f);

            if (progressVisual) progressVisual.localScale = m_ProgressScale * Mathf.Clamp01(m_Dwell / dwellSeconds);
            if (m_Dwell >= dwellSeconds) MarkInspected();
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            MarkInspected();
        }

        public void MarkInspected()
        {
            if (IsInspected) return;
            IsInspected = true;
            if (progressVisual) progressVisual.gameObject.SetActive(false);
            if (hideWhenInspected) hideWhenInspected.SetActive(false);
            if (showWhenInspected) showWhenInspected.SetActive(true);
            FeedbackManager.Play(FeedbackSound.Success, transform.position, 0.5f);
            TrainingEvents.Raise(TrainingEventType.Inspected, this.GetTrainingId(), null, 0f, finding);
        }

        public void ResetInspection()
        {
            IsInspected = false;
            m_Dwell = 0f;
            if (progressVisual) progressVisual.gameObject.SetActive(true);
            if (hideWhenInspected) hideWhenInspected.SetActive(true);
            if (showWhenInspected) showWhenInspected.SetActive(false);
        }
    }
}
