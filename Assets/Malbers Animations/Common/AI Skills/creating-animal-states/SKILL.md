---
name: creating-animal-states
description: Use when creating a new State for a Malbers Animal Controller (AC) character in Unity — a custom `State` ScriptableObject subclass such as Dash, Hover, Crawl, Vault, Wall Cling, Pole Climb, a new ladder or climb — from animation clips the user provides, from one looping clip up to enter / loop / exit sets with variants and IK. Also when asked which animations a state needs, or when tuning a built-in state (Idle, Locomotion, Fall, Jump, JumpBasic, Swim, UnderWater, Fly, Glide, Climb, LedgeGrab, Ladder, Slide, WallRun, WallRunVertical, RailGrind, Zipline, Death, RagdollDeath) through its General / Tags / Limits / Speeds tabs, Sleep From State / Mode / Stance, Queue From, Reset From, cooldowns or the `AnimalModifier`. Also for symptoms: a state never activates, activates but never exits, stays "[Pending]", logs "The Current Animation State does not have any animation Tag", is missing from the MAnimal States `+` menu, or its animation never plays.
---

# Creating and Tuning Animal Controller States

## Overview

An AC **State** is a `ScriptableObject` subclass (`MalbersAnimations.Controller.State`) that owns one mutually exclusive behaviour of the character (Idle, Fall, Fly, Dash...). `MAnimal` keeps a list of state assets. Every frame the active state moves the character; when it allows exit, the list is walked top to bottom and the first state whose checks pass takes over. The Animator follows through two parameters: `State` (int = StateID) and the `StateOn` trigger.

**Core principle: one name in three places.** The `StateID` asset name, the Animator **Tag** on the state's animations, and `StateIDName` in code must be the same string. If they disagree, the state activates but hangs in `[Pending]` and never exits.

## Animations First

**No clips, no State.** A State becomes active only when the Animator plays an animation tagged with its name, so every State needs at least one clip, and **the user provides the clips** (new files, or clips already in the project that the user names). Never create, generate or guess animations, and never fill a missing role with another clip unless the user asked for a placeholder; then list it as a placeholder in the design sheet and the report. If the clips are missing, deliver the design sheet and the clip list, then stop.

The clips decide how complex the State is. Start at the lowest tier they allow:

| Tier | Clips from the user | Shipped example |
|---|---|---|
| 1. Single loop | 1 looping clip | `Wall Run` |
| 2. One-shot | 1 non-looping clip (usually root motion) | `Ledge Grab` |
| 3. Blend tree | Idle + directions, 2–9 loops | `Slide`, `Swim` |
| 4. Enter → Loop → Exit | A loop or tree plus enter / exit one-shots | `Glide`, `ZipLine`, `Fall` |
| 5. Variants by status | Several enters and exits (about 24 clips) | `Free Climb` |
| 6. Authored steps + IK | Tier 5 with clips made for fixed distances, plus IK targets | `Ladder` |

Clip checklist per tier, the shipped layouts, and the questions to ask about each clip: [reference/animation-sets.md](reference/animation-sets.md).

## When to Use

- "Add a Dash / Hover / Crawl / Vault state to the horse / human / dragon", "which animations do I need for a pole-climb state?"
- "Make the character fall sooner / jump higher / never swim while attacking" (tuning a built-in state)
- A state activates (log says `Activated`) but nothing plays, never exits, or the animal is stuck

**Not this skill:**

| You want | Use |
|---|---|
| One-shot action on top of a state (attack, eat, hit reaction, emote) | **Mode** — `malbers-ac-modes` |
| Posture that swaps speeds/animations inside a state (crouch, sneak, aim) | **Stance** — `malbers-ac-modes` |
| How MAnimal moves, the Animator parameter contract, choosing State vs Mode vs Stance | `malbers-ac-core` |
| Building the character, Animator controller or prefab from scratch | `malbers-ac-character-setup` |
| Health reaching zero should trigger Death | `malbers-ac-damage-stats` |
| AI brain states (MAnimalBrain) — a different system with the same word | `malbers-ac-ai` |

Built-in states, what each does, and which one to copy: [reference/built-in-states.md](reference/built-in-states.md).

## Workflow A — Tune a built-in state

