---
name: malbers-ac-core
description: Use when working with the Malbers Animal Controller (AC) `MAnimal` component in Unity — understanding how a character moves (input axis, Speed Sets, root motion, AdditivePosition, gravity, ground alignment, slopes), choosing between a State, Mode, Stance or Speed Set, looking up IDs (StateID, ModeID, StanceID, MAction, StateEnum), checking the Animator parameter contract (State, StateOn, Mode, ModeStatus, Vertical, Grounded...), wiring input (MInputLink, MalbersInput, IInputSource), or scripting a character (State_Activate, State_Force, Mode_TryActivate, Mode_ForceActivate, Stance_Set, SpeedSet_Set_Active, Strafe, Sleep, Lock, LockInput, LockMovement, Teleport, Force_Add, OnStateChange, OnModeStart, OnGrounded). Also for symptoms: "character does not move", "wrong speed", "parameter does not exist", "input does nothing", "zone does not trigger", and as the routing hub to the other malbers-ac-* skills. Covers Zone2/Zone zones, MSpeed/MSpeedSet, pivots, respawners and the Tools ▸ Malbers Animations menu.
---

# Malbers Animal Controller — Core (hub)

## Overview

`MAnimal` (`MalbersAnimations.Controller`, menu `Malbers/Animal Controller/Animal Controller`) is a root-motion-aware character controller for any rig (horse, wolf, dragon, human). It lives on the character root **with** the `Animator`, the `Rigidbody` and the main `CapsuleCollider` (Awake warns when the Rigidbody or the main collider sits on another GameObject). It is split across partial files in `Assets/Malbers Animations/Common/Scripts/Animal Controller/`: `MAnimal.cs` (editor/gizmos), `MAnimalVariables.cs` (fields, properties, events, Animator parameter names), `MAnimalLogic.cs` (Awake/OnEnable, the per-frame pipeline) and `MAnimalCallBacks.cs` (the public scripting API).

Mental model, one line each:

| Concept | What it is | Where it lives | Exclusive? |
|---|---|---|---|
| **State** | The main locomotion "mode of being" (Idle, Locomotion, Jump, Fall, Swim, Fly, Climb, Death...) | `State` ScriptableObject assets in `MAnimal.states`, priority ordered | Exactly one active |
| **Mode** | An action played **on top of** a State (attack, action/emote, damage, dodge, block) with Abilities (Attack1 → ability 1, 2, 3...) | `Mode` entries in `MAnimal.modes` | One playing at a time |
| **Stance** | A posture/variant inside the same States (Default, Crouch, Sneak, Combat, Wounded) that swaps animations, speeds and capsule | `Stance` entries in `MAnimal.Stances` | One active |
| **Speed Set** | Named list of `MSpeed` (Walk/Trot/Run...) used by a set of States/Stances | `MAnimal.speedSets` (or on a State) | One current set, one current index |

Every one of them is identified by an **ID asset** (`StateID`, `ModeID`, `StanceID`, `MAction`) whose `int ID` is what goes to the Animator.

**MAnimal has no outward dependencies.** Every other system (AI, riding, Super Item, stats, IK, zones, reactions) references `MAnimal`; `MAnimal` never references them. Do not add fields for other systems to `MAnimal` — write a separate component that holds a `MAnimal` reference and subscribes to its events.

## Which skill do I need?

