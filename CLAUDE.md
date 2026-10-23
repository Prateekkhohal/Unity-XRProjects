# wheel-change-trainer

VR wheel-change trainer on DEVSPACE-TEMPLATE (Unity 6000.3.9f1, XRI 3.6, OpenXR, no Meta). Unity project = `DEVSPACE/`.
Identity: `Wheel Change Trainer` / `com.prateekkhohal.wheelchangetrainer`. Template rules (CLAUDE.md on DEVSPACE-TEMPLATE) apply.

## Code: `DEVSPACE/Assets/WheelChangeTrainer/Scripts`
- Core: TrainingEvents (event bus), TrainingId (string ids), TrainingManager (steps, rules, scoring, hints, Guided/Assessment).
- Data: ProcedureDefinition (+ StepCompletion), ProcedureJsonLoader (JSON <-> procedure), BrandingConfig.
- Interaction: PartInteractable, PartSocket, Fastener (thread/torque), FastenerTwistInteractable, WrenchTool, RotaryInteractable, LiftJack, TrainingButton, Inspectable.
- Hands/HandGestureDetector, Feedback (audio/haptics/highlight/hint arrow), UI (instruction/results), Telemetry.
- Editor/WheelChangeDemoBuilder: builds the demo scene; sets serialized fields by name, so renaming a field means updating its `Set(...)` calls.

## Conventions
- Fastener events: sourceId = fastener id, targetId = tool id ("hand" for bare hands). Axis = threadStart.up; positive rotation = tighten.
- Fastener switches between grab (detached) and twist (on stud) on the same collider. The disable-then-enable order matters, and twist starts disabled.

## Known debt
The code was written before the template rules existed. It still has namespaces, `/// summary` blocks, runtime creation and Find calls, and a scene-builder editor script. Refactor it to the template rules, and replace the primitive scene with an authored scene that uses the PKTemplate PlayerRig.

## Next
Play-test in the simulator, swap in CC0 models (CC0_ASSETS.md), record a 60-90 s demo, then build the trainer dashboard backend and AI manual-to-procedure JSON.
