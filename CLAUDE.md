# CLAUDE.md: Unity-XRProjects

## Repo model
- Git root: `Unity-XRProjects/`. The Unity project is **`DEVSPACE/`**, and it has the same folder name on every branch.
  Open `DEVSPACE/` in Unity Hub. Repo docs (README, CLAUDE.md, Docs/) live outside it, so Unity never imports them.
- **`DEVSPACE-TEMPLATE`** is the default branch: the clean, vendor-neutral XR base. Template-owned code is in
  `DEVSPACE/Assets/DEVSPACE/`.
- Each project is a branch created from `DEVSPACE-TEMPLATE`. Project code lives in
  `DEVSPACE/Assets/<ProjectName>/`, together with that project's own `CLAUDE.md` and `KNOWLEDGE.md`.
- Template improvements are committed on `DEVSPACE-TEMPLATE` and then merged into project branches (`git merge DEVSPACE-TEMPLATE`).
  Never merge a project branch back into the template.
- **Close Unity before switching branches.** Otherwise the Editor reimports while files change under it.

## Hard rules
- **No Meta dependencies**: no Meta XR SDK, Oculus XR Plugin, com.unity.xr.meta-openxr, or Meta-prefixed
  OpenXR features. Use Khronos profiles. `Assets/DEVSPACE/Editor/XRProjectSetup.cs`
  (Tools > DEVSPACE > Configure OpenXR) enforces this. Re-run it after package updates.
- **Log every change** (packages, settings, fixes, decisions) with its reason: template-level changes go in
  `Docs/KNOWLEDGE.md`, project-level changes go in `DEVSPACE/Assets/<ProjectName>/KNOWLEDGE.md`.
- **No AI attribution, ever**: no `Co-Authored-By` trailers, no "Generated with Claude Code" in commits, PRs or files.
- Drive the open Editor with the Unity CLI (`~/.unity/bin/unity command ... --project-path DEVSPACE`,
  Claude plugin `unity:unity-cli`) rather than hand-editing .unity/.asset YAML.
- Claude's own tools/notes live in `~/Documents/Claude/`, never a temp scratchpad.

## Stack
Unity 6000.3.9f1, URP 17.3, OpenXR 1.18, XR Interaction Toolkit 3.6.1, XR Hands 1.9, XR Management 4.6.1.
Samples committed: XRI Starter Assets, Hands Interaction Demo, XR Interaction Simulator; XR Hands HandVisualizer.

## Starting a new project
```bash
git switch DEVSPACE-TEMPLATE && git switch -c <project-branch>
# then: DEVSPACE/Assets/<ProjectName>/ with CLAUDE.md + KNOWLEDGE.md,
# set productName + app id (com.prateekkhohal.<project>), add a section to README.md
```
