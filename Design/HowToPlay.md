# Wheel Change Trainer: how to play (XR Interaction Simulator, no headset)

## 1. Simulator keys (from the project's XRI 3.6.1 simulator bindings)

| What | Key |
|---|---|
| Switch FPS mode / device mode | **Tab** |
| Control the right / left / both controllers | **]** / **[** / both (press twice: controller ↔ hand) |
| Control the head | **H** |
| Move the selected thing | **W A S D**, **Q** down, **E** up, **mouse scroll** forward/back |
| Rotate it with the mouse | hold **right mouse button** + move the mouse |
| Rotate with keys | **arrow keys** |
| Lock movement to one axis | **V** (X), **C** (Y), **Z** (Z) |
| Reset poses | **R** |
| **Grip** (pick up tools, parts, levers) | **G** (left hand: hold **Shift** + G) |
| **Trigger** (buttons, door handles, seat, UI, turn assist) | **T** (left hand: **Shift** + T) |
| Thumbstick of the active controller (walk / turn) | **I J K L** |
| Simulator menus | **Y** input selection, **X** actions |

Tip: in FPS mode (Tab), WASD walks your whole body and the mouse looks around; switch to the right controller (**]**) to reach for things.

## Two hands in the simulator (turning the spanner yourself)
The simulator keeps a button held on a controller when you switch to the other one, so you can hold with both:
1. **]** (right controller), put it on the spanner's right arm, **hold G**, then press **[** while still holding G. The right grip stays on.
2. Now on the left controller: put it on the left arm, **hold G**. Both hands hold the spanner.
3. Turn it by moving one arm at a time (hold the key, the other hand keeps gripping):
   - **Anticlockwise (loosen)**: **[** then hold **Q** (left arm down); **]** then hold **E** (right arm up). Repeat in small moves.
   - **Clockwise (tighten)**: **[** then hold **E** (left arm up); **]** then hold **Q** (right arm down).
4. Easier (Easy/Medium): with the spanner on the nut just **hold T**; it turns the right way for the step at full hand strength.
5. Let go: press **G** again on each controller (switch with **[** / **]**).

## 2. How interactions work in this game

- **GRIP (G) = pick things up**: tools, nuts, the wheel, the chock, the jack handle, the handbrake lever.
  - **Near**: put the controller on the part and press G.
  - **Far**: point the ray at the part and press G. Tools now **fly to your hand**; then walk them to where they go.
- **Hold G to keep holding**, release G to let go.
- **Socket snapping (Easy and Medium)**: bring a part *near* where it goes, roughly lined up, and it snaps into place square:
  - spanner/torque wrench onto a nut: within 8 cm and 60° (Easy), 5 cm and 40° (Medium)
  - a nut onto a stud tip the same way
  - the spare onto the hub from about 10 cm (Medium) / 17 cm (Easy) out; it turns itself to the nearest hole position
  - releasing the chock, the wheel or the torque wrench near its cyan ring places it (35 cm Easy, 25 cm Medium)
  - Hard needs real precision (1.2 cm, 12°) and has no snapping.
- **TRIGGER (T) = press**: the hazard button, door handles, the door edge, the driver's seat, and UI buttons on the hand popup (Replay, Hint, Kneel).
- **Turn assist (Easy and Medium)**: while holding a spanner that is on a nut, or a nut on its stud, or the jack's valve knob, **hold T** and it turns for you at real hand strength. Loosening steps turn anticlockwise; tightening steps clockwise. Hard mode has no assist.
- **Hand popup** (left controller): step, what to do, why, live torque/jack reading.
  - **Replay**: hear the narration again.
  - **Hint**: show glow + arrows + full instruction (costs points in Medium/Hard).
  - **Find the puncture**: grabbing or clicking the nail counts at once; pointing at it needs a short hold.
  - **Kneel / Stand**: drops your view 0.6 m to work at wheel height, and back.
- **At each work spot** the instructions park beside the work (left of it, facing you, at reading height); between spots they return to your hand.
- **Progress**: the popup header shows the chapter bar and, on nut steps, nuts done (●●●○○ 3/5); a bar above the nut or jack shows how far the current action has got (cracking, one turn loose, spinning off, threading on, torque, tyre lift). Turns green when done.
- **Work spots (all modes)**: when a step starts, the game fades and puts you where that step is done, facing the work, kneeling or standing (cart for tools, kneeling at the wheel for nuts, by the jack to raise and lower). **Go** on the popup takes you back there if you wander off. Picking up the chock takes you, chock in hand, to the far back tyre.

## 3. The job, step by step

### Chapter 1: Make it safe
1. **Open the door**: G on the outside door handle.
2. **Sit**: point at the driver's seat, G. You are seated.
3. **Hazards**: point at (or touch) the red triangle on the dashboard, G.
4. **Handbrake**: G on the lever beside the seat, hold, move the hand **up**, release.
5. **Get out**: G on the inside door handle.
6. **Close the door**: G on the door's back edge (or its handle).
7. **Chock**: G the yellow chock, carry it round to the **back tyre on the far side** (diagonal to the flat), set it on the cyan floor ring against the tyre, release.
8. **Find the puncture**: point the hand ray at the nail in the flat tyre (yellow crayon ring) and hold until the ring fills.

### Chapter 2: Remove the wheel (Toyota spec: **21 mm** nuts)
1. **Spanner**: G the cross spanner on the cart (it comes to your hand).
2. **Loosen ~one turn, wheel on the ground**: walk to the wheel (Kneel helps). Push the **21** end straight onto a nut. Hold T (assist) or turn it **anticlockwise** until it gives, then about one more turn. All five.
3. **Jack**: G the jack and roll it so the round pad is under the **cyan ring** behind the front wheel, release.
4. **Raise**: G the long jack handle, pump up/down (move hand up and down) until the tyre clears the floor. Valve knob must be closed.
5. **Nuts off**: spanner on each nut, anticlockwise (T assist) until it comes off **inside the socket**; hold the socket over the round tray and tip it in.
6. **Wheel off**: two hands (G on both) on the tyre, pull it straight off, lay it **flat, face up** in the cyan ring.

### Chapter 3: Fit the spare
1. **Spare on**: two hands, lift it to the hub, turn until the holes meet the studs, push on.
2. **Nuts by hand**: G a nut from the tray, hold it square on a stud tip, twist your wrist **clockwise** (or hold T). All five.
3. **Snug** with the spanner, **clockwise**, in the numbered star order 1 → 5 (light).
4. **Lower**: G the small brass valve knob on the jack, twist **anticlockwise** slowly (or hold T briefly) until the car is down.
5. **Final tighten**: torque wrench (preset **103 N·m**) on each nut in number order, **clockwise** until it **clicks**, then stop. Holding past the click is over-tightening.
6. **Stow**: put the torque wrench back on the cyan ring on the cart.

## 4. Rules the game checks (mistakes)
- Make it safe first (hazards, handbrake, chock on the diagonal wheel) before lifting.
- Loosen the nuts **on the ground**; loosening in the air just spins the wheel.
- Right socket only: **21 mm**. 17/19 won't fit; 23 slips and rounds the nut.
- Jack only at the jack point; valve closed while pumping; lower slowly.
- Two hands on the wheel; lay it flat; don't drop nuts on the floor.
- Start nuts by hand, straight (no cross-threading).
- Star pattern for snug and final torque; final torque with the torque wrench, stop at the click.
