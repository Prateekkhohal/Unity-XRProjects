# Unity-XRProjects

XR projects built on **DEVSPACE**, a clean, vendor-neutral Unity OpenXR template.
The `DEVSPACE-TEMPLATE` branch is the template. Every other branch is a project created from it.

## DEVSPACE template

A ready-to-build Unity 6.3 URP project for OpenXR headsets. It has hands and controllers set up and **no Meta SDK or Meta-specific features**.

| | |
|---|---|
| Engine | Unity 6000.3.9f1, URP 17.3 |
| XR | OpenXR 1.18, XR Interaction Toolkit 3.6.1, XR Hands 1.9, XR Plug-in Management 4.6 |
| Input | Khronos Simple Controller, Touch controller profile, Hand Interaction profile (`XR_EXT_hand_interaction`), hand tracking (`XR_EXT_hand_tracking`) |
| Samples | XRI Starter Assets, Hands Interaction Demo (XR Origin Hands rig), XR Interaction Simulator, XR Hands HandVisualizer |
| Targets | Android OpenXR standalone headsets (Quest, Pico, …) and PC VR |
| Android | IL2CPP, ARM64, minSdk 32, Vulkan, ASTC, Single Pass Instanced |

**Tools → DEVSPACE → Configure OpenXR (vendor-neutral)** re-applies the whole XR setup, including turning every Meta feature off. It is safe to run any time.

## Layout

```
Unity-XRProjects/          ← git root (.gitignore, docs)
├─ README.md
├─ CLAUDE.md
├─ Docs/KNOWLEDGE.md       decision log: what was set up and why
└─ DEVSPACE/              ← Unity project: open this folder in Unity Hub
   ├─ Assets/DEVSPACE/    template tools
   ├─ Assets/<Project>/    project code (project branches only)
   ├─ Packages/
   └─ ProjectSettings/
```

The Unity folder is called `DEVSPACE` on every branch, so switching branches keeps the same Unity Hub entry and import cache. **Close Unity before switching branches.**

## Getting started

1. Clone the repo and open `DEVSPACE/` in **Unity 6000.3.9f1**.
2. No headset (or on macOS): drag the **XR Interaction Simulator** prefab into a scene and press Play.
3. Headset: switch the build target to Android, then **Build And Run**.

## Starting a new project

```bash
git switch DEVSPACE-TEMPLATE
git switch -c my-new-project
```

Then put the project's code in `DEVSPACE/Assets/MyNewProject/`, set its own product name and app id, and log its decisions in `DEVSPACE/Assets/MyNewProject/KNOWLEDGE.md`.
To pull later template improvements into a project, run `git merge DEVSPACE-TEMPLATE` from the project branch.

## Author

**Prateek Kumar**, XR and backend engineer · [Portfolio](https://prateekkhohal.github.io) · [LinkedIn](https://linkedin.com/in/prateek-khohal)
