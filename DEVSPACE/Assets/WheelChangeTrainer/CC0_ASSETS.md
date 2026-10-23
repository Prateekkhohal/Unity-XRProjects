# Free models for the wheel-change trainer

Always confirm the licence on the download page before shipping to a client.

## CC0 (public domain, commercial use, no credit needed)

| Need | Source | Notes |
|---|---|---|
| Car body + wheels | Kenney **Car Kit**: https://kenney-assets.itch.io/car-kit (also https://opengameart.org/node/110001) | 40+ low-poly vehicles, FBX/OBJ/glTF. Separate wheels. Stylised. |
| Floor jack | 3dmodelscc0 **Free CC0 Industrial 3D Models**: https://3dmodelscc0.itch.io/free-cc0-industrial-3d-models | Pack includes a Car Jack, work lights, gas can, trolley, barrels (good garage dressing). |
| Wrench | pensamientoazul **Wrench**: https://pensamientoazul.itch.io/wrench | CC0. Re-use as lug wrench / torque wrench body. |
| Garage props | Kenney Survival Kit / Retro Urban Kit (kenney.nl) | CC0 shelves, crates, tools. |
| Textures (concrete floor, rubber, metal) | ambientCG (ambientcg.com) and Poly Haven (polyhaven.com) | Both CC0. Poly Haven also has CC0 HDRIs for reflections. |

## Free but NOT CC0 (check terms)
- Ryan King **Nuts and Bolts** (Gumroad, $0): author says free for any personal or commercial use.
  https://ryankingart.gumroad.com/l/ngrFA
- Sketchfab: filter Downloadable + licence "CC0" or "CC Attribution" (attribution required for CC-BY).

## Fastest path tonight
The primitives already work. For the demo video, swap only what the camera sees most:
1. Car body (Kenney Car Kit sedan). Keep the primitive hub/studs hidden behind the wheel.
2. Wheel (Kenney wheel or a Sketchfab CC0 tyre). Rotate the child so the axis is local +Y.
3. Jack (3dmodelscc0 pack).
4. Concrete floor texture from ambientCG.
Nuts and wrenches read fine as primitives at VR scale.
