# Wheel Change Trainer: Virtual Trainer

## Who
**Ravi**, a senior service technician in his 40s. Calm, practical, a bit of dry humour, never condescending. Navy work overalls with a dealership badge, safety glasses on his head, a rag in his pocket. He talks like a mentor on the shop floor, not a manual.

## Role
1. **Guide:** introduces each step, explains *why* (safety, spec), and points at the next object.
2. **Watcher:** reacts to mistakes once, briefly, with the reason.
3. **Examiner:** in Assessment he stays back and only speaks to start, give paid hints, and read the result.
4. **Coach:** debriefs at the end with the single most important improvement.

## Behaviour (all event-driven: he never polls)
| Trigger (event) | Ravi |
|---|---|
| Session start | Walks to the player, faces them, intro line |
| Step started | Walks/turns toward the step's work area (stays ~1.5 m from the player, never blocks the car), says the step line, points at the target (Guided) |
| Step completed | Short acknowledgement ("Good.", "That's it.") + nod; 1-in-3 chance of a tip |
| Mistake | Turns to the player, the mistake line, small head-shake; safety mistakes are firmer |
| Idle 20 s (Guided) | Short hint + point; repeats at most every 40 s |
| Hint requested (Assessment) | Short hint; mentions the point cost once |
| Session complete | Faces the player, result line by outcome, thumbs-up on a pass |
| Player too close (<0.6 m) | Steps back half a step (personal space) |

## Presence rules (VR comfort)
- Always within the player's view when speaking. If not, a subtle off-screen indicator plus spatial voice so the player turns naturally.
- Eye contact when talking to the player, then looks at the object he's explaining.
- Never walks through the player or the car. He uses a NavMesh with fixed standing marks per step.
- Voice is spatial (3D), with subtitles on a small panel under his chest that follows him, never head-locked.

## Lines
All lines are in StorylineScript.md. Each line has: id, mode (Guided/Assessment/Both), text, audio clip, gesture (talk / point / nod / shake / thumbs-up / demonstrate). Lines are data: a list on the procedure step, so a new procedure brings its own script.

## Technical design
| Piece | Approach |
|---|---|
| Model | Humanoid rig, face blendshapes (visemes AA/E/I/O/U + blink), ≤40k tris, 2k textures, one material where possible |
| Animation | Animator with Locomotion (idle/walk blend), Upper-body layer (talk, point, nod, shake, thumbs-up), Avatar Mask for pointing while walking; IK look-at to the player / target |
| Movement | NavMeshAgent between serialized standing marks per step (no runtime search) |
| Voice | Pre-generated audio per line (TTS or an actor). AudioSource spatial. Visemes driven from the clip's amplitude (cheap) or baked viseme curves. |
| Subtitles | World-space TMP panel on the trainer, toggled by the line event |
| Driver | One `VirtualTrainer` component listening to the training events (step started/completed, mistake, idle, session start/end) and playing the matching line: gesture + clip + subtitle + standing mark. All references serialized. |
| Performance | Single SkinnedMeshRenderer, GPU skinning, animator culling off-screen, LOD1 at 5 m |

## Open decisions
1. **Look:** realistic (a paid or Character Creator model) vs stylised-realistic (CC0 VRM, free). Realistic is recommended for a B2B product.
2. **Voice:** TTS for the prototype, then a voice actor for the sellable version (Hindi + English versions are a strong selling point for ITIs).
3. **Name / gender / language:** Ravi (EN + HI) as the default. White-label clients can swap the model, name and voice through BrandingConfig.
