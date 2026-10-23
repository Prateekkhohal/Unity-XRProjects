using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Hydraulic floor jack: pump the handle (full up-down strokes) to lift,
    /// twist the release valve to lower. Must be positioned in its jack-point socket first.
    /// Lifting with the valve open does nothing, exactly like the real thing.</summary>
    [RequireComponent(typeof(TrainingId))]
    public class LiftJack : ActuatorBase
    {
        [Header("Controls")]
        [SerializeField] RotaryInteractable pumpHandle;
        [SerializeField] RotaryInteractable releaseValve;
        [SerializeField, Range(0f, 1f)] float strokeTop = 0.75f;
        [SerializeField, Range(0f, 1f)] float strokeBottom = 0.2f;
        [SerializeField, Range(0f, 1f)] float valveOpenThreshold = 0.2f;

        [Header("Lift")]
        [Tooltip("Object raised by the jack (the vehicle root). Moved in world +Y.")]
        [SerializeField] Transform liftTarget;
        [SerializeField] float maxLift = 0.12f;
        [SerializeField] float liftPerStroke = 0.02f;
        [SerializeField] float lowerSpeed = 0.05f;

        [Header("Visuals")]
        [SerializeField] Transform liftSaddle;
        [SerializeField] float saddleTravel = 0.15f;

        [Header("Placement")]
        [SerializeField] PartSocket requiredPlacement;

        float m_Lift;
        bool m_Armed;
        Vector3 m_TargetBase;
        Vector3 m_SaddleBaseLocal;
        float m_LastRaised = -1f;
        float m_LastNotice = -10f;

        public override float Value => maxLift > 0f ? m_Lift / maxLift : 0f;

        public bool IsPositioned =>
            requiredPlacement == null ||
            (requiredPlacement.HeldPart != null && requiredPlacement.HeldPart.transform == transform);

        public bool ValveOpen => releaseValve != null && releaseValve.Value > valveOpenThreshold;

        void Start()
        {
            if (liftTarget) m_TargetBase = liftTarget.position;
            if (liftSaddle) m_SaddleBaseLocal = liftSaddle.localPosition;
        }

        void Update()
        {
            if (pumpHandle)
            {
                float v = pumpHandle.Value;
                if (v > strokeTop) m_Armed = true;
                else if (v < strokeBottom && m_Armed)
                {
                    m_Armed = false;
                    OnStroke();
                }
            }

            if (ValveOpen && m_Lift > 0f)
                m_Lift = Mathf.Max(0f, m_Lift - lowerSpeed * releaseValve.Value * Time.deltaTime);

            Apply();
        }

        void OnStroke()
        {
            FeedbackManager.Play(FeedbackSound.Pump, transform.position);

            if (!IsPositioned)
            {
                Notice("Position the jack under the jack point first.");
                return;
            }
            if (ValveOpen)
            {
                Notice("Close the release valve (twist it shut) to lift.");
                return;
            }

            m_Lift = Mathf.Min(maxLift, m_Lift + liftPerStroke);
            if (Mathf.Approximately(m_Lift, maxLift)) Notice("Jack at full height.");
        }

        void Apply()
        {
            if (liftTarget) liftTarget.position = m_TargetBase + Vector3.up * m_Lift;
            if (liftSaddle) liftSaddle.localPosition = m_SaddleBaseLocal + Vector3.up * (Value * saddleTravel);

            float v = Value;
            bool atEnd = (v <= 0.001f || v >= 0.999f) && !Mathf.Approximately(v, m_LastRaised);
            if (Mathf.Abs(v - m_LastRaised) >= 0.05f || atEnd)
            {
                m_LastRaised = v;
                TrainingEvents.Raise(TrainingEventType.ActuatorChanged, ActuatorId, null, v);
            }
        }

        void Notice(string msg)
        {
            if (Time.time - m_LastNotice < 2f) return;
            m_LastNotice = Time.time;
            TrainingEvents.RaiseNotice(ActuatorId, msg);
        }
    }
}