| Task | Skill |
|---|---|
| Understand MAnimal, pick State vs Mode vs Stance, IDs, Animator contract, input, scripting API | **this skill** |
| Build a new character from a model/template (rig, colliders, layers, Animator controller, camera, input, prefab variants) | `malbers-ac-character-setup` |
| Write a custom State script (Dash, Hover, Vault...) or debug one stuck `[Pending]` | `creating-animal-states` |
| Modes/Abilities, attacks, combos (`ComboManager`), Mode modifiers, Stances in depth, Speed Sets in depth | `malbers-ac-modes` |
| AI: `MAnimalAIControl`, NavMesh, targets, waypoints, `MAnimalBrain` tasks/decisions, player → AI conversion | `malbers-ac-ai` |
| Weapons/tools: `SuperItem`, `SuperItemManager`, Item Actions, holsters, ammo, projectiles | `malbers-ac-super-item` |
| `Stats`, `MDamageable`, `MAttackTrigger`, damage, death/respawn effects | `malbers-ac-damage-stats` |
| Riding: `MRider`, `Mount` | `malbers-ac-riding` |
| `MEvent`, Scriptable Variables, `Reaction2`, `Conditions2`, Interactor/Interactable, Pickables, Zones in depth | `malbers-ac-events-scriptables` |
| `IKManager`, IK sets/processors, `Aim`, look-at, weapon aim | `malbers-ac-ik-aim` |

## When NOT to use this skill alone

- Authoring a new State class → `creating-animal-states` (it has the template and the lifecycle).
- Anything about ability lists, Mode modifiers or combo timing → `malbers-ac-modes`.
- This skill tells you *how MAnimal is wired*; the sibling skills own their subsystems.

## Working in a customer project

1. **Inspect before editing.** If you have Unity Editor access (for example an MCP for Unity server), read the live `MAnimal` values: States list and priorities, Speed Sets, Stances, `Anim.runtimeAnimatorController` parameters, the input component. Ask the user for screenshots/values if you cannot reach the editor.
2. **Edit prefabs through Unity APIs** (`SerializedObject`, `PrefabUtility`), never by hand-editing `.prefab`/`.asset` YAML — States and Modes use `SerializeReference`/nested lists that break easily.
3. **Start from a template.** Copy the closest demo prefab rather than building from zero: `Assets/Malbers Animations/Animal Controller/Human/Steve Player.prefab`, `.../Wolf Lite/Wolf Lite.prefab`, `.../Empty Controller/Empty Controller.prefab`. `Tools ▸ Malbers Animations ▸ Create Test Scene (Steve)` / `(Wolf)` builds a ready test scene.
4. **Do not enter Play Mode or change scenes without asking** the user; compile checks are fine.

## Workflow: "the character should do X" → which feature?

1. Is X a way of moving that replaces the current locomotion (fly, swim, climb, slide, ragdoll)? → **State**. Built-ins cover most; custom → `creating-animal-states`.
2. Is X a one-shot or held animation over the current locomotion (attack, eat, roar, hit reaction, block)? → **Mode + Ability** (the Action mode `ModeID` 4 plays `MAction` abilities such as Eat = 4002).
3. Is X a posture that changes animations/speeds but keeps the same states (crouch, sneak, combat idle, wounded)? → **Stance**.
4. Is X only "faster/slower"? → **Speed Set** index (`SpeedSet_Set_Active`, `Speed_SetTopIndex`, sprint) or `MSpeed` values.
5. Is X triggered by walking into a volume? → **`Zone2`** (reaction zone: Enter / Activation / Exit / Failed reactions, conditions, optional Mode input; `GameObject ▸ Malbers Animations ▸ Create New Zone`). The typed `Zone` is legacy and has a migrator. See [reference/pipeline-speeds-zones.md](reference/pipeline-speeds-zones.md).
6. Is X "freeze the player for a cutscene"? → `Lock(true)`, `Sleep`, or `SetTimeline(true)` — cookbook recipe.

## Workflow: script against MAnimal

