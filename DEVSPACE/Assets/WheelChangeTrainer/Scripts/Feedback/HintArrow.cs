using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Floating, bobbing marker that sits above the current target.</summary>
    public class HintArrow : MonoBehaviour
    {
        [SerializeField] Transform visual;
        [SerializeField] float heightAboveBounds = 0.08f;
        [SerializeField] float bobAmplitude = 0.025f;
        [SerializeField] float bobSpeed = 3f;
        [SerializeField] float spinSpeed = 90f;

        Transform m_Target;
        Renderer[] m_TargetRenderers;

        void Awake()
        {
            if (!visual) visual = transform;
        }

        public void Show(Transform target)
        {
            if (target != m_Target)
            {
                m_Target = target;
                m_TargetRenderers = target ? target.GetComponentsInChildren<Renderer>() : null;
            }
            if (visual.gameObject.activeSelf != (target != null))
                visual.gameObject.SetActive(target != null);
        }

        public void Hide() => Show(null);

        void LateUpdate()
        {
            if (!m_Target) return;

            float top = m_Target.position.y;
            if (m_TargetRenderers != null && m_TargetRenderers.Length > 0)
            {
                var b = m_TargetRenderers[0].bounds;
                for (int i = 1; i < m_TargetRenderers.Length; i++) b.Encapsulate(m_TargetRenderers[i].bounds);
                top = b.max.y;
            }

            var p = m_Target.position;
            p.y = top + heightAboveBounds + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            visual.position = p;
            visual.rotation = Quaternion.Euler(0f, Time.time * spinSpeed, 0f);
        }
    }
}
