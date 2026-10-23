using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class Activity : MonoBehaviour
{
    [Serializable]
    class Step
    {
        public string instruction;
        public UnityEvent onStarted = new UnityEvent();
        public UnityEvent onCompleted = new UnityEvent();
    }

    [SerializeField] string m_ActivityName = "Activity";
    [SerializeField] Step[] m_Steps = Array.Empty<Step>();
    [SerializeField] TMP_Text m_InstructionText;
    [SerializeField] bool m_StartOnAwake = true;
    [SerializeField] string m_CompletedText = "Activity complete!";

    public UnityEvent onActivityStarted = new UnityEvent();
    public UnityEvent onActivityCompleted = new UnityEvent();

    public int CurrentStep { get; private set; } = -1;
    public bool IsRunning => CurrentStep >= 0 && CurrentStep < m_Steps.Length;

    void Awake()
    {
        if (m_StartOnAwake)
            StartActivity();
    }

    public void StartActivity()
    {
        CurrentStep = 0;
        onActivityStarted.Invoke();
        EnterStep();
    }

    // Strict order: only the current step can complete.
    public void CompleteStep(int index)
    {
        if (!IsRunning || index != CurrentStep)
            return;

        Debug.Log($"[Activity] {m_ActivityName}: step {index + 1}/{m_Steps.Length} done ({m_Steps[index].instruction})");
        m_Steps[index].onCompleted.Invoke();
        CurrentStep++;

        if (IsRunning)
        {
            EnterStep();
            return;
        }
        if (m_InstructionText) m_InstructionText.text = m_CompletedText;
        Debug.Log($"[Activity] {m_ActivityName}: completed");
        onActivityCompleted.Invoke();
    }

    void EnterStep()
    {
        var step = m_Steps[CurrentStep];
        if (m_InstructionText) m_InstructionText.text = $"{CurrentStep + 1}/{m_Steps.Length}  {step.instruction}";
        step.onStarted.Invoke();
    }
}
