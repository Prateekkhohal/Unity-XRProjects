# Change a Flat Tyre: VR wheel-change trainer

A VR trainer for people who have never changed a tyre. It runs on any OpenXR headset (no Meta SDKs) and is white-label. The trainee changes a punctured front-left wheel in a service bay, guided by Ravi, a virtual technician. Every interaction is physical:
- Wheel nuts take real torque: two hands on the cross spanner, or one on a long torque wrench. The car follows its owner's manual: 21 mm nuts, loosen about one turn on the ground before jacking, final torque 103 N·m in a star pattern.
- A lifted wheel spins if you try to crack it.
- The floor jack rolls, pumps and lowers with its valve.
- The wheel slides off the studs and has to be laid flat, face up.
- Tools collide with the car, cart and floor, and every part sounds like what it is (metal tools and nuts, rubber tyres, the click of the torque wrench).

## Modes
| Mode | For | Help |
|---|---|---|
| Easy | first-timers | everything glows, arrows show the motion, parts snap into place like sockets (8 cm, 60°), extra strength, hold trigger to turn, unscored |
| Medium | some experience | the part glows, socket snapping (5 cm, 40°), hold trigger to turn; stuck? hints show the motion (−3 points each) |
| Hard | assessment | no glow, real force, a socket only goes on within 1.2 cm and 12° (shown live), scored (hints −5) |

## Flow
Lobby warm-up (grip, trigger, twist) → **Make it safe** (open the door, sit in, hazards, handbrake, get out, close the door, chock the diagonal wheel, find the nail) → **Remove the wheel** (spanner, loosen the nuts on the ground, jack under the jack point, pump, spin the nuts off, wheel off and flat) → **Fit the spare** (spare on with the holes lined up, nuts started by hand, tightened lightly in a star pattern, lower slowly, torque to the click at 103 N·m, stow the wrench) → **Debrief** (verdict, safety/order/technique, what to work on with why and how, all five nut torques, time per step).

Fourteen kinds of mistakes are caught and explained, for example:
- wrong-side chock
- wrong socket
- loosening in the air
- wrong jack point
- pumping with the valve open
- dropping the car
- a one-handed wheel
- leaving the wheel upright
- a dropped nut
- cross-threading
- skipping the star pattern
- final torque with a spanner
- over-torque
- doing steps out of order

Each session writes a JSON report for a trainer dashboard.

Helping the player: a hand popup (step, why, live torque or jack reading, Replay narration, Hint, Kneel/Stand) that parks itself on the bumper while you work at the wheel, live readouts above the nut, cyan glows on the part and on where it goes, and flat arrows that turn the right way.

## Run
Open `DEVSPACE/` in Unity 6000.3.9f1, open `Assets/WheelChangeTrainer/Scenes/00_Lobby.unity` and press Play. Use a headset over OpenXR, or the XR Interaction Simulator (keys and a step-by-step guide: [Design/HowToPlay.md](Design/HowToPlay.md)).

## Build
File > Build Profiles > Android (OpenXR, IL2CPP, ARM64, API 32+), scenes 00–04 in order. The XR Interaction Simulator is editor-only and is not shipped.

Credits: [CREDITS.md](DEVSPACE/Assets/WheelChangeTrainer/CREDITS.md). Design docs are in `Design/`.
