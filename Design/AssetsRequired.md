# Wheel Change Trainer: Assets Required

**Quality bar:** realistic, real-world scale, PBR (metal/rough), and Quest-ready. Hero assets (wheel, nuts, tools) up to ~50k tris each. The whole scene must stay under 500k tris and ~150 draw calls. Textures 2k for hero assets, 1k for the rest. Every asset needs a license that allows commercial use.

**Status:** ✅ in project · 🔶 candidate found (needs download/purchase) · ❌ not found yet

## 3D: hero (the player touches these)
| Asset | Requirements | Status | Candidates (license) |
|---|---|---|---|
| Sedan | Realistic modern sedan; **front-left wheel, hub and brake disc as separate objects**; jack-point notch on the sill; dashboard with a hazard button; handbrake | 🔶 downloaded | [2014 Toyota Corolla E180 EU (with interior)](https://sketchfab.com/3d-models/2014-toyota-corolla-e180-eu-with-interior-36f95efb0585464cae43a25a3b3392e8) by Armored Wave (CC-BY, "free to use in any project"), 84k tris (30k ext + 55k int), real size. To do: split the merged wheels per wheel, add hub + disc + 5 studs, remove the Toyota badges (white-label, trademark). |
| Wheel + tyre (×2: flat + spare) | Alloy rim + tyre, 5-lug PCD, centre bore; **pivot at the wheel centre**, axis = local up; flat-tyre variant | 🔶 | [tire and wheel rim, neosearch](https://sketchfab.com/3d-models/tire-and-wheel-rim-5264bedf765742e284b2b9f15ef4259c) (CC-BY, 35k tris); [Sport Alloy Wheel Rim](https://sketchfab.com/3d-models/sport-alloy-wheel-rim-859a869f75034e6dabf3ed25112304f2) (check license); [Realistic JDM Rim Pack](https://sketchfab.com/3d-models/realistic-jdm-rim-pack-6c0fab94636e4c60b2c2f766fe7f477f) (check license). Poly Haven `old_tyre` ✅ for set dressing only. |
| Lug nuts (×5) + studs (×5) | Chrome conical-seat nut, 19 mm hex; **pivot at the nut centre, +Y out of the stud**; studs on the hub | ❌ | Model in Blender (simple, realistic geometry + chrome PBR). D1 Spec (Sketchfab) rejected: branded red racing nut, not OEM. |
| Lug / socket wrench 19 mm + decoy 17 mm | Cross wheel spanner with 4 socket sizes (the wrong-size ends are the decoy) | 🔶 downloaded | [Lug Wrench (Cross Wheel Spanner)](https://sketchfab.com/3d-models/lug-wrench-cross-wheel-spanner-2c135201029744d98680ec7c086baedb) by dinoxwave (CC-BY), 3.7k tris, single mesh. Scale to ~0.4 m. |
| Torque wrench | Click-type, scale on the handle | ❌ | No usable free realistic model (Sketchfab results are dental/industrial or untextured). Options: buy [CGTrader torque wrench](https://www.cgtrader.com/3d-models/industrial/tool/torque-wrench-9ee51111-4101-4749-9701-e1bc1c345408) ($18), or model one in Blender. Poly Haven `ratchet_wrench` ✅ placeholder. |
| Floor jack (trolley jack) | Saddle, lift arm, pump handle (separate, pivoted), release valve knob | ✅ | 3dmodelscc0 industrial pack (CC0), 2.4k tris, 2k PBR. Split in Blender into Base / LiftArm / PumpHandle with pivots on the real hinge pins. The release valve is part of Base; add a small knob for the interaction. |
| Wheel chock | Rubber car wheel chock | ❌ | Sketchfab results are aviation/branded. Model in Blender (simple wedge + rubber texture). |

## 3D: environment
| Asset | Status | Source |
|---|---|---|
| Service bay floor (anti-slip concrete) | ✅ | Poly Haven `anti_slip_concrete` (CC0) |
| Lighting / reflections | ✅ | Poly Haven `garage` HDRI (CC0) |
| Tool cart, metal toolbox | ✅ | Poly Haven (CC0) |
| Shelves, fluorescent lights, roller-shutter door, oil cans | 🔶 | Poly Haven `steel_frame_shelves_01`, `mounted_fluorescent_lights`, `rollershutter_door`, `small_oil_can_01` (CC0) |
| Bay walls/markings | ❌ | Build from primitives + an ambientCG/Poly Haven paint texture |

## Virtual trainer (see VirtualTrainer.md)
| Asset | Requirements | Status | Candidates |
|---|---|---|---|
| Realistic male technician | Humanoid rig, face blendshapes (visemes/blink), work overalls, ≤40k tris, 2k textures | 🔶 downloaded | [Joe, Realistic Human](https://sketchfab.com/3d-models/joe-realistic-human-3d-model-2a108401fe5547409a3ad666b9b7d6b3) by Arjun P Krishna (CC-BY), 53k tris, realistic face. **Not rigged, no blendshapes, T-shirt + shorts.** Needs auto-rig (Mixamo, Adobe login) + overalls; lip-sync limited to jaw/gestures. A paid Character Creator model is the production option. |
| Animations | Idle, walk, talk gestures, point, thumbs-up, demonstrate-turn, head-shake | 🔶 | Mixamo (free with an Adobe account, check the commercial terms), retargeted to the Humanoid rig |
| Voice | ~60 lines (StorylineScript.md), 2 variants for common ones | ❌ | Pre-generated TTS or recorded actor, exported as .ogg. Subtitles from the same text. |

## Audio
| Asset | Status | Source |
|---|---|---|
| UI: click, step complete, success, error | ✅ | Kenney Interface Sounds (CC0) |
| Impacts: snap, crack, ratchet, torque click, jack pump | ✅ (placeholder quality) | Kenney Impact Sounds (CC0). Upgrade to recorded tool foley later (freesound.org CC0 filter). |
| Workshop ambience (distant compressor, radio murmur) | ❌ | freesound.org CC0 |
| Air hiss for the jack release valve, tyre thud on the floor | ❌ | freesound.org CC0 |

## Decisions needed
1. **Budget:** the realistic car, wrenches and trainer are only realistic as paid assets (~$100–200 in total) or CC-BY (free, with credits in the app). Which way?
2. **Sketchfab:** ✅ token provided (used only from an environment variable, never stored). CC-BY credits are collected in each download's LICENSE.txt for the in-app credits screen.
