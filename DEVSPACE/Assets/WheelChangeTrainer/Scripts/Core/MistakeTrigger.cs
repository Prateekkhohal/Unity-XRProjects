using UnityEngine;

// Inspector bridge: wire a UnityEvent (e.g. a chock left on the wrong wheel) to Fire() to log a mistake once.
public class MistakeTrigger : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] TrainingStep m_Step;
    [SerializeField] MistakeType m_Type;
    [SerializeField] bool m_Once = true;

    bool m_Fired;

    public void Fire()
    {
        if (m_Once && m_Fired)
            return;
        m_Fired = true;
        m_Flow.Mistake(m_Step, m_Type);
    }
}
