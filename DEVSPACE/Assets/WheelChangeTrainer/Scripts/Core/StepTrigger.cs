using UnityEngine;

// Inspector bridge: wire any UnityEvent (XRI select, socket, lever) to Fire() to complete a step.
public class StepTrigger : MonoBehaviour
{
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] TrainingStep m_Step;

    public void Fire() => m_Flow.Complete(m_Step);
}