1. Get the reference: `GetComponentInParent<MAnimal>()` or a serialized field. Players are found by the **Malbers Tag `Player`** asset (`Common/Scriptable Assets/Tags/Player.asset`) on a `Tags` component — there is no static "main player". `MAnimal.Animals` (static list) holds every enabled animal.
2. Reference IDs as assets (`[SerializeField] StateID jump;`) from `Assets/Malbers Animations/Common/Scriptable Assets/IDs/`. Every `IDs` converts implicitly to `int`.
3. Call the API (full list with signatures: [reference/manimal-api.md](reference/manimal-api.md)). Ready recipes: [reference/scripting-cookbook.md](reference/scripting-cookbook.md). Compilable example: [templates/AnimalScriptingExample.cs.txt](templates/AnimalScriptingExample.cs.txt).
4. Subscribe to events in `OnEnable`, unsubscribe in `OnDisable` (list: [reference/events-inspector-debug.md](reference/events-inspector-debug.md)).

## Cheat sheet — most used API

| Want | Call |
|---|---|
| Activate a State if `CanBeActivated` | `animal.State_Activate(StateID)` / `State_Activate(int)` (no return; skips the state's Enter Conditions and `TryActivate`) · `State_TryActivate(int)` is only a **query** (Enter Conditions + `TryActivate` + `TryOverride`) and activates nothing |
| Simulate the state's input button | `animal.State_Activate_by_Input(StateID, true)` then `(..., false)` |
| Force a State (ignores enabled/conditions/Queue) | `animal.State_Force(StateID)` / `State_Force(int ID, int enterStatus)` — still Pending until its animation starts; `OnStateChange` fires then |
| Let the current State exit | `animal.State_AllowExit()` / `State_Allow_Exit(int nextState)` |
| Enable / disable a State | `State_Enable(StateID)` / `State_Disable(StateID)` |
| Play a Mode ability | `animal.Mode_TryActivate(int modeID, int ability = -99)` → bool (`-99` = random ability, `0` = nothing) |
| Force a Mode ability | `animal.Mode_ForceActivate(int modeID, int ability)` → bool |
| Combined id (Action Eat) | `animal.Mode_Activate(4002)` / `Mode_ForceActivate(4002)` |
| Stop / interrupt Mode | `Mode_Stop()` · `Mode_Interrupt()` |
| Stance | `Stance_Set(StanceID)` · `Stance_Toggle(StanceID)` · `Stance_Reset()` · `Stance_SetDefault(StanceID)` |
| Speed | `SpeedSet_Set_Active("Ground", 3)` · `SpeedUp()` · `SpeedDown()` · `Speed_Lock(bool)` · `Sprint = true` |
| Strafe | `animal.Strafe = true` (needs `CanStrafe`, an `Aim` component, and Stance/State `CanStrafe`) |
| Move from code | `SetInputAxis(Vector3)` (input-like, camera relative) · `Move(Vector3 worldDir)` (AI-like) · `StopMoving()` |
| Freeze | `Lock(bool)` (input+movement) · `LockInput` · `LockMovement` · `Sleep` · `SetTimeline(bool)` (kinematic only with `Kinematic Timeline` on) |
| Teleport | `Teleport(Vector3)` · `Teleport(Transform)` · `TeleportRot(Transform)` (in the air it also clears the fall distance, gravity and vertical momentum) |
| Push | `Force_Add(dir, force, accel, resetGravity)` · `Force_Remove()` |
| Query | `ActiveStateID`, `ActiveState`, `ActiveMode`, `IsPlayingMode`, `Stance`, `Grounded`, `CurrentSpeedIndex`, `CurrentSpeedSet`, `MovementDetected`, `HorizontalSpeed` |

## Built-in IDs (shipped assets)

| States (`IDs/StatesID`) | Modes (`IDs/ModeID`) | Stances (`IDs/StanceID`) |
|---|---|---|
| Idle 0, Locomotion 1, Jump 2, Fall 3, Swim 4, UnderWater 5, Fly 6, Climb 7, LedgeGrab 8, Slide 9, Death 10, Glide 11, WallRun 12, Ragdoll 13, Ladder 14, WallRunVertical 15 | Attack1 1, Attack2 2, Damage 3, Action 4, Dodge 5, Attack1Air 6, PickUp 7, Dash 8, Block 9, Knock Back 10, Magic Spells 12, Parry 13, Heavy Damage 30 | Default 0, Sneak 1, Combat 2, Wounded 3, Stand 4, Guard 5, Roll 6, Crouch 7, Smell 8, Balance 9, Against Wall Left 10, Against Wall Right 11 |

`MAction` ids (Action mode abilities) are in `IDs/Actions` — file name prefix is the id: `(2) Eat` → Mode 4, Ability 2 → Animator `Mode = 4002`. Add-on states: ZipLine 16, RailGrind 17. More: [reference/ids-input-animator.md](reference/ids-input-animator.md). Custom IDs: start at 20+ and keep them unique (`Find ID` button on the ID asset, or `Tools ▸ Malbers Animations ▸ Show All IDs`).

## Animator contract (short)

Parameter names are configurable in **Advanced ▸ Required/Optional Animator Parameters**; defaults below. Required ones are set every frame without checking; optional ones are skipped if the controller lacks them.

- **Required:** `Vertical` (float), `Horizontal` (float), `State` (int), `StateOn` (trigger), `LastState` (int), `StateEnterStatus` (int), `StateFloat` (float), `Mode` (int), `ModeStatus` (int), `ModeOn` (trigger), `Grounded` (bool), `Movement` (bool).
- **Optional:** `SpeedMultiplier`, `VerticalRaw`, `UpDown`, `DeltaUpDown`, `DeltaAngle`, `Sprint`, `StateProfile`, `StateExitStatus`, `StateTime`, `Stance`, `LastStance`, `ModePower`, `ModeLayer`, `Slope`, `Random`, `Strafe`, `Type`.
- `Mode` = `ModeID*1000 + AbilityIndex` (Attack1 ability 2 = 1002). `ModeStatus`: 0 Available, 1 Started/OneTime, -1 Loop, -2 Interrupted.
- Animation **Tags** = State ID asset name (e.g. `Locomotion`); Mode animations carry a `ModeBehaviour` StateMachineBehaviour.

Full table with types and who writes each: [reference/ids-input-animator.md](reference/ids-input-animator.md).

## Input (short)

States, Modes and Stances each have an `Input` string. On `OnEnable` MAnimal finds an `IInputSource` on the character (`MInputLink` for the Unity Input System, or legacy `MalbersInput`/`MInput`) and calls `ConnectInput(name, callback)`: **the input row name must equal the State/Mode/Stance `Input` field** (case sensitive, trimmed). Movement comes through `ICharacterMove.SetInputAxis`. `MInputLink` needs a `PlayerInput` in the scene: `GameObject ▸ Malbers Animations ▸ Add Player Input`; its rows must come from the Input Actions asset that Player Input uses, and each row has `Block Over UI` (on by default: mouse/touch presses over interactable UI are ignored). Details: [reference/ids-input-animator.md](reference/ids-input-animator.md).

## Rules the code enforces

- **State assets are cloned at runtime** (`CloneStates`, default ON; clones are renamed `...(Runtime)`). Edits to the State asset in Play Mode do not affect the running animal, and a cached asset reference is not the live state. Use `animal.State_Get(id)` / `State_Get<T>()`. Turning `Clone States` off logs a warning and makes every animal sharing those assets share runtime data.
- **Priority is the order of the States list** (top = highest). On enable, the animal starts in the **last** state of the list (normally Idle) unless `Override Start State` is set. `OnDisable` stores the current state into `OverrideStartState`, so a re-enabled animal resumes that state.
- **Only one State change per frame.** While `JustActivateState` is true, `State_Activate` is deferred and `CanBeActivated` fails with `Another state was just activated`.
- **`State_Activate` checks `CanBeActivated`** (enabled, not sleeping, priority vs `Ignore Lower States`, cooldowns, pending); `State_Force` skips all of it and the Queue, then runs the normal activation (previous state → `LastState` with its exit calls, forced state Pending until its animation plays).
- **No State is tried while the active one is Pending or cannot exit** — a state stuck `[Pending]` (its tagged animation never plays) blocks every automatic state change.
- **Custom State classes can live in any assembly** (the States `+` menu lists every `State` subclass), but `internal` MAnimal members are only reachable from the `MalbersAnimations` assembly — see `creating-animal-states`.
- **`ActiveState.IsPersistent` or an Ability with `Persistent`** blocks every automatic state change.
- **Sleep** = `LockInput` + `LockMovement` + movement reset; the animator runs pure root motion. Leaving Sleep resets all Animator floats and calls `ResetController()`.
- **`LockMovement` zeroes the axis; `LockInput` blocks buttons** (State/Mode inputs and `Zone_Activate`).
- **Required parameter missing** ⇒ Unity logs `Parameter 'X' does not exist.` every frame. Optional ones are silently ignored.
- **Strafe getter** is `CanStrafe && strafe && ActiveStance.CanStrafe && ActiveState.CanStrafe`; setting `Strafe = true` is ignored in the getter until all four agree. Awake warns `This character can strafe but there's no Aim component...`.
- **Never start a Mode from inside `OnModeStart`/`OnModeEnd`/`ModeStart`/`ModeEnd` listeners** — they fire inside the `ActiveMode` setter, which is not re-entrant. Defer one frame: `this.Delay_Action(() => animal.Mode_TryActivate(...))`.
- **`State_EnterEvent_AddListener` / `State_ExitEvent_AddListener`** (and the Stance versions) create the row for that ID in **Events ▸ State (Stance) ▸ On Enter Exit** when the MAnimal has none, so they work on any State/Stance the animal has. They do nothing when the animal does not have that State/Stance.
- **Inspector-wired UnityEvents are Runtime Only** — invoking them from edit-time code does nothing; test wiring in Play Mode.
- **AI characters must not call global MEvents** (camera, UI reticle) from their MAnimal events; only the player should. See `malbers-ac-ai`.
- **Players are identified by the Malbers Tag `Player`**; there is no `isPlayer` flag or static main animal.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Animation plays but the character does not travel | `Global Root Motion` off (General ▸ Movement), Speed Set `RootMotion Pos` = 0 with no `Position` speed, `LockMovement`/`Sleep` on, or the playing Ability has `Allow Movement` off | Check those flags; the Debug tab shows Locked/Sleep |
| Moves at the wrong speed / "Default" speed | No Speed Set lists the active StateID (falls back to a custom speed named after the state) | Add the State (and Stance) to a Speed Set in the Speeds tab |
| Console: `Parameter 'X' does not exist.` | Controller lacks a required parameter or it was renamed | Advanced ▸ Required Animator Parameters ▸ `*` button adds missing ones |
| Input button does nothing | Input row name ≠ `Input` field, `LockInput` on, no `PlayerInput` (log: `Player Input not found. MInputLink component disabled...`) | Match names; add Player Input; unlock |
| Mouse/touch button ignored while the pointer is over UI | `Block Over UI` on the `MInputLink` row (default on) | Expected over Buttons/Sliders/Scroll Views; turn it off on that row if the press must pass |
| Zone does nothing when the character walks in | Legacy `Zone` vs `Zone2` setup, animal is `Sleep`/kinematic (Timeline), Layer/Tags filter, a gate (`Global Conditions`, Angle, Limit, Probability) or a failing Activation Reaction | Enable the zone's `debug`; wire `On Zone Failed` / `Failed Reaction`; see [pipeline-speeds-zones.md](reference/pipeline-speeds-zones.md) |
| Jitter with Animator `Update Mode` = Normal, log `Rigidbody Interpolation was set to [None]...` | Interpolation fights transform-driven movement; MAnimal turns it off | Use `Update Mode` = Fixed (default) to keep Interpolate |
| Mode never plays, log `You are trying to Activate a Mode but here's no Mode with the ID or is Disabled` | ModeID not in the Modes list | Add the Mode or fix the ID |
| Mode is "prepared" but no animation plays; Modes debug logs `Preparing Mode [...] timed out. The Animator never entered its state` | No Animator transition matches `Mode`/`ModeOn`, or the Mode state lacks its `ModeBehaviour` | Fix the Mode layer transitions (see `malbers-ac-modes`) |
| `There's no Avatar on the Animator` / `Please check your Animator Controller. There's no Mode Behaviors Attached to it` | Setup incomplete | See `malbers-ac-character-setup` |
| Floating above / sinking into ground | `Height` or Hip/Chest pivots wrong, `Ground Layer` missing the floor layer | General ▸ Pivots `C` button recalculates Height; fix Ground Layer |
| Humanoid tilts on slopes | `Orient To Ground` on | Disable it for bipeds |
| Changes to a State asset in Play Mode do nothing | Runtime clones | Edit `animal.State_Get(id)` or the `(Runtime)` object in the list |
| Two animals share state data | `Clone States` off | Turn it back on |

## Verification

- **Debug tab** (second toolbar ▸ Debug): toggle buttons ` States`, ` Modes`, ` Stances`, ` Gizmos`, ` Pivots`. With ` States` on, the console prints activation failures such as `Failed <b>[<state>]</b> The State is disabled or Animal is set to Sleep`, `Failed ... Current State [...] has High Priority and [Ignore Lower States: ON]`, `Failed ... Another state was just activated`; a State whose own debug toggle is also on adds `Activated`, `<b>[<state>]</b> Entering Core Animation` and its exit messages. ` Stances` prints `[Name] → Set: [Stance - Crouch - 7]`.
- **Show On GUI Data** (Debug tab) draws a runtime overlay with `[Vert,Horiz,UpDown]`, State, Status, Mode, Stance, Grounded, Gravity... while the animal is selected and its inspector is expanded.
- **States tab** row label shows `[Active]` or `[Pending]`; each State/Mode/Stance row has a green `Test` button in Play Mode. Inspector title shows `[[SLEEP]]`, `[[IN TIMELINE]]` or `[[LOCKED]]`.
- **Gizmos** (only while the MAnimal inspector is expanded): pivots with their ray length, green = target speed arrow, orange = inertia, yellow = move direction, cyan = external force.
- **Freeze / Unfreeze** (Debug tab, Play Mode) holds `Time Multiplier` at 0 to inspect one frame. Profiler markers `MAnimal.OnAnimalMove` / `.StateMove` / `.Ground` / `.TryStates` / `.Movement` split the per-animal cost; `Tools ▸ Malbers Animations ▸ Performance Optimizer` scans characters for avoidable costs.
- Menu `Tools ▸ Malbers Animations ▸ Debug Gizmos [On]` adds the `MALBERS_DEBUG` define (log: `Scripting Define Symbol Added: [MALBERS_DEBUG]`).
- All menu items: [reference/menu-items.md](reference/menu-items.md).

## Reference files

- [reference/manimal-api.md](reference/manimal-api.md) — every useful public method/property with signatures
- [reference/pipeline-speeds-zones.md](reference/pipeline-speeds-zones.md) — per-frame order, root motion vs additive, gravity, ground alignment, slopes, MSpeed/MSpeedSet, pivots, Zone2 (fields, rules, Zone migration), Trigger Proxy detection, respawners
- [reference/ids-input-animator.md](reference/ids-input-animator.md) — ID system, input wiring, full Animator parameter table
- [reference/events-inspector-debug.md](reference/events-inspector-debug.md) — events, inspector tabs and fields, debug tools
- [reference/scripting-cookbook.md](reference/scripting-cookbook.md) — copy-paste recipes
- [reference/menu-items.md](reference/menu-items.md) — `Tools ▸ Malbers Animations` and related menus
- [templates/AnimalScriptingExample.cs.txt](templates/AnimalScriptingExample.cs.txt) — compilable controller-driver example
