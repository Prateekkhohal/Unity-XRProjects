# Wheel Change Trainer (white-label XR service trainer)

Hand-tracked, physics-based automotive service training for Meta Quest (OpenXR), Unity 6.3 + XR Interaction Toolkit 3.x.
One click builds a fully wired, playable scene from primitives; you then swap in CC0 models.

## What the trainee does (13 scored steps)

1. Inspect the damaged tyre (point and dwell, or touch)
2. Pick the correct 19 mm wrench (17 mm is a decoy: wrong size is rejected and logged)
3. Break all 5 lug nuts loose while the wheel is on the ground (needs breakaway torque, hands can't do it)
4. Position the floor jack in the jack-point socket
5. Pump the jack handle (full strokes) to raise the car (valve must be closed)
6. Spin the nuts off (they stay in your hand)
7. Lift the heavy wheel off with two hands, place in the drop zone
8. Fit the spare onto the hub
9. Hand-start each nut on its thread (push on, twist clockwise)
10. Snug to 20 Nm in a star pattern (order is checked)
11. Lower the car with the release valve
12. Final torque 110 Nm with the clicking torque wrench, star pattern, must be that tool
13. Stow the jack (locked while the car is raised)

Mistakes detected: wrong order, wrong tool, wrong socket size, over-torque (>140 Nm), star pattern violation,
loosening while lifted (wheel spins), dropped parts. Guided mode = highlights, arrow, auto hints.
Assessment mode = no help, hints cost points. Results panel + JSON report per session.

## Interactions

| Interaction | Where | How |
|---|---|---|
| Grip / grab | wheels, jack, tools, nuts | XRI grab, dynamic attach, two-hand on wheels |
| Heavy feel | wheels | velocity tracking, lags one-handed, full speed two-handed |
| Snap / place | hub, jack point, drop zone | `PartSocket` filtered by part id/type, ghost preview |
| Twist | nuts on studs | `FastenerTwistInteractable`, wrist roll around stud axis |
| Lever / tighten | wrenches | `WrenchTool` seats on nut, lever around axis, torque model |
| Ratchet | torque wrench | free back-swing, trigger flips direction, click at 110 Nm |
| Pump lever | jack handle | `RotaryInteractable` Lever mode, stroke counting |
| Knob | release valve | `RotaryInteractable` Knob mode |
| Point / dwell | inspection marker | `Inspectable` hover dwell |
| Poke | control buttons | `TrainingButton`, fingertip distance (no poke filter setup) |
| Gestures | anywhere | `HandGestureDetector`: Point, Pinch, Fist, ThumbsUp, OpenPalm |
| Haptics | everything | controller rumble on ticks, seat, crack, click |

## Setup

The XR setup (packages, OpenXR, samples, TMP, PlayerRig, simulator) comes from `DEVSPACE-TEMPLATE`.

1. Open `DEVSPACE/` in Unity 6000.3.9f1.
2. Open a new scene, delete the Main Camera, and drag in `PKTemplate/Prefabs/PlayerRig` at **(-0.6, 0, -1.2)** facing +Z.
3. Run **Tools > Wheel Change Trainer > Build Wheel Change Demo**, then press Play. The simulator spawns automatically in the Editor.

### Android / Quest build settings
Platform Android, Texture compression ASTC, IL2CPP, ARM64 only, Min API 32+, Internet Access = Require
(only if you use telemetry), Graphics: URP, Vulkan, Single Pass Instanced (OpenXR settings).

## Swapping in real models (keep the logic)
Every interactive object is a **root GameObject with the components** + **child primitives for visuals**.
To swap: drop your model under the root, delete the primitive children, re-fit colliders.
Rules that must hold:
- **Nuts**: model +Y points out of the stud. Pivot at nut centre.
- **Wheels**: axis along local +Y (rotate the model child, not the root).
- **Wrenches**: `SocketHead` empty at the socket opening, +Y pointing back into the tool.
- **Jack**: only the base collider is in the jack's `PartInteractable.colliders` list.
- Keep `ThreadStart_n` transforms where your stud tips are.

## White-label
- `Generated/Branding.asset`: company, product, logo, colours, telemetry endpoint, API key. One per client.
- Procedures are data: `Generated/WheelChange_Procedure.asset` and `StreamingAssets/procedures/wheel_change.json`.
  Set `TrainingManager.procedureJsonFile` to load JSON at runtime (AI-generated procedures plug in here).
- Everything is addressed by `TrainingId`, so new procedures (brake pads, battery swap, assembly lines)
  reuse the same components with different ids.

## Telemetry
POSTs batched events to `{endpoint}/events` and the final `SessionResult` to `{endpoint}/sessions`
(Bearer apiKey). Without an endpoint it still saves `persistentDataPath/sessions/*.json` on the headset.

## Performance checklist (Quest 2/3 at 72-90 Hz)
- URP asset: MSAA 4x, HDR off, no post-processing, shadow distance 5 m, 1 cascade or baked only.
- Bake lighting for the static environment, mark it Static. Use light probes for the moving parts.
- Generated materials have GPU instancing on. Prefer opaque. For glass: one-sided, no refraction,
  fresnel-faked transparency, render after opaques, keep overdraw low.
- OpenXR: Foveated Rendering (Meta) on, Symmetric projection on Quest 3, target 90 Hz.
- Textures ASTC 6x6, max 2K, mipmaps on. LODs on the car body. Occlusion culling bake.
- Keep draw calls under ~150 and triangles under ~500k for the whole scene.

## Recording the portfolio demo
Meta Quest > Camera > Record video (or cast to PC + OBS). 60-90 s: inspection, wrong 17 mm wrench rejected,
crack-loose, jack pump, two-hand wheel lift, hand threading, star pattern, torque click, results panel.
