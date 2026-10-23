using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public enum XRSide { None, Left, Right }
public enum XRInputDevice { Unknown, Controller, TrackedHand, Gaze }
public enum XRInteractionKind { Other, Direct, Ray, Poke, Gaze, Socket }

[Flags]
public enum XRInputSource
{
    Unknown = 0,
    LeftController = 1,
    RightController = 2,
    LeftHand = 4,
    RightHand = 8,
    Gaze = 16,
    Left = LeftController | LeftHand,
    Right = RightController | RightHand,
    Controllers = LeftController | RightController,
    Hands = LeftHand | RightHand,
    Any = Left | Right | Gaze,
}

public readonly struct InteractorInfo
{
    const float k_NearDistance = 0.25f;

    public readonly XRInputSource Source;
    public readonly XRSide Side;
    public readonly XRInputDevice Device;
    public readonly XRInteractionKind Kind;
    public readonly IXRInteractor Interactor;

    InteractorInfo(XRSide side, XRInputDevice device, XRInteractionKind kind, IXRInteractor interactor)
    {
        Side = side;
        Device = device;
        Kind = kind;
        Interactor = interactor;
        Source = ToSource(side, device);
    }

    public bool IsLeft => Side == XRSide.Left;
    public bool IsRight => Side == XRSide.Right;
    public bool IsSocket => Kind == XRInteractionKind.Socket;

    // Is(XRInputSource.Left) = left controller or left hand; Is(XRInputSource.LeftController) = exactly that.
    public bool Is(XRInputSource mask) => (Source & mask) != 0;

    public static InteractorInfo From(IXRInteractor interactor, IXRInteractable interactable = null)
    {
        var side = interactor.handedness switch
        {
            InteractorHandedness.Left => XRSide.Left,
            InteractorHandedness.Right => XRSide.Right,
            _ => XRSide.None,
        };

        var kind = interactor switch
        {
            XRPokeInteractor => XRInteractionKind.Poke,
            XRGazeInteractor => XRInteractionKind.Gaze,
            XRSocketInteractor => XRInteractionKind.Socket,
            NearFarInteractor nearFar => NearFarKind(nearFar, interactable),
            XRRayInteractor => XRInteractionKind.Ray,
            XRDirectInteractor => XRInteractionKind.Direct,
            _ => XRInteractionKind.Other,
        };

        var device = kind == XRInteractionKind.Gaze ? XRInputDevice.Gaze
            : XRInputSources.Instance != null ? XRInputSources.Instance.DeviceOf(interactor.transform)
            : XRInputDevice.Unknown;

        return new InteractorInfo(side, device, kind, interactor);
    }

    // Near/Far is only known during select; for hovers, use hand-to-object distance.
    static XRInteractionKind NearFarKind(NearFarInteractor nearFar, IXRInteractable interactable)
    {
        var region = nearFar.selectionRegion.Value;
        if (region == NearFarInteractor.Region.None && interactable != null)
            return Vector3.Distance(nearFar.transform.position, interactable.transform.position) > k_NearDistance ? XRInteractionKind.Ray : XRInteractionKind.Direct;
        return region == NearFarInteractor.Region.Far ? XRInteractionKind.Ray : XRInteractionKind.Direct;
    }

    static XRInputSource ToSource(XRSide side, XRInputDevice device) => (side, device) switch
    {
        (_, XRInputDevice.Gaze) => XRInputSource.Gaze,
        (XRSide.Left, XRInputDevice.Controller) => XRInputSource.LeftController,
        (XRSide.Right, XRInputDevice.Controller) => XRInputSource.RightController,
        (XRSide.Left, XRInputDevice.TrackedHand) => XRInputSource.LeftHand,
        (XRSide.Right, XRInputDevice.TrackedHand) => XRInputSource.RightHand,
        _ => XRInputSource.Unknown,
    };

    public override string ToString() => $"{Source} {Kind}";
}
