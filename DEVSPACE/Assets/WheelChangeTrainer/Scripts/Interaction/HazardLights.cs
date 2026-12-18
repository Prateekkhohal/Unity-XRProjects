using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Hazard switch: toggles blinking indicator lights.
public class HazardLights : MonoBehaviour
{
    [SerializeField] GameObject[] m_Indicators;
    [SerializeField, Min(0.1f)] float m_Interval = 0.45f;
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_TickClip;
    [SerializeField] bool m_OnAtStart;

    public UnityEvent onSwitchedOn = new UnityEvent();

    Coroutine m_Blink;

    public bool IsOn { get; private set; }

    void Start()
    {
        SetLights(false);
        if (m_OnAtStart)
            SetOn(true);
    }

    public void Toggle() => SetOn(!IsOn);

    public void SetOn(bool on)
    {
        if (on == IsOn)
            return;
        IsOn = on;
        if (m_Blink != null)
            StopCoroutine(m_Blink);
        SetLights(false);
        if (!on)
            return;
        m_Blink = StartCoroutine(Blink());
        onSwitchedOn.Invoke();
    }

    IEnumerator Blink()
    {
        var wait = new WaitForSeconds(m_Interval);
        var lit = false;
        while (true)
        {
            lit = !lit;
            SetLights(lit);
            if (lit && m_TickClip != null)
                m_Audio.PlayOneShot(m_TickClip, 0.4f);
            yield return wait;
        }
    }

    void SetLights(bool lit)
    {
        foreach (var indicator in m_Indicators)
            indicator.SetActive(lit);
    }
}
