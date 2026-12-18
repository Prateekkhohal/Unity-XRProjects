# Wheel Change Trainer: Storyline Script

**Setting:** a dealership service bay. A customer's sedan has a punctured front-left tyre. The trainee is a new technician; **Ravi**, a senior technician (the virtual trainer, see VirtualTrainer.md), coaches them.
**Duration:** 8–12 min Guided, 5–8 min Assessment.
**Modes:** *Guided*: Ravi explains every step, highlights the next object, and shows a hint after 20 s idle. *Assessment*: Ravi only introduces the job and reads the result; no highlights; hints cost points.

Ravi's spoken lines are in **bold**. Subtitles mirror every line.

---

## Scene 0: Arrival (fade in)
- Player spawns at the bay entrance. Car on the bay floor, tool cart and spare to the right.
- Ravi walks up, faces the player.
- **"Morning! Customer's got a flat on the front left. Today you're changing it, the proper way, safe and to spec. I'll be right here."**
- Panel: job card (car, wheel position, torque spec 110 Nm, star pattern).
- Player presses **Start** (poke). Assessment: **"Assessment mode. I won't help unless you ask, and hints cost points. Ready when you are."**

## Scene 1: Make it safe
| # | Player action | Ravi (Guided) | On mistake |
|---|---|---|---|
| 1 | Switch on hazard lights (dashboard button) | **"First thing, always: hazards on so everyone knows the car's being worked on."** | — |
| 2 | Pull the handbrake | **"Handbrake on. A car that rolls off a jack is how people get hurt."** | Skipped and jack touched: **"Stop. Handbrake first."** (mistake: unsafe) |
| 3 | Place a wheel chock behind the diagonal rear wheel | **"Chock the rear wheel diagonally opposite, the back right."** | Wrong wheel: **"That's the same side. Diagonal, so it can't pivot."** |

## Scene 2: Inspect
| 4 | Point at / touch the damaged tyre (dwell 1 s) | **"Have a look at the tyre. See the nail? Always confirm the damage before you start."** | — |

## Scene 3: Tools
| 5 | Pick the **19 mm** socket on the lug wrench from the cart | **"Grab the 19 mm socket wrench. Check the size, there's a 17 next to it."** | 17 mm picked: **"That's 17. It'll round the nut. Try the 19."** (mistake: wrong tool) |

## Scene 4: Break the nuts loose (car still on the ground)
| 6 | Loosen all 5 nuts a quarter turn | **"Crack them loose while the wheel's on the ground, so it won't spin. Half a turn is plenty. Pull, don't push."** | Car already lifted: **"Wheel's in the air, it'll just spin. Lower it and crack them first."** (mistake: order) |
- Breakaway needs force: the nut gives with a **crack** sound + haptic.

## Scene 5: Lift
| 7 | Slide the floor jack under the **jack point** (marked pinch weld) | **"Jack goes under the jack point, here behind the front wheel. Never under the floor pan."** | Wrong spot: **"Not there, you'll dent the floor. Find the notch on the sill."** |
| 8 | Pump the handle until the tyre is ~3 cm off the ground | **"Close the release valve, then pump. Smooth strokes. Stop when the tyre clears the ground."** | Valve open: **"Nothing's happening? Check the release valve is closed."** |

## Scene 6: Remove
| 9 | Spin off all 5 nuts, keep them | **"Now take the nuts off. Keep them in the tray, you'll need every one."** | Nut dropped: **"Dropped one. Find it, you can't fit the wheel with four."** |
| 10 | Lift the wheel off with **both hands**, lay it flat | **"It's heavier than it looks. Two hands, lift with your legs, lay it flat so it can't roll."** | One hand: wheel won't move (Two Handed) + **"Both hands on that one."** |

## Scene 7: Fit the spare
| 11 | Fit the spare onto the studs | **"Line the holes up with the studs and push it home."** | — |
| 12 | Hand-start all 5 nuts | **"Start every nut by hand first. If it binds, back it off, don't force a cross-thread."** | Cross-thread (wrong angle): **"That's crossing. Back it off and try again."** |
| 13 | Snug them in a **star pattern** | **"Snug them in a star, not round in a circle, so the wheel seats flat."** | Wrong order: **"Star pattern. Skip one each time."** (mistake: pattern) |

## Scene 8: Lower and torque
| 14 | Open the release valve, lower fully, remove the jack | **"Open the valve slowly and let it down. Jack out once the weight's on the tyre."** | Torque attempted while lifted: **"Wheel will spin. Get it on the ground first."** |
| 15 | Torque to **110 Nm** with the torque wrench, star pattern, until it clicks | **"Torque wrench, 110. Pull smoothly until it clicks, then stop. Star pattern again."** | Over-torque (>140): **"You went past the click. That stretches the stud."** Wrong tool: **"Impact or breaker won't do. Torque wrench only for final."** |

## Scene 9: Finish
| 16 | Stow the jack, wrench, damaged wheel; remove the chock | **"Tools back where they live. A tidy bay is a safe bay."** | — |
- Results panel: time, score, mistakes by category, hints used.
- Pass (≥80, no safety mistakes): **"Clean job. That's exactly how I'd want it done on a customer's car."**
- Pass with notes: **"Good. Watch the [top mistake] next time."**
- Fail (safety mistake or <60): **"Let's go again. The [safety mistake] is the one thing we can't get wrong."**
- Buttons: **Retry**, **Switch mode**, **Exit**.

---

## Global behaviours
- **Idle 20 s (Guided):** Ravi repeats a shorter hint and points at the target.
- **Ask for help (Assessment):** a hint button costs points; Ravi gives the short hint.
- **Every mistake:** logged with step, category (safety / order / tool / technique) and time. Ravi reacts once (no nagging), with an error sound + haptic.
- **Step complete:** a soft confirmation sound, and the panel advances.
