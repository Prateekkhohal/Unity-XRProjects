# wheel-change-trainer

VR wheel-change trainer on DEVSPACE-TEMPLATE (Unity 6000.3.9f1, URP, XRI 3.6, OpenXR, no Meta). Unity project = `DEVSPACE/`; everything for this branch is in `Assets/WheelChangeTrainer`. Template rules apply:
- no namespaces
- one-line comments only
- no runtime creation, Find calls or Update polling
- serialized references
- XRI events instead of wrapper components

## Structure
- Scenes: 00_Lobby (warm-up + Easy/Medium/Hard), 01_MakeSafe, 02_RemoveWheel, 03_FitSpare, 04_Results. Each chapter has one `ChapterFlow` ("Training") with its steps; `TrainingSession` (static) carries settings, step timings, mistakes, nut results and writes a JSON report (persistentDataPath/Reports).
- Difficulty: `DifficultySettings` assets in `Settings/` (guidance at start, idle hints, hand strength, alignment/capture tolerance, placement snap, auto-run nuts, turn assist, scoring). Easy/Medium capture like sockets (8 cm/60°, 5 cm/40°); Hard 1.2 cm/12°, and `WorldReadout` shows the live offset against the limit. `MistakeCatalog` asset: per mistake its category, title, why, fix and Ravi's line.
- Guidance: `GuidanceDirector` shows the step's `Highlightable` rim glows (AutoXR/HighlightRim, cyan) and `MotionHint` arrows (AutoXR/HintOverlay, drawn on top; labels billboard to the camera with a leader line); green burst + haptic tick on step completion. `WorldReadout` floats live torque above a tight nut and tyre lift above the wheel (for when both hands are on a tool). Destination rings (chock spot, jack point, hub, lay-flat, wrench spot) are `Highlightable`s in the step's glow list. `HandPopup` rides on the left controller/hand (step, action, live torque/jack readout, feedback, score, Hint).
- Physics:
  - `LugNut`: thread, clamp and breakaway state; hand-starting by wrist twist.
  - `WheelNuts`: thread constants and the rules (star pattern, spec torque, over-torque, wrong tool, cross-thread, dropped nut, cracked in the air).
  - `NutWrench`: quasi-static torque solver. Hands are strength-limited springs, torque = lever arm × force; it never steps past the hand. The torque wrench clicks and breaks over.
  - `WheelHub`: the hub turns in the air once the drivetrain hold (40 Nm) is beaten.
  - `WheelMount`: the wheel slides on the studs, the holes must line up, and two hands are expected.
  - `FloorJack`: rolls on the floor; hydraulic strokes; the saddle meets the jack point or blocks; the valve `Knob` controls lowering speed.
  - `RestingPlacement`: judges where a released part comes to rest (chock, wheel, stowed tool).
  - `CarDoor`, `SeatPlayer` (fade into the driver's seat and out), `PushButton`, `Lever`.
- Car spec (owner's manual, Corolla E170/E180): 21 mm M12x1.5 nuts (`WheelNuts.m_NutHexMm`), loosen about one turn on the ground (`m_LoosenDegrees`), final torque 103 N·m (accept 98–125), lay the wheel face up.
- Player help: `HandPopup` (Replay narration, Hint, Kneel/Stand via `PlayerHeight` on the rig's camera offset) docks on the bumper inside a `DockZone`; trigger held = turn assist (`NutWrench`, `LugNut`, `Knob`) in Easy/Medium; far-grabbed tools come to the hand.
- Layers: `Player` (rig's CharacterController) and `Grabbable` (loose parts) ignore each other, so carried parts can't push or lift the rig. `FloorSlab` (thick box) under the floor plane; `FallCatcher` trigger below the bay sends anything with `ReturnToStart` back to its start pose.
- Physics/feel: car `BodyColliders` (Ignore Raycast layer, so XR rays and teleport pass), loose tools and the chock use velocity tracking, `ImpactSound` (Kenney CC0) on tools, nuts, wheels, chock, jack; thread ticks in `WheelNuts`.
- Text: Poppins (OFL) with Noto Sans Symbols 2 / Noto Sans fallbacks in `Fonts/`; world labels use `M_LabelOverlay_Poppins`.
- Car model: debadged; Door_FL, Handbrake, HazardButton split as real parts; flat FL tyre with nail + crayon ring (Blender scripts in ~/Documents/Claude/tools: blender_debadge_corolla.py, blender_car_parts.py).
- Scenes are built from scripts (~/Documents/Claude/work/wheel: build_common.inc, ui2.inc, scene2.inc, w6*.body, wrap.py), not by hand.

## Gotchas
- Unity is left-handed: a positive AngleAxis about an axis pointing at you looks clockwise. Tightening = + about the nut's outward axis.
- XRI unparents grabbed objects (cache hinge parents); attach points are placed after OnGrab (use interactor.transform, init lazily); sample wrist twist only in the Dynamic phase; two-hand grabs need SingleAndMultiple transformers.
- GRIP picks things up (select). TRIGGER presses buttons, door handles, the door edge and the seat: hands have Allow Hovered Activate, and those objects listen to `activated`, not `selectEntered`. TRIGGER also presses UI and runs turn assist while holding a tool.
- EditorSceneManager.NewScene unloads assets nothing references: load assets after opening a scene.
- Kinematic child rigidbodies under moving parents need interpolation None.
- A nut carried in a socket: no interpolation and IgnoreCollision with the tool while inside, or it lags behind / gets flung when it falls out.
- Changing a serialized default doesn't touch existing prefabs/scenes (the amber-to-cyan glow migration). `~/Documents/Claude/work/wheel/validate.cs` checks step wiring, empty refs and glow colour: run it after scene edits.
- Ravi = Models/Trainer/indian-man-in-kurta (Sketchfab, Free Standard), imported **Humanoid** (eye bones unmapped) so the Mixamo clips in Animations/Trainer (also Humanoid) retarget. Outfit (built by ~/Documents/Claude/work/wheel/w140_trousers3.cs, w134_tucked.cs, w138_formal.cs, w143_shoes.cs, w139_feet.cs, w142_reimport.cs, in that order; check with q_view.cs / q_feet.cs renders incl. low and back views): kurta tucked as a light-blue shirt, trousers = one continuous tube per leg (half-hip outline above the crotch, round legs below; plain charcoal), belt + buckle, striped tie with a knot in the collar, CC-BY oxfords as two objects (Shoe_L/Shoe_R, placed from the foot bones at 10° toe-out; the FBX's outfit_shoes is disabled); the body's hidden feet are removed. `TrainerFace` drives his ARKit/viseme blendshapes (voice level → visemes, blinks, smile per gesture). Skin is matte (the scan's gloss made lid/nostril edges silver). The old Ravi.fbx is unused.
- After every play session: `git checkout -- DEVSPACE/Assets/Samples`.

## Known issues / next
- Voice lines are placeholder macOS TTS (Sounds/TrainerLines.tsv is the script; regenerate with `say -v Rishi`).
- Tune on a headset (hand spring stiffness, tolerances, label sizes), then record the demo video.
