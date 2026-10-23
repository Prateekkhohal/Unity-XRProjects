# Wheel Change Trainer

A hand-tracked, physics-based VR trainer for a roadside wheel change, built on the `DEVSPACE-TEMPLATE` branch. It is vendor-neutral OpenXR and white-label.

The procedure has 13 scored steps:
- Break the lug nuts loose. They need breakaway torque, so bare hands can't do it.
- Jack up the car.
- Lift the wheel off with two hands.
- Thread the nuts back on by hand.
- Tighten them in a star pattern with a clicking torque wrench set to 110 Nm.

The trainer catches wrong order, wrong tool, the decoy 17 mm socket, star-pattern violations and dropped parts.
Guided mode gives highlights and hints. Assessment mode gives no help, and hints cost points. Each session ends with a results panel and a JSON report, and telemetry goes to your backend.

**Run it:** open `DEVSPACE/` in Unity 6000.3.9f1, then use **Tools → Wheel Change Trainer → Build Wheel Change Demo**.
The manual is at [DEVSPACE/Assets/WheelChangeTrainer/README.md](DEVSPACE/Assets/WheelChangeTrainer/README.md).

**Status:** early prototype. The scene is generated from primitives, and CC0 models are next.