1. Select the character ▸ MAnimal ▸ **States** tab. Select the row; its inspector opens below the list with the tabs **General | Tags | Limits | Speeds | <ID name>**.
2. The state asset is shared: every character that lists the same asset gets your change. Duplicate the asset first if only one character should change, then drag the copy onto the list (or replace the row's object field).
3. Pick the tab (full field list in [reference/state-api.md](reference/state-api.md#inspector-fields)):
   - **General**: `Enter Input` / `Exit Input`, `Exit On Main`, `Enter Cooldown`, `Exit Cooldown`, `Try Loop`, `Duration`, `Can Transition To Itself`, `Allow Exit From Anim`, `Override Capsule`, `Can Strafe`.
   - **Tags**: `Enter Tag`, `Exit Tag`, the core-tag modifier `Tag [<ID>]` (root motion, gravity, grounded, ignore lower states...), messages, and `Tag Modifiers` per extra animation tag.
   - **Limits**: `Sleep From State`, `Queue From`, `Reset From`, `Sleep From Mode`, `No Modes`, `Sleep From Stance`. Every list has an Include/Exclude toggle.
   - **Speeds**: Speed Sets owned by this state (otherwise sets on the MAnimal that list this StateID are used).
   - **<ID name>**: the state's own parameters (e.g. Fall ▸ `Fall Min Distance`, Jump ▸ `Jumps`, Swim ▸ `Water Layer`).
4. Priority: the **Priority** column on the list. Dragging a row rewrites the numbers (top = highest). See the rules below before typing numbers by hand.
5. With Unity Editor access (e.g. an MCP for Unity server), read the live values on the prefab instead of guessing, and change them through `SerializedObject` or the inspector, never by hand-editing YAML.

## Workflow B — Create a custom state

**Do not write code before steps 0–1.** Most broken custom states come from a guess about the animations, the exit path or the priority.

0. **Discover** (with Editor access). Read what exists instead of asking for it: the character's MAnimal States list (names, order, priorities), its input names, the Animator controller (`StateAnimatorSetup.Report(controller)` from [templates/Editor/StateAnimatorSetup.cs.txt](templates/Editor/StateAnimatorSetup.cs.txt)), the clips the user pointed at (`StateAnimatorSetup.ListClips(folder)`), and whether a StateID with that name already exists. Read only — no scene loads, no Play Mode.
1. **Interview, then confirm a design sheet.** Ask the questions from [reference/intake-questions.md](reference/intake-questions.md) that discovery did not answer, in **one grouped message**: is it really a State (vs Mode/Stance), name, **animations by role** (enter / loop / exit / variants, root motion or in place, looping, distance each was authored for) and the **tier** they add up to, activation, behaviour while active, **exit paths**, priority, player/AI. No clips from the user → stop here with the clip list. Use the listed default for anything the user leaves to you. Then fill in the **State Design Sheet** (end of that file) and get a yes before building. Prompt examples users may send: [EXAMPLE-PROMPTS.md](EXAMPLE-PROMPTS.md).
2. **Classify it.** How does it activate?
   - *Automatic*: world condition (raycast, water, slope). Override `TryActivate()`.
   - *Input*: player button. Set `Input = "Dash"` in `Reset()` (inspector label `Enter Input`); the base `TryActivate()` returns `InputValue && CanBeActivated`.
   - *Programmatic*: other code or a UnityEvent calls `animal.State_Activate(ID)`. Leave `TryActivate()` returning false.
3. **StateID asset.** `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ State`, name it exactly `<StateIDName>`, keep it beside the others in `Assets/Malbers Animations/Common/Scriptable Assets/IDs/StatesID/`. On creation `Reset()` assigns the lowest positive integer not used by any StateID asset in the project. Shipped IDs: 0–15 in that folder, plus ZipLine 16 and RailGrind 17 under `Animal Controller/0 - Addons/`. Starting custom IDs at 20 keeps clear of future built-ins; check the `ID` field before wiring the Animator.
   - Shortcut: `Tools ▸ Malbers Animations ▸ Create ▸ Custom State` creates the StateID and a starter script in one click. The starter has no `Reset()`, so its `General` modifier applies nothing until you add one (step 4) or set flags on the Tags tab.
4. **Script** from [templates/Dash.cs.txt](templates/Dash.cs.txt). Required pieces:
   - `public override string StateIDName => "<Name>";` (the only abstract member).
   - `[AddTypeMenu("Custom/<Name>")]` — the path shown in the `+` menu; without it the class name is shown.
   - `base.Activate()` inside any `Activate()` override. Never assign `animal.ActiveState` yourself.
   - Exit logic in `TryExitState()` ending in `AllowExit()`. Without an exit path the state never yields.
   - `internal override void Reset()` calling `base.Reset()` (finds the StateID by `StateIDName`) and setting `General.modify = (modifier)(-1)` plus the flags.
   - Map the design sheet onto the script: activation → `TryActivate()` / `Input`; movement → `General` flags + `OnStateMove`; every exit reason → one `TryExitState()` branch (and one `StateExitStatus` value if it has its own animation); cooldowns and Limits → `Reset()` defaults.
5. **Put the file inside the `MalbersAnimations` assembly**: any folder under `Assets/Malbers Animations/Common/Scripts/` except `Common/Scripts/Editor/` (that is `MalbersAnimations.Editor`). `Reset()`, `SetSpeed()`, `CanExit`'s setter, `MovementAxisMult` and several `animal.*` helpers are `internal`, so only a script in that assembly can override or call them. A state in your own asmdef or `Assembly-CSharp` is listed in the MAnimal `+` menu (the menu scans every assembly) and works if it avoids those members, but it gets no editor defaults from `Reset()`: set the `ID` and the Tags tab flags by hand.
6. **Compile.** Let Unity recompile and read the Console; with Editor access, confirm the type exists.
7. **Animator** (base layer, layer 0 — the only layer AC reads tags from). Pick the layout for the tier from [reference/animator-recipe.md](reference/animator-recipe.md) (loop only, one-shot, blend trees, enter/loop/exit, entry and exit variants):
   - Sub-state machine named after the state.
   - **Any State → sub-state machine**: conditions `StateOn` (trigger) **and** `State Equals <ID>`; no exit time, duration 0.2, interruption source **Destination**, Can Transition To Self on (the values AC's own builders use).
   - Tag every animation state inside with `<StateIDName>`, or with your `Enter Tag` / `Exit Tag` / a `Tag Modifiers` entry.
   - Leaving needs no transition: the next state's `StateOn` + Any State entry takes over. One-shots get an `AllowExitBehaviour` on their last clip (or `Duration`, or a code exit).
   - With Editor access, build it with `StateAnimatorSetup.Build(controller, id, loop, enter, exit, exitStatus)` (copy the template into an Editor folder first), add tiers 3–5 with `SetLoopBlendTree1D/2D`, `AddEntryVariant` and `AddExitVariant`, then re-run `Report()` to check. Never hand-edit `.controller` YAML.
   - Parameter contract (`StateEnterStatus`, `StateExitStatus`, `StateFloat`, `StateTime`, `LastState`, `StateProfile`): [reference/state-lifecycle.md](reference/state-lifecycle.md#3-animator--state-handshake).
8. **Add it to the animal.** MAnimal ▸ States ▸ `+` ▸ `Custom/<Name>`. The editor creates `<AnimalName> <ClassName>.asset` next to the animal's first state asset, inserts it at the **top** with Priority = list size, and calls `SetSpeedSets()`. Drag it to its priority slot. The menu hides classes already on the list; an existing asset can be dropped on `> Drag created states here <`. Then the input (if any) on the character's input component, and a Speed Set if the state moves by code.
9. **Report back** against the design sheet: what was built, file paths, the StateID number, which clip fills each role (and any placeholder), anything left for the user. Then **Verify** (below).

## Callback Cheat Sheet (in call order)

| When | Override | Use it for |
|---|---|---|
| MAnimal Awake, once (after cloning) | `AwakeState()` (call base) | Rarely: extra hashes |
| Every time MAnimal is enabled | `InitializeState()` | Cache `animal.State_Get<Swim>()`, components, scene refs |
| Every frame, for inactive states | `TryActivate()` | Return true to take over. Pure check, no side effects |
| Taking over | `Activate()` (call base) | Capture direction/velocity. Animation has **not** started |
| First frame of the core-tagged animation | `EnterCoreAnimation()` | Pose-dependent setup: inertia, IK, pivots |
| First entry of a `Tag Modifiers` animation | `EnterTagAnimation()` | Multi-animation states (JumpStart → Jump → JumpEnd) |
| Every frame while active | `InputAxisUpdate()` / `OnStatePreMove(dt)` | Remap input (Slide steers along the slope) |
| Every frame while active | `OnStateMove(dt)` | `animal.AdditivePosition += ...`; guard with `if (InCoreAnimation)` |
| Every frame while active and `CanExit` | `TryExitState(dt)` | `AllowExit()`, `AllowExit(nextID, exitStatus)` |
| Leaving | `ResetStateValues()` | Zero your own fields only |
| Leaving | `RestoreAnimalOnExit()` | Undo what you set on `animal` (`UseCameraInput`, colliders) |
| After the next state became active | `PostExitState()` | Late cleanup |
| Editor only | `Reset()`, `SetSpeedSets()`, `StateGizmos()` | Defaults, default Speed Set, gizmos |

All signatures: [reference/state-api.md](reference/state-api.md).

## Where Things Are

| What | Where |
|---|---|
| Built-in state scripts | `Assets/Malbers Animations/Common/Scripts/Animal Controller/States/` |
| StateID assets | `Assets/Malbers Animations/Common/Scriptable Assets/IDs/StatesID/` (+ ZipLine/RailGrind in `Animal Controller/0 - Addons/`) |
| `StateEnum` constants | `Common/Scripts/Core/Hash.cs` (`StateEnum.Fall`...; 0–12 and `WallRunVertical` 15) |
| Animator behaviours (`AllowExitBehaviour`, `StateExitBehaviour`, `SetStateStatusBehaviour`) | `Common/Scripts/Animal Controller/Behaviours/` |
| New StateID | `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ State` |
| New state script + ID | `Tools ▸ Malbers Animations ▸ Create ▸ Custom State` |
| Clips needed per tier, shipped layouts, clip list for an animator | [reference/animation-sets.md](reference/animation-sets.md) |
| Intake questions + State Design Sheet | [reference/intake-questions.md](reference/intake-questions.md) |
| Animator layouts, transition settings, build steps | [reference/animator-recipe.md](reference/animator-recipe.md) |
| Controller report / clip list / sub-state machine, blend tree and variant builder | [templates/Editor/StateAnimatorSetup.cs.txt](templates/Editor/StateAnimatorSetup.cs.txt) (copy into an Editor folder) |
| Example state assets | `Animal Controller/Human/States/`, `Animal Controller/Wolf Lite/States/` |
| Scene View handles for a state's rays and pivots | `Edit Handles` toggle in the state inspector (`HasHandles` / `StateHandles()`) |
| Per-state UnityEvents | MAnimal ▸ Events ▸ State ▸ `On Enter Exit States` |
| Enter / Exit Conditions (`Conditions2`) | Serialized on the state asset; condition types in `malbers-ac-events-scriptables` |

## Rules the Code Enforces

- **`AllowExit()` does nothing until `CanExit` is true.** `CanExit` turns on only when the state is not `IsPending`, the base layer is not in a transition, `Exit Cooldown` has elapsed and, with `Exit On Main` (default on), the core-tagged animation is playing. Wrong tag ⇒ `CanExit` never ⇒ stuck.
- **List order decides who wins; the Priority number decides who is blocked.** When the active state can exit, `MAnimal` walks the list top to bottom and activates the first state that passes. `Ignore Lower States` compares Priority numbers. Dragging rows keeps both in sync; typing numbers by hand does not reorder the list.
- **The bottom row is the start state** unless `Override Start State` is set.
- **Priority 0 warns at Awake:** `State [<name>] has priority [0]. Please set a proper priority value`.
- **`Ignore Lower States` stops every lower state from even trying.** Most airborne/special states set it. If your state must fall off a ledge, exit with `AllowExit(StateEnum.Fall)`.
- **`Persistent` blocks every other state, higher ones included**, until `AllowExit()` clears it. Death uses it.
- **A pending state can be interrupted only by a higher-priority state.**
- **`General.modify` is a bit mask.** Flags whose bit is off are not touched. With `(modifier)(-1)` every flag is written, so unset booleans are written as **false**; that is how Idle/Locomotion clear `LockInput` / `LockMovement` left by a previous state.
- **State assets are cloned at runtime** (`Clone States`, on by default; the runtime copy is named `<asset> (Runtime)`). Never keep a reference to the asset from another script; use `animal.State_Get<T>()` / `State_Get(ID)`. Editing the asset in Play Mode does not affect the running clone.
- **Active and Priority live on the MAnimal**, per character (the list's toggle and Priority column), overriding the asset's values.
- **One state per StateID per character.** To swap variants (Glide with wings vs umbrella) call `animal.State_Replace(newStateAsset)`; see the demo `Animal Controller/1 - Demos/-- 01 Main Demos --/9 - Replace States At Runtime`.
- **`State_Activate(ID)` checks `CanBeActivated`, not `TryActivate()` or Enter Conditions.** `State_Force(ID)` (and the inspector `Test` button) skips the gate, the Queue and the one-activation-per-frame rule, but still goes through Pending: the forced state needs its tagged animation like any other.
- **Same input for enter and exit** is allowed (`Exit Input` == `Enter Input` toggles). Turn on `Reset Input On Failed` for toggle states or the input stays true after a failed activation.
- **Use `Debugging("...")`, not `Debug.Log`**: it respects the debug toggles and is compiled out of builds.
- **`Tag Modifiers` fire once per activation** (`Entered` flag). A tag animation that loops re-enters only after the state re-activates.
- `MAnimal` knows nothing about your class. Do not add fields to `MAnimal`; keep data on the state and read `animal.*`.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| `[Pending]` forever, previous animation keeps playing | No animation for the state in the controller, Animator tag ≠ StateID name, or Any State transition missing `StateOn` + `State Equals` | Get the clip from the user; tag the animation; fix the transition |
| `The Current Animation State does not have any animation Tag` | Untagged animation state in the base layer | Tag it with the StateID name or a Tag Modifier tag |
| Custom class missing from the `+` menu | Compile error, class abstract, script in an Editor-only assembly, or the class is already on the list | Fix the Console errors; move out of `Editor/` |
| `Reset()`: no suitable method found to override, or inaccessible due to its protection level | Script outside the `MalbersAnimations` assembly (the member is `internal`) | Move under `Common/Scripts/` (not `Editor/`) |
| Debug log: `Failed [X] There's no active State [First Creation]` | Activating from `Awake`/`InitializeState` | Activate from Start or later |
| Never activates by input | `Enter Input` name ≠ input name on the input component; `LockInput` on; sleeping by Limits | Match names; check the runtime row label (`[Sleep by State]`...) |
| Activates once, never again | `Reset From` list not satisfied (`[On Hold Reset]`) or `Enter Cooldown` | Limits / General tab |
| Plays, never exits | No `AllowExit()` path, or `Exit On Main` with a wrong tag | Add exit branch; verify tag |
| Exit animation is cut off by Idle/Locomotion | `AllowExit()` called before the exit clip played | Write `SetExitStatus(n)` while still active and let `AllowExitBehaviour` on the exit clip allow the exit |
| One-shot freezes on its last frame | No exit path for a non-looping clip | `AllowExitBehaviour` on the clip, `Duration`, or a time branch in `TryExitState()` |
| Loop clip plays once then holds | `Loop Time` off in the clip import settings | Turn on Loop Time (+ Loop Pose) |
| Per-origin entry (`LastState`) never plays | The generic Any State transition is above it | Use entry transitions inside the sub-state machine, or order Any State transitions most specific first |
| Floats after exit | Gravity/Free Movement set by your General flags and the next state does not reset them | Use `modify = -1` on the next state or restore in `RestoreAnimalOnExit()` |
| Moves 2× or 0× | `transform.position` instead of `animal.AdditivePosition`, or no `deltaTime` | Additive position × `deltaTime` × `ScaleFactor` |
| Moves at the previous speed | No Speed Set lists this StateID | `SetSpeedSets()` or add the ID to a set on the MAnimal ▸ Speeds tab |
| Crouch/aim stance refused inside one state | That state's `Allowed Stances` list doesn't include it (the Default Stance is always allowed), or the Stance's own `States` list excludes the state | Add the Stance to `Allowed Stances` or clear the list; check the Stance debug log |
| A Mode never plays inside one state | The state's `Disable Modes` list matches it, `No Modes` is on, or the Mode is in `Sleep From Mode` | Edit the state's Limits tab (`malbers-ac-modes` for Mode-side limits) |

## Verification

1. MAnimal ▸ States tab: turn on the debug icon beside `Clone States` (or Debug tab ▸ ` States`). Keep the state's own debug icon (General tab, beside `ID`) on.
2. Play. Console lines are prefixed `[<Animal>] → [<StateClass>] →`. Expected sequence: `Activated` → `[<asset>] Entering Core Animation` → your `[Allow Exit] ...` message. Activation-gate failures print `[<Animal>] → Failed [<asset>] ...` in orange with the reason (cooldown, sleep, `Ignore Lower States: ON`, `[On Hold by Reset]`, pending).
3. The list row shows `[Pending]` then `[Active]` (`[Pers]` when persistent). Other rows show `[Sleep by State]`, `[Sleep by Mode]`, `[Sleep by Stance]`, `[Queued]`, `[Active Queue]`, `[On Hold Reset]`.
4. Selected state's General tab in Play Mode shows live toggles: `Can Exit`, `Pending`, `In Core Animation`, `Ignore Lower States`, `Is Persistent`, `On Hold by Reset`, `Enter Input Value`...
5. The green `Test` button on a row force-activates that state (bypasses `TryActivate`).
6. Test every exit branch (time, obstacle, falling) at least once. `Pause On Activate` (last field of the ID tab) pauses the editor the frame the state activates.

Do not enter Play Mode or change scenes on the user's behalf without asking; compile checks are always fine.
