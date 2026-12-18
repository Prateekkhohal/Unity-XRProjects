# Issues

Found by recorded tests (videos: ~/Desktop/WheelTrainer_Tests). Status: FIXED (verified by a test), OPEN, or ASK (needs a decision).

| # | Area | Issue | Cause | Status |
|---|------|-------|-------|--------|
| 1 | Interaction | Nothing could be grabbed after the layer change | Hand casters only saw the Default layer; parts moved to Grabbable | FIXED: casters include Grabbable (grab probe: hover, select, lift OK) |
| 2 | Player | Player "thrown" across the bay | Work-spot auto-move teleported on every step start and every chock grab (3 moves in one chock step in the user's log) | FIXED: auto-move off, Go button only |
| 3 | Physics | Parts could be pushed through the floor and lost | Zero-thickness floor plane, discrete collision | FIXED: floor slab, continuous collision, FallCatcher returns parts (test_B_floor) |
| 4 | Physics | Carried parts could push or lift the rig | Rig and parts on colliding layers | FIXED: Player/Grabbable ignore each other |
| 5 | Ravi | Gestures kept playing after his line ended | Gesture states only exited at clip end | FIXED: gestures end with the line (test_C_ravi: idle 0.7 s after voice) |
| 6 | Chapter 2 | Wheel nuts dropped (user's session) | Carried nut fell out on any momentary tilt; a held wrench snagged on the cart stayed behind | FIXED: nut falls out only when the opening is held >45 deg down for 0.2 s; snagged wrench catches up to the hands |
| 7 | Tests | Old harness never moved the headset; Game view stared at the car roof | Harness moved controllers only | FIXED: player-view bot (head looks, walks, reaches), records the player camera |
| 8 | Interaction | Hazard button, door handles, door edge, seat only worked with GRIP | Wired to select | FIXED: TRIGGER presses them (hovered activate), GRIP only picks up; texts updated (PV_01_MakeSafe: grip does nothing, trigger presses) |
| 9 | Interaction | Seated, nothing on the dashboard could be pointed at | The seat's click collider stayed on and caught every ray from inside | FIXED: seat collider off while seated |
| 10 | Player | Player could walk through the wheels into the car | Wheels on the Grabbable layer (ignored by the player) left the arches open | FIXED: Player-only blockers over each wheel/arch (PV_walk_into_car: all 5 approaches blocked) |
| 11 | Scene | A raw T-pose copy of the new character stood in chapter 1 | Loose model.fbx instance saved in 01 | FIXED: removed |
| 12 | Tests | Bot carried on after a failed step | No step checks | FIXED: bot stops at the first step that doesn't advance |
| 13 | Tests | Bot's handbrake grab point and nail approach were stale (straight line through the car) | Fixed offsets from before the mesh change | FIXED: grabs the lever end and pulls along its arc; walks round the car, kneels at the nail. Chapter 1 passes all 8 steps from the player's view |
| 14 | Chapter 2 | Cracking nuts: last nut screwed itself back on hard (over-torque mistake) when the step finished mid-turn | Turn-assist direction read live from the step | FIXED: direction fixed when the trigger goes down; no assist in non-nut steps |
| 15 | Chapter 2 | A nut loosened one turn could "un-count" when the wrench came off | Crack check was live | FIXED: loosened nuts latch |
| 16 | Chapter 3 | Jack valve turn assist always ended in "Let the car down too fast" | Assist opened without limit | FIXED: assist stops at a safe opening (PV_03_FitSpare: no mistakes) |
| 17 | Chapter 3 | Step said "turn CLOCKWISE" before any nut was on | Wording | FIXED: "Put all 5 nuts on by hand first (spin CLOCKWISE)" |
| 18 | Chapter 1 | Passes all 8 steps from the player view (PV_01_MakeSafe) | | VERIFIED |
| 19 | Chapter 2 | Passes every step; all 5 nuts land in the tray (2-7 cm from centre), no mistakes (PV_02_RemoveWheel) | | VERIFIED |
| 23 | Chapter 2 | Carried nut fell out while walking; nut flung when dropped | Spill on any 45 deg tilt; teleported transform, not body | FIXED: Easy/Medium spill only fully upside down; over the tray it drops straight in (snap), body moved with it; Hard tips at 45 deg |
| 24 | UI | Loosened nut kept the same cyan pulse as an untouched one | Glow had no "done" state | FIXED: a nut's glow turns green once it is done for the step (PV_02_glow: 1, 1-2, 1-3, 1-4 green in turn) |
| 20 | Chapter 3 | Passes every step end to end, no mistakes (PV_03_FitSpare) | | VERIFIED |
| 21 | UI | Instructions panel stayed on the controller and spun with the wrist | Docking only ran inside the work-spot auto-move, which was turned off (#2) | FIXED: panel docks on the step's mount at every step start (PV_dock_check: parented to the PickWrench mount) |
| 22 | Build | APK rebuilt 2026-10-25 10:52 with all fixes, Quest VR manifest verified; untested on a headset | | OPEN: headset check |

