using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Pulsing tint + emission via MaterialPropertyBlock (no material instances, URP friendly).</summary>
    public class Highlightable : MonoBehaviour
    {
        [SerializeField] Renderer[] renderers;
        [SerializeField] float pulseSpeed = 4f;
        [SerializeField, Range(0f, 1f)] float intensity = 0.7f;
        [SerializeField] float emissionStrength = 0.8f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Color[] m_Original;
        MaterialPropertyBlock m_Block;
        Color m_Color;

        public bool IsHighlighted { get; private set; }

        void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);

            m_Block = new MaterialPropertyBlock();
            m_Original = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mat = renderers[i] ? renderers[i].sharedMaterial : null;
                if (mat == null) m_Original[i] = Color.white;
                else if (mat.HasProperty(BaseColorId)) m_Original[i] = mat.GetColor(BaseColorId);
                else if (mat.HasProperty(ColorId)) m_Original[i] = mat.GetColor(ColorId);
                else m_Original[i] = Color.white;
            }
        }

        public void SetHighlight(bool on, Color color)
        {
            IsHighlighted = on;
            m_Color = color;
            if (!on && renderers != null)
            {
                foreach (var r in renderers) if (r) r.SetPropertyBlock(null);
            }
        }

        void Update()
        {
            if (!IsHighlighted || renderers == null) return;
            float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f * intensity;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                m_Block.Clear();
                var c = Color.Lerp(m_Original[i], m_Color, t);
                m_Block.SetColor(BaseColorId, c);
                m_Block.SetColor(ColorId, c);
                m_Block.SetColor(EmissionId, m_Color * (t * emissionStrength));
                r.SetPropertyBlock(m_Block);
            }
        }
    }
}
