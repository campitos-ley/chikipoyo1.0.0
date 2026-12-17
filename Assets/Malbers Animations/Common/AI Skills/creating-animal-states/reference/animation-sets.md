# Animation Sets — the clips a State needs, from basic to complex

## The rule

**No clips, no State.** A State is only *active* once the Animator plays an animation state tagged with the StateID name; until then it sits in `[Pending]`. So every State needs at least one animation clip, and **the user provides the clips**.

- The agent never creates, generates, downloads or guesses animations, and never substitutes another clip silently.
- "Provided" means either new files the user points at (FBX / `.anim` / folder), or clips already in the project that the **user names** ("reuse the Fall loop").
- If the user has no clips yet: stop after the design sheet and hand over the [clip list](#clip-list-to-send-to-an-animator) for the tier they need. Build the script/StateID only if the user asks for that.
- Placeholder clips (reusing Idle / Locomotion to test logic) are used **only when the user asks for them**, and the design sheet and the final report must say which clips are placeholders.

## Pick the tier

Start from the simplest tier the clips allow. A State can move up a tier later by adding clips; nothing in the script has to be rewritten for tiers 1–4.

| Tier | Clips the user must provide | Typical States | Shipped example to open |
|---|---|---|---|
| 1. Single loop | 1 looping clip | Hover idle, Captured, Stunned, Hang, Sit-as-state | `Wall Run` (one loop per side) |
| 2. One-shot | 1 non-looping clip, usually root motion | Vault, Roll, Kick-off, Mantle | `Ledge Grab` (one clip per ledge height) |
| 3. Blend tree | Idle + directions (2 to 9 looping clips) | Crawl, Balance beam, Carry, Wade | `Slide` (3 clips, 1D), `Swim` (9 clips, 2D) |
| 4. Enter → Loop → Exit | Tier 1 or 3 plus an enter and/or exit one-shot | Hover with take-off, Dive, Zipline | `Glide`, `ZipLine`, `Fall` |
| 5. Variants by status | Several enters and several exits around a loop or tree | Wall cling with jump-off, Rope swing | `Free Climb` |
| 6. Authored steps + IK | Tier 5 plus clips authored to fixed world distances, and IK targets | Ladder, Monkey bars, Pole climb | `Ladder` |

The shipped examples are sub-state machines on the base layer of the Human controller (`Assets/Malbers Animations/Animal Controller/Super Item/AC Human v6.controller`; `ZipLine` is in `Animal Controller/0 - Addons/Zipline/AC Human - Zipline.controller`). Open them, or run `StateAnimatorSetup.Report(controller)`, before designing a State of the same tier.

## What each tier needs

### Tier 1 — Single loop

| | |
|---|---|
| Clips | 1 loop (`Loop Time` on). In place, or root motion if the clip itself moves the character |
| Animator | One animation state, tag = StateID name |
| Script | Activation + one exit (input released, time, condition lost). `templates/Dash.cs.txt` covers it |
| Variants | A second loop picked on entry by `StateEnterStatus` (shipped `Wall Run`: default = left wall, `StateEnterStatus == 1` = right wall), or at random (shipped `Death`: entry transitions on the `Random` parameter) |

### Tier 2 — One-shot

| | |
|---|---|
| Clips | 1 non-looping clip. Root motion clips carry the character over the obstacle; in-place clips need the script to move it |
| Animator | One animation state + `AllowExitBehaviour` (the animation decides when the State may leave), or the State's `Duration` |
| Script | Activation only; no `TryExitState()` needed when the behaviour allows the exit |
| Variants | One clip per size/height picked by `StateEnterStatus` (shipped `Ledge Grab`: default clip, `== 1` → 1 m step, `== 2` → 3 m climb) |

Root-motion one-shots must match the world: a vault clip authored for a 1 m wall fits only 1 m walls. Ask the height/distance each clip was authored for and make the activation check (`TryActivate()`) accept only that range, or ask for one clip per range.

### Tier 3 — Blend tree

| | |
|---|---|
| Clips | Minimum: idle + forward. Better: + left / right. Full: idle + 8 directions (shipped `Swim`, `Free Climb`: 9 clips on `Horizontal` × `Vertical`). All looping, same length family, same root-motion choice |
| Animator | One animation state holding a blend tree on `Vertical` / `Horizontal` (and `UpDown` for 3D movement). A continuous value (height, distance, charge) blends on `StateFloat` (shipped `Fall`: `Vertical` × `StateFloat`) |
| Script | Usually none beyond the General flags: the Speed Set moves the character and the tree follows the input parameters |

### Tier 4 — Enter → Loop → Exit

| | |
|---|---|
| Clips | Enter one-shot and/or Exit one-shot around a tier 1 loop or tier 3 tree |
| Animator | `Enter` → `Loop` by exit time (shipped `Glide`: `Glide_Enter` → tree at 0.9; `ZipLine`: `Zipline Enter` → tree on `StateFloat` at 0.9). `Loop` → `Exit` on `StateExitStatus`, with `AllowExitBehaviour` on `Exit` |
| Script | Code writes `SetExitStatus(n)` while still active; the exit clip allows the exit near its end |
| Variants | A different enter depending on where the character came from: **entry transitions inside the sub-state machine** on `LastState` (shipped `Fall`: `LastState == 1` and `Vertical < 1` → `Fall From Edge`, `LastState == 15` → `Fall from WallRun`, default → the Fall tree). Whole alternative animation sets: entry transitions on `StateProfile` (shipped `Glide`: 0 glider, 1 wings, 2 umbrella) |

### Tier 5 — Variants by status (shipped `Free Climb`, about 24 clips)

| Part | Shipped layout | Tag |
|---|---|---|
| Enters (3) | `Climb From Ground` (entry: `LastState < 2`), `Climb From Air` (entry: `Grounded` false), `Climb From Water` (Any State with `LastState == 4`); each → `Climb` by exit time | `ClimbStart` |
| Loop | `Climb`: 2D tree, 9 clips on `Horizontal` × `Vertical` | `Climb` (the StateID name) |
| Exit 1 — over the ledge | `Climb Edge`, `StateExitStatus == 1` | `ClimbEdge` |
| Exit 2 — let go | `Climb Drop`, `StateExitStatus == 2`, 5-clip tree on `DeltaAngle` | `ClimbExit` |
| Exit 3 — step down to the ground | `Climb Down`, `StateExitStatus == 3`, 5 clips by angle | `ClimbExit` |
| Exit 4 — walk off onto a slope | `Climb Slope Exit`, `StateExitStatus == 4` | `ClimbSlope` |

What makes this tier harder than tier 4:

- Each extra tag (`ClimbStart`, `ClimbEdge`, `ClimbExit`, `ClimbSlope`) is a row in the State's **Tag Modifiers** (Tags tab) with its own `AnimalModifier`. On the shipped asset (`Animal Controller/Human/States/Human Free Climb v2.asset`) the enter and exit clips are root motion, and `ClimbStart`, `ClimbEdge` and `ClimbSlope` are also `Persistent` so nothing interrupts them, while the loop is aligned to the wall by code (`Custom Rot`). Ask the user, per clip, whether it is root motion.
- Every exit clip carries an `AllowExitBehaviour`, and the State asset has `Allow Exit From Anim` on, so only the animation can release the State.
- The script chooses the exit: one `StateExitStatus` constant per reason (`ClimbLedge` 1, `ClimbOff` 2, `ClimbDown` 3, `ClimbExitSlope` 4 in `Climb.cs`).

### Tier 6 — Authored steps + IK (shipped `Ladder`, 10 clips)

| Part | Shipped layout | Tag |
|---|---|---|
| Enters (2) | Entry transitions on `StateEnterStatus`: `1` → `Ladder Bottom Enter`, `2` → `Ladder Top Enter`; default (middle, `3`) → idle | `LadderEnter`, `LadderStartTop` |
| Idles (2) | `Ladder Idle Left`, `Ladder Idle Right` (which hand is up) | `Ladder` (the StateID name) |
| Moves (2) | `Ladder_Up`, `Ladder_Down`: one cycle each, started on `Vertical`, returning to the left or right idle by exit time (half cycle or full cycle) | `Ladder_Movement` |
| Exits (4) | `StateExitStatus == 2` → `Ladder_Exit_Up_L` / `_R`; `== 1` → `Ladder_Exit_Down_L` / `_R`, each with `AllowExitBehaviour` | `LadderExit` |

What makes this the hardest tier:

- **The clips are authored to the world.** One climb cycle covers a fixed number of rungs, so the rung spacing of the ladder object (`MLadder` ▸ `Step Distance`) and the clip must agree. Ask the user what distance each move clip covers.
- **Left/right phases.** A half cycle ends with the other hand up, so idles and exits exist per side and the transitions leave at the matching exit time.
- **IK.** Hands and feet are pinned to the rungs through IK goals the State moves (`IKGoalRightHand`...). Without IK the hands slide on any ladder the clip was not authored for.
- **Alignment.** The State places the character at the object's enter positions (`MLadder` bottom / top positions) before the enter clip plays.

If the user's clips cover only a loop ("climb up", "climb down"), build a tier 3 or 4 State first and say which parts of tier 6 are missing.

## Questions to ask about every clip

Ask per clip, or read them with `StateAnimatorSetup.ListClips(folder)` and ask the user to confirm:

| Question | Why |
|---|---|
| Role: enter / loop / move direction / exit (which reason) / variant | Decides the layout and the status values |
| Looping? | `Loop Time` (+ `Loop Pose`) must be on for loops, off for one-shots |
| Root motion or in place? | `RootMotion` flag on the core tag or on that clip's Tag Modifier |
| What distance / height / angle was it authored for? | Activation range, alignment, ladder step distance |
| Humanoid or Generic, and the same rig as the character? | Humanoid retargets; Generic needs the same skeleton |
| Which pose does it start and end in? | Enter must end in the loop's pose; exit must end near Idle/Locomotion or Fall |
| Mirrored versions (left/right) included, or mirror in the Animator? | Extra clips vs the animation state's `Mirror` toggle |

## Clip list to send to an animator

Fill in the rows for the chosen tier and give it to the user when clips are missing.

```text
State: <Name>            Character / rig: <prefab>, <Humanoid | Generic>
Tier: <1-6>

Clip                 Role          Loop  Root motion  Authored for            Notes
<Name>_Loop          loop          yes   no           -                       starts/ends in the same pose
<Name>_Enter         enter         no    yes          from Idle, 0.4 m rise   ends in the Loop pose
<Name>_Exit          exit (done)   no    yes          -                       ends in Idle pose
<Name>_ExitFall      exit (drop)   no    no           -                       ends in Fall pose
<Name>_Fwd / _Left / _Right / _Back   move  yes  no   -                       same length as Loop
```
