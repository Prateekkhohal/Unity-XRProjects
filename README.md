# Unity-XRProjects

`DEVSPACE-TEMPLATE` is a clean, vendor-neutral Unity OpenXR template. Every other branch is a project built from it.

## Template

| | |
|---|---|
| Engine | Unity 6000.3.9f1, URP 17.3 |
| XR | OpenXR 1.18, XR Interaction Toolkit 3.6.1, XR Hands 1.9, no Meta SDK |
| Input | Khronos Simple, Touch and Hand Interaction profiles, hand tracking |
| Plugins | glTFast 6.20, NaughtyAttributes 2.1.6, LeanTween 2.50 (all UPM) |
| Android | IL2CPP, ARM64, minSdk 32, Vulkan, ASTC, Single Pass Instanced |
| Performance | MSAA 4x, no HDR/post/SSAO, lean shadows, no vsync, depth submission, foveation, 90 FPS target with matching physics step |

Everything is event-driven: no per-frame polling.

### PlayerRig (`PKTemplate/Prefabs`)
Hands + controllers, tracking origin Device, CharacterController and XRI locomotion. On the rig:

| Script | Use |
|---|---|
| `MovePlayer` | `MovePlayer.Instance.MoveEnabled(false)` (also Turn, Teleport, Climb, Jump, GrabMove, Gravity). Disable the component to stop all movement; re-enable restores the previous states. |
| `SceneFader` | `FadeToBlack()`, `FadeFromBlack()`, `CloseScene(name, asyncLoad)`; `onFadedToBlack`/`onFadedFromBlack`, static `SceneClosing`. |
| `RaycastManager` | What each ray points at and trigger clicks: `HitEntered`/`HitExited`/`Clicked(by, target)` events, `IsHit(go, XRInputSource.Left)`, `HitBy(XRInputSource.RightController)`. |
| `GrabManager` | What each hand holds: `Grabbed`/`Released(by, target)` events, `IsHeld(go, source)`, `HeldBy(source)`, `ReleaseAll()`, `SetGrabEnabled(bool)`. |
| `XRInputSources` | Identifies every interactor as `LeftController`, `RightController`, `LeftHand`, `RightHand` or `Gaze`. |
| `FPSManager`, `StatsLogger` | Frame-rate target + physics sync; logs only when FPS drops (with the likely cause). |

`XRInputSource` is a flags enum: exact sources plus `Left`, `Right`, `Controllers`, `Hands`, `Any`.

### Objects
| Script | Use |
|---|---|
| `GrabbableObject` | On an XRGrabInteractable: Allowed Sources (who may grab), Two Handed, Grab Point (where grabbed / attach point), position + rotation Axis Lock (`X`, `Y`, `Z`, `XY`, `XZ`, `YZ`, `XYZ`), travel limits, grab events. |
| `PlayerAreaTrigger` | Player enter/exit events for a trigger zone. |
| `Activity` | Ordered steps completed from UnityEvents, with instruction text. |
| `GrabInfoDisplay` | Debug board: what each hand holds. |

For simple hover/select events on any object, use the XRI interactable's own Inspector events (e.g. XRSimpleInteractable).

`SceneVisitTracker` (static): history, visit counts, `SceneChanged(from, to)`, `FirstVisit`.

### TestScene (`PKTemplate/Scenes`)
Walled room, teleport floor + anchor, free grabbables, a slider and a dial (axis locks), a point-at orb, a player zone, a 5-step Activity, and a Grab Rules table (9 objects labelled by who may grab them, plus a live hand board). Press Play: the XR Interaction Simulator is added automatically (Editor only).

```
DEVSPACE/Assets/
├─ PKTemplate/   Prefabs, Scenes, Scripts/{Interactivity, LocoMotion, SceneHelpers}, Settings/RenderPipeline
├─ Samples/      XRI + XR Hands samples, pruned to what the rig and simulator use
└─ XR/  XRI/  TextMesh Pro/   package settings (fixed locations)
```

## New project

```bash
git switch DEVSPACE-TEMPLATE && git switch -c my-project
```

Give it its own product name and app ID. Pull later template updates with `git merge DEVSPACE-TEMPLATE`. Close Unity before switching branches.
