using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Fires onDwell after the object is pointed at / touched for m_Time seconds without leaving, or at once when it is
// grabbed or clicked (the player has clearly found it). Only hands count: the head gaze looking around does not. An optional marker
// grows from nothing to its full size over the dwell, so the player sees it is working.
public class HoverDwell : MonoBehaviour
{
    [SerializeField] XRBaseInteractable m_Interactable;
    [SerializeField, Min(0f)] float m_Time = 1.5f;
    [SerializeField, Tooltip("Optional: grows to its saved scale while the dwell runs; hidden otherwise.")] Transform m_Progress;

    public UnityEvent onDwell = new UnityEvent();

    Coroutine m_Wait;
    int m_Hands;
    Vector3 m_FullScale;

    void Awake()
    {
        if (m_Progress == null)
            return;
        m_FullScale = m_Progress.localScale;
        m_Progress.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        m_Interactable.hoverEntered.AddListener(OnEnter);
        m_Interactable.hoverExited.AddListener(OnExit);
        m_Interactable.selectEntered.AddListener(OnSelected);
    }

    void OnDisable()
    {
        m_Interactable.hoverEntered.RemoveListener(OnEnter);
        m_Interactable.hoverExited.RemoveListener(OnExit);
        m_Interactable.selectEntered.RemoveListener(OnSelected);
        Stop();
    }

    void OnEnter(HoverEnterEventArgs args)
    {
        if (args.interactorObject is XRGazeInteractor || m_Hands++ > 0)
            return;
        m_Wait = StartCoroutine(Wait());
        if (m_Progress == null)
            return;
        LeanTween.cancel(m_Progress.gameObject);
        m_Progress.localScale = Vector3.zero;
        m_Progress.gameObject.SetActive(true);
        LeanTween.scale(m_Progress.gameObject, m_FullScale, m_Time);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        Stop();
        onDwell.Invoke();
    }

    void OnExit(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRGazeInteractor || --m_Hands > 0)
            return;
        Stop();
    }

    IEnumerator Wait()
    {
        yield return new WaitForSeconds(m_Time);
        m_Wait = null;
        HideProgress();
        onDwell.Invoke();
    }

    void Stop()
    {
        if (m_Wait != null)
            StopCoroutine(m_Wait);
        m_Wait = null;
        HideProgress();
    }

    void HideProgress()
    {
        if (m_Progress == null)
            return;
        LeanTween.cancel(m_Progress.gameObject);
        m_Progress.gameObject.SetActive(false);
    }
}
