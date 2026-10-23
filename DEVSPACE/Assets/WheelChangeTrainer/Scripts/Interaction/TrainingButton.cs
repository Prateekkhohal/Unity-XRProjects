using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    /// <summary>Physical 3D button. Pressed by finger poke (tracked hands or controller poke point),
    /// by ray + trigger/pinch, or by direct grab. No poke-filter setup needed.</summary>
    public class TrainingButton : XRSimpleInteractable
    {
        [SerializeField] Transform pressVisual;
        [Tooltip("Local-space point on the cap a fingertip must touch. Defaults to the cap position.")]
        [SerializeField] Vector3 pokeLocalPoint = Vector3.zero;
        [SerializeField] float pokeRadius = 0.025f;
        [SerializeField] float pressDepth = 0.008f;
        [SerializeField] float cooldown = 0.6f;

        public UnityEvent onPressed = new UnityEvent();

        static readonly List<XRPokeInteractor> s_Pokers = new List<XRPokeInteractor>();
        static float s_LastPokerRefresh = -10f;

        Vector3 m_VisualBase;
        float m_LastPress = -10f;
        float m_Anim;
        readonly HashSet<XRPokeInteractor> m_Inside = new HashSet<XRPokeInteractor>();

        protected override void Awake()
        {
            base.Awake();
            if (pressVisual) m_VisualBase = pressVisual.localPosition;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            Press(args.interactorObject);
        }

        public void Press(IXRInteractor by = null)
        {
            if (Time.time - m_LastPress < cooldown) return;
            m_LastPress = Time.time;
            m_Anim = 1f;

            FeedbackManager.Play(FeedbackSound.Click, transform.position);
            if (by != null) FeedbackManager.Haptic(by, 0.3f, 0.04f);
            TrainingEvents.Raise(TrainingEventType.ButtonPressed, this.GetTrainingId());
            onPressed?.Invoke();
        }

        void Update()
        {
            DetectPoke();

            if (pressVisual)
            {
                m_Anim = Mathf.MoveTowards(m_Anim, 0f, Time.deltaTime * 4f);
                pressVisual.localPosition = m_VisualBase - Vector3.up * (pressDepth * m_Anim);
            }
        }

        void DetectPoke()
        {
            if (Time.time - s_LastPokerRefresh > 2f)
            {
                s_LastPokerRefresh = Time.time;
                s_Pokers.Clear();
                s_Pokers.AddRange(FindObjectsByType<XRPokeInteractor>(FindObjectsSortMode.None));
            }

            Transform capT = pressVisual ? pressVisual : transform;
            Vector3 cap = capT.TransformPoint(pokeLocalPoint);

            foreach (var p in s_Pokers)
            {
                if (p == null || !p.isActiveAndEnabled) continue;
                var tip = p.attachTransform != null ? p.attachTransform.position : p.transform.position;
                bool inside = (tip - cap).sqrMagnitude < pokeRadius * pokeRadius;
                if (inside && m_Inside.Add(p)) Press(p);
                else if (!inside) m_Inside.Remove(p);
            }
        }
    }
}
