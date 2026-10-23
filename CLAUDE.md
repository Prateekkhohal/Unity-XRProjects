# DEVSPACE-TEMPLATE

Unity 6000.3.9f1 URP, vendor-neutral OpenXR template. Unity project = `DEVSPACE/` (same on every branch); open it in Unity Hub.
Project branches are cut from this branch and replace this file with their own.

- No Meta packages/features (OpenXR + Khronos profiles only).
- No AI attribution in commits/PRs/files.
- Template code: `Assets/PKTemplate/` (no namespaces). Plugins as UPM packages; source-only plugins go in `Assets/ThirdParty/` (create only when needed).
- Runtime code: no runtime creation, no runtime reference assignment, no Find calls — serialize everything.
- No editor setup scripts; set things up live via `unity command eval` against the open Editor.
- Close Unity before switching branches.
