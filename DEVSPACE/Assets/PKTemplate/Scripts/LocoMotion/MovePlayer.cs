using System;
using UnityEngine;

// Disabling this component turns all locomotion off but keeps each state; re-enabling restores them.
public class MovePlayer : MonoBehaviour
{
    [Serializable]
    class Locomotion
    {
        public GameObject target;
        public bool enabled = true;
    }

    public static MovePlayer Instance { get; private set; }

    [SerializeField] Locomotion m_Move = new Locomotion();
    [SerializeField] Locomotion m_Turn = new Locomotion();
    [SerializeField] Locomotion m_Teleport = new Locomotion();
    [SerializeField] Locomotion m_Climb = new Locomotion();
    [SerializeField] Locomotion m_Jump = new Locomotion();
    [Tooltip("Uses the grip button, which also grabs objects: both happen at once when enabled.")]
    [SerializeField] Locomotion m_GrabMove = new Locomotion { enabled = false };
    [SerializeField] Locomotion m_Gravity = new Locomotion();

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable() => Apply();

    void OnDisable()
    {
        foreach (var l in All())
            l.target.SetActive(false);
    }

    public void MoveEnabled(bool on) => Set(m_Move, on);
    public void TurnEnabled(bool on) => Set(m_Turn, on);
    public void TeleportEnabled(bool on) => Set(m_Teleport, on);
    public void ClimbEnabled(bool on) => Set(m_Climb, on);
    public void JumpEnabled(bool on) => Set(m_Jump, on);
    public void GrabMoveEnabled(bool on) => Set(m_GrabMove, on);
    public void GravityEnabled(bool on) => Set(m_Gravity, on);

    void Set(Locomotion locomotion, bool on)
    {
        locomotion.enabled = on;
        if (isActiveAndEnabled)
            locomotion.target.SetActive(on);
    }

    void Apply()
    {
        foreach (var l in All())
            l.target.SetActive(l.enabled);
    }

    Locomotion[] All() => new[] { m_Move, m_Turn, m_Teleport, m_Climb, m_Jump, m_GrabMove, m_Gravity };
}
