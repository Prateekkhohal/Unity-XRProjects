using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Reports what the rig's interactors are holding, from XRI select events as they happen.
public class GrabManager : MonoBehaviour
{
    [SerializeField] XRBaseInteractor[] m_Interactors;

    public static GrabManager Instance { get; private set; }

    // Per grabber: a two-handed grab fires twice.
    public static event Action<InteractorInfo, GameObject> Grabbed;
    public static event Action<InteractorInfo, GameObject> Released;

    readonly List<(IXRInteractor interactor, GameObject target)> m_Held = new List<(IXRInteractor, GameObject)>();

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        foreach (var interactor in m_Interactors)
        {
            interactor.selectEntered.AddListener(OnSelectEntered);
            interactor.selectExited.AddListener(OnSelectExited);
        }
    }

    void OnDisable()
    {
        foreach (var interactor in m_Interactors)
        {
            interactor.selectEntered.RemoveListener(OnSelectEntered);
            interactor.selectExited.RemoveListener(OnSelectExited);
        }
        m_Held.Clear();
    }

    // Is this object held right now, optionally by a given source?
    public bool IsHeld(GameObject target, XRInputSource by = XRInputSource.Any)
    {
        foreach (var (interactor, held) in m_Held)
            if (held == target && Matches(interactor, by))
                return true;
        return false;
    }

    // What a given source is holding right now, or null.
    public GameObject HeldBy(XRInputSource source)
    {
        foreach (var (interactor, held) in m_Held)
            if (Matches(interactor, source))
                return held;
        return null;
    }

    public void SetGrabEnabled(bool enabled)
    {
        if (!enabled)
            ReleaseAll();
        foreach (var interactor in m_Interactors)
            interactor.allowSelect = enabled;
    }

    public void ReleaseAll()
    {
        foreach (var interactor in m_Interactors)
            if (interactor.hasSelection)
                interactor.interactionManager.CancelInteractorSelection((IXRSelectInteractor)interactor);
    }

    static bool Matches(IXRInteractor interactor, XRInputSource mask) =>
        mask == XRInputSource.Any || InteractorInfo.From(interactor).Is(mask);

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        var target = args.interactableObject.transform.gameObject;
        m_Held.Add((args.interactorObject, target));
        Grabbed?.Invoke(InteractorInfo.From(args.interactorObject, args.interactableObject), target);
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        var target = args.interactableObject.transform.gameObject;
        m_Held.Remove((args.interactorObject, target));
        Released?.Invoke(InteractorInfo.From(args.interactorObject, args.interactableObject), target);
    }
}
