using UnityEngine;
using UnityEngine.Events;

// Needs a trigger collider; detects the rig's CharacterController.
public class PlayerAreaTrigger : MonoBehaviour
{
    [SerializeField] bool m_TriggerOnce;

    public UnityEvent onPlayerEnter = new UnityEvent();
    public UnityEvent onPlayerExit = new UnityEvent();

    bool m_Triggered;

    public bool PlayerInside { get; private set; }

    void OnTriggerEnter(Collider other)
    {
        if (!(other is CharacterController) || (m_TriggerOnce && m_Triggered))
            return;
        m_Triggered = true;
        PlayerInside = true;
        onPlayerEnter.Invoke();
    }

    void OnTriggerExit(Collider other)
    {
        if (!(other is CharacterController) || !PlayerInside)
            return;
        PlayerInside = false;
        onPlayerExit.Invoke();
    }
}
