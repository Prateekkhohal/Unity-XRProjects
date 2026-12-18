using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Rim glow for a part: pulsing guidance cyan while it is the thing to use, soft white while a hand or ray hovers it.
// The glow renderers are prebuilt children of the part's meshes that share those meshes and use the highlight shader.
public class Highlightable : MonoBehaviour
{
    static readonly int k_Color = Shader.PropertyToID("_Color");
    static readonly int k_Fill = Shader.PropertyToID("_Fill");

    [SerializeField] Renderer[] m_Glow;
    [SerializeField, Tooltip("Optional: hover feedback comes from this interactable.")] XRBaseInteractable m_Interactable;
    [SerializeField] Color m_TargetColor = new Color(0.31f, 0.85f, 1f, 1f);
    [SerializeField] Color m_HoverColor = new Color(1f, 1f, 1f, 0.7f);
    [SerializeField, Tooltip("Done for this step: still shown, in green.")] Color m_DoneColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    [SerializeField, Range(0f, 1f), Tooltip("Solid tint on top of the rim; thin parts (tools, knobs, nuts) need some or the rim is invisible.")] float m_Fill;

    MaterialPropertyBlock m_Block;
    bool m_Target;
    bool m_Hovered;
    bool m_Done;

    void Awake()
    {
        m_Block = new MaterialPropertyBlock();
        Refresh();
    }

    void OnEnable()
    {
        if (m_Interactable == null)
            return;
        m_Interactable.firstHoverEntered.AddListener(OnHoverEntered);
        m_Interactable.lastHoverExited.AddListener(OnHoverExited);
    }

    void OnDisable()
    {
        if (m_Interactable == null)
            return;
        m_Interactable.firstHoverEntered.RemoveListener(OnHoverEntered);
        m_Interactable.lastHoverExited.RemoveListener(OnHoverExited);
    }

    public void SetTarget(bool on)
    {
        m_Target = on;
        Refresh();
    }

    public void SetDone(bool done)
    {
        if (m_Done == done)
            return;
        m_Done = done;
        Refresh();
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        m_Hovered = true;
        Refresh();
    }

    void OnHoverExited(HoverExitEventArgs args)
    {
        m_Hovered = false;
        Refresh();
    }

    void Refresh()
    {
        m_Block.SetColor(k_Color, m_Target && m_Done ? m_DoneColor : m_Target ? m_TargetColor : m_HoverColor);
        m_Block.SetFloat(k_Fill, m_Fill);
        foreach (var r in m_Glow)
        {
            r.enabled = m_Target || m_Hovered;
            r.SetPropertyBlock(m_Block);
        }
    }
}
