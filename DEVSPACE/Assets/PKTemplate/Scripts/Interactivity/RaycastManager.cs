using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Single source of truth for ray interaction: what each ray points at (hover events) and trigger clicks (input action),
// all handled as they happen. Only objects with an XRI interactable are hittable (add XRSimpleInteractable).
public class RaycastManager : MonoBehaviour
{
    [SerializeField] XRBaseInputInteractor[] m_Interactors;

    public static RaycastManager Instance { get; private set; }

    public static event Action<InteractorInfo, GameObject> HitEntered;
    public static event Action<InteractorInfo, GameObject> HitExited;
    // Trigger pressed; target is what that ray was on, or null if it pointed at nothing hittable.
    public static event Action<InteractorInfo, GameObject> Clicked;

    readonly List<(IXRInteractor interactor, IXRHoverInteractable target)> m_Hits = new List<(IXRInteractor, IXRHoverInteractable)>();
    Action<InputAction.CallbackContext>[] m_TriggerHandlers;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        m_TriggerHandlers = new Action<InputAction.CallbackContext>[m_Interactors.Length];
        for (int i = 0; i < m_Interactors.Length; i++)
        {
            var interactor = m_Interactors[i];
            interactor.hoverEntered.AddListener(OnHoverEntered);
            interactor.hoverExited.AddListener(OnHoverExited);
            m_TriggerHandlers[i] = _ => OnTrigger(interactor);
            var trigger = TriggerAction(interactor);
            if (trigger != null) trigger.performed += m_TriggerHandlers[i];
        }
    }

    void OnDisable()
    {
        for (int i = 0; i < m_Interactors.Length; i++)
        {
            var interactor = m_Interactors[i];
            interactor.hoverEntered.RemoveListener(OnHoverEntered);
            interactor.hoverExited.RemoveListener(OnHoverExited);
            var trigger = TriggerAction(interactor);
            if (trigger != null) trigger.performed -= m_TriggerHandlers[i];
        }
        m_Hits.Clear();
    }

    // Is this object being pointed at right now, optionally by a given source (XRInputSource.Left, .RightController, ...)?
    public bool IsHit(GameObject target, XRInputSource by = XRInputSource.Any)
    {
        foreach (var (interactor, hit) in m_Hits)
            if (hit.transform.gameObject == target && Matches(interactor, by))
                return true;
        return false;
    }

    // What a given source is pointing at right now, or null.
    public GameObject HitBy(XRInputSource source)
    {
        foreach (var (interactor, hit) in m_Hits)
            if (Matches(interactor, source))
                return hit.transform.gameObject;
        return null;
    }

    static bool Matches(IXRInteractor interactor, XRInputSource mask) =>
        mask == XRInputSource.Any || InteractorInfo.From(interactor).Is(mask);

    static InputAction TriggerAction(XRBaseInputInteractor interactor)
    {
        var reader = interactor.activateInput;
        return reader.inputSourceMode switch
        {
            XRInputButtonReader.InputSourceMode.InputActionReference => reader.inputActionReferencePerformed != null ? reader.inputActionReferencePerformed.action : null,
            XRInputButtonReader.InputSourceMode.InputAction => reader.inputActionPerformed,
            _ => null,
        };
    }

    IXRHoverInteractable TargetOf(IXRInteractor interactor)
    {
        foreach (var (source, hit) in m_Hits)
            if (source == interactor)
                return hit;
        return null;
    }

    void OnTrigger(XRBaseInputInteractor interactor)
    {
        if (!interactor.isActiveAndEnabled)
            return;
        var target = TargetOf(interactor);
        Clicked?.Invoke(InteractorInfo.From(interactor, target), target?.transform.gameObject);
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        m_Hits.Add((args.interactorObject, args.interactableObject));
        HitEntered?.Invoke(InteractorInfo.From(args.interactorObject, args.interactableObject), args.interactableObject.transform.gameObject);
    }

    void OnHoverExited(HoverExitEventArgs args)
    {
        m_Hits.Remove((args.interactorObject, args.interactableObject));
        HitExited?.Invoke(InteractorInfo.From(args.interactorObject, args.interactableObject), args.interactableObject.transform.gameObject);
    }
}
