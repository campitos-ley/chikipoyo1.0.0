# AI Brain Tasks — full catalogue

The built-in Tasks live in `Assets/Malbers Animations/Common/Scripts/Animal Controller/AI Brain/Tasks/`,
namespace `MalbersAnimations.Controller.AI`, base class `MTask`. `Set Local Var` is in `Common/Scripts/Local Vars/` and `Weapon Tasks` in `Common/Scripts/Weapons/Scripts/`.

- **Add one to an AI State:** select the AI State asset ▸ Tasks list ▸ `+` ▸ pick the name shown in the "Menu name" column below (searchable, grouped by category). The Task is created as a **sub-asset inside the AI State asset**, named `T_<ClassName>`.
- **Standalone asset:** `Assets ▸ Create ▸ Malbers Animations ▸ Pluggable AI ▸ Tasks ▸ <name>`. A standalone asset can be dragged into several AI States. The AI State inspector then shows "This Task is shared with other AI States".
- **Super Item Tasks** (`Super Item/Item Action`, `Super Item/Equip - Holster`, `Super Item/Pick Item`; classes `SIActionTask`, `SIEquipTask`, `SIPickItemTask`) are covered by the `malbers-ac-super-item` skill.
- **Tasks from other assemblies** (add-ons, your own scripts) appear in the same `+` menu.

## Fields every Task has (from `MTask` / `BrainBase`)

| Field | Type / default | Meaning |
|---|---|---|
| `Description` | string, `"Type Description Here"` | Notes only. |
| `active` | bool, true (hidden, toggled in the AI State list) | An inactive Task is marked **done** when the AI State starts. It never runs. |
| `MessageID` | IntReference, 0 | `brain.OnTaskStarted(MessageID)` fires on start, but only if the ID is not 0. `brain.OnTaskDone(MessageID)` fires on done whatever the ID is. |
| `UpdateInterval` | FloatReference, 0.2 | `UpdateTask` runs every X seconds. It stops once the Task is done. |
| `WaitForPreviousTask` | bool, false | Do not start with the AI State. Start the moment Task `index-1` calls `TaskDone`. Ignored on Task 0. If the Task before it is disabled, it starts with the AI State (a disabled Task counts as done). |

## When each Task reports "done"

The done state matters because of `WaitForPreviousTask` and the decision gates `Wait For All Tasks` and `Wait For Task`.

| Done immediately in StartTask | Done when a condition is met | Never done while the AI State runs |
|---|---|---|
| Set Speed, Invoke Event, Patrol, Play Audio, Quick Align, Random AI State, Set Destination, Set Look At-Aim, Set Local Var, Set Stance, Set Stat, Set Strafe, Set Target, Set Var Listener, Reaction(s) (repeat off), Set State (OnStart), Play Mode (Interrupt), Send Message OnStart with `NearTarget` off, Chance with an empty branch, Empty (Done On Start on) | In Zone (animal is in a Zone), Send Message OnStart with `NearTarget` on (on arrival), Movement-Stop move types (on arrival), Flee with `FleeForever` off, Play Mode **PlayOnce** (when the Mode ends), Wait (time elapsed) | Empty (default), Send Message OnUpdate, Set State OnUpdate/OnExit, Play Mode **PlayForever**, Reaction(s) with `repeat`, Movement-Stop **CircleAround** / **KeepDistance** / Flee with `FleeForever` |

A Task that is never done blocks any later Task that has `WaitForPreviousTask` on. It also blocks every Decision that uses `Wait For All Tasks`.

Every Task is also marked done when the AI State exits (`MTask.ExitAIState` calls `TaskDone`, unless the Task overrides it without calling the base). That raises `OnTaskDone` but never starts the Tasks still waiting in the state being left.

---

## General

### Chance — `ChanceTask`
Menu: `General/Chance` · Create: `Pluggable AI/Tasks/Chance Task`

| Field | Default | Notes |
|---|---|---|
| `Chance` | 1 (Range 0–1) | Roll made once when the AI State starts. |
| `Task` | — | Task that runs when the roll succeeds. |
| `TaskFailed` | — | Task that runs when the roll fails. |

- The picked Task's StartTask, UpdateTask and ExitAIState run with the Chance Task's own index and `UpdateInterval`.
- The picked Task is the one that calls `TaskDone`. If the picked branch is empty (usually `TaskFailed`), the Chance Task is done immediately.
- Arrival callbacks and the AI's own State, Stance and Mode callbacks are forwarded to the picked Task, so a wrapped Patrol or Movement-Stop works. The Target Animal callbacks are not forwarded.

### Empty — `EmptyTask`
Menu: `General/Empty`

- **Fields:** `DoneOnStart` (false).
- **Use:** a placeholder or an event hook. Set `MessageID` to raise the Brain's OnTaskStarted / OnTaskDone.

### Invoke Event — `InvokeEventTask`
Menu: `General/Invoke Event`

| Field | Default | Notes |
|---|---|---|
| `send` | `Affected.Self` | Sends the Animal or the Target GameObject as the event parameter. |
| `Raise` | GameObjectEvent | Invoked in StartTask, after TaskDone. |
| `OnExitTask` | GameObjectEvent | Invoked on AI State exit. |

With `send = Target` and no Target, nothing is invoked.

### Send Message — `MessageTask`
Menu: `General/Send Message` · Create: `Pluggable AI/Tasks/Message Task`

| Field | Default | Notes |
|---|---|---|
| `affect` | Self | Self or Target. |
| `when` | `ExecuteTask.OnStart` | `OnStart`, `OnUpdate` or `OnExit`. |
| `UseSendMessage` | false | Unity SendMessage instead of the `IAnimatorListener` route. |
| `SendToChildren` | false | Also deliver to children. |
| `NearTarget` | **true** | Only sends once `AIControl.HasArrived`. |
| `SendToRoot` | true | Self goes to the Animal root. Target goes to its Object Core. |
| `messages` | `MessageItem[]` | Method name plus a typed value. |

- `when = OnStart` with `NearTarget = true`: if the AI has not arrived when the state starts, the Task keeps checking every `UpdateInterval`, sends the messages once on arrival and is then done. Until then it blocks Tasks and Decisions that wait for it. Turn `NearTarget` off to send right away.
- `when = OnExit` with `NearTarget = true` sends only if the AI has arrived at the moment the state exits.

### Play Audio — `PlayAudioTask`
Menu: `General/Play Audio`

- **Fields:** `Clips` (AudioClipReference), `AudioSource` (string, `"BrainAudio"`).
- **What it does:** finds a child of the Brain with that name, or creates it, adds an AudioSource if needed and plays. Done immediately.

### Quick Align — `QuickAlignTask`
Menu: `General/Quick Align`

- **Fields:**
  - `alignTo`: `TransformHook`, `GameObjectHook` or `CurrentTarget`.
  - `TransformHook` (TransformVar), `GameObjectHook` (GameObjectVar), `alignTime` (0.3).
- **What it does:** rotates the Animal to look at the hook or target over `alignTime`. Done immediately.
- An unassigned or empty hook variable (or no Target in `CurrentTarget` mode) only logs a warning; nothing is aligned.

### Random AI State — `RandomAIStateTask`
Menu: `General/Random AI State`

- **Fields:** `states` (MAIState[]).
- **What it does:** jumps to a random AI State from the list, right away. Put it last in the Tasks list: the state is left before the Tasks after it get to run. An empty list does nothing.

### Reaction — `ReactionTask` (legacy `Reaction`)
Menu: `General/Reaction`

- **Fields:**
  - `affect` (Self)
  - `repeat` (false)
  - `reactionOnEnter`, `reactionOnExit` (`[SerializeReference] Reaction`)
- **What it does:** runs `reactionOnEnter` on start. When `repeat` is on, it runs again every interval and the Task is never done. `reactionOnExit` runs on exit.
- Either reaction can be left empty. Each one resolves its own component type on the Animal or the Target.
- Prefer **Reactions2**.

### Reactions2 — `Reaction2Task`
Menu: `General/Reactions2` · Create: `Pluggable AI/Tasks/Reactions2 Task`

| Field | Default | Notes |
|---|---|---|
| `affect` | Self | Self or Target. |
| `NearTarget` | **true** | **All three reactions only fire after the AI has arrived.** |
| `repeat` | false | Run `repeatTaskReaction` every interval. The Task is never done. |
| `startTaskReaction` / `repeatTaskReaction` / `endTaskReaction` | Reaction2 | Run on start, on each repeat, and on exit. |

**Gotcha:** leaving `NearTarget` on in a state where the AI is not at a target makes the Task silently do nothing.

### Set Look At-Aim — `SetLookAtTask`
Menu: `General/Set Look At-Aim` · Create: `Pluggable AI/Tasks/Look At-Aim`

| Field | Default | Notes |
|---|---|---|
| `SetAimOn` | Self | Which character's `IAim` (Aim component) receives the target. |
| `LookAtTargetS` | `CurrentTarget` | Used for Self: `CurrentTarget`, `TransformVar` or `ClearTarget`. |
| `LookAtTargetT` | `This` | Used for Target: `This`, `TransformVar` or `ClearTarget`. |
| `TargetVar` | TransformVar | Used by the `TransformVar` options. |
| `UseTag` / `tag` | false | Aim at the child that has this Malbers Tag. |
| `BoneName` | `"Head"` | Otherwise aim at the grandchild with this name. Falls back to the root. |
| `DisableOnExit` | true | On exit, clears the aim target of the Aim this Task set (the one chosen by `SetAimOn`). The other character's Aim is left alone. |

- If no `IAim` is found, or a `TransformVar` option has no `TargetVar` assigned, the Task finishes without doing anything.
- For aim and IK details see `malbers-ac-ik-aim`.

### Wait — `WaitTask`
Menu: `General/Wait`

- **Fields:** `WaitMinTime` (5), `WaitMaxTime` (5), `NextState` (MAIState, optional).
- **What it does:** picks a random time. When it elapses (checked every `UpdateInterval`), the Task is done, then it jumps to `NextState` if one is set.

---

## Animal

### Set Speed — `ChangeSpeedTask`
Menu: `Animal/Set Speed` · Create: `Pluggable AI/Tasks/Change Speed`

| Field | Default | Notes |
|---|---|---|
| `affect` | Self | Self or Target. |
| `SpeedSet` | `"Ground"` | Speed Set name. Leave it empty to change only the index of the current set. |
| `SpeedIndex` | 3 | Speed index inside the set, starting at 1. |
| `Sprint` | false | Calls `SetSprint`. |
| `ResetSprintOnExit` | false | Calls `SetSprint(false)` on exit. |

Done immediately. This is how an AI switches between walking (patrol) and running (chase).

### In Zone — `InZoneTask`
Menu: `Animal/In Zone`

- **Fields:** `affect` (Self).
- **What it does:** polls every interval. When the animal is inside a `Zone`, it calls `Zone.ActivateZone(animal)`, then the Task is done.

### Set|Play Mode — `PlayModeTask`
Menu: `Animal/Set|Play Mode`

| Field (inspector) | Default | Notes |
|---|---|---|
| `affect` | Self | Self or Target. |
| `Play` ("Action") | **`PlayForever`** | `PlayOnce`, `PlayForever` or `Interrupt` (enum `PlayWhen`). |
| `modeID` | — | ModeID asset (Attack1, Action...). |
| `AbilityID` | -99 | -99 picks a random ability. |
| `ModePower` | 0 | Sent through `Mode_SetPower`. |
| `near` | false | Only when `AIControl.HasArrived`. |
| `ActivateDistance` | 0 | When above 0, only plays while the Target is closer than this. |
| `CoolDown` | 0 | PlayOnce: waits this long after the task starts before playing. PlayForever: time between plays. |
| `IgnoreFirstCoolDown` | true | PlayForever plays the first time immediately. |
| `ModeAngle` | 360 | Only plays if the Target is inside this angle, measured from the **Brain Eyes**. |
| `lookAtAlign` / `alignTime` | false / 0.3 | Rotate towards the Target when playing. |
| `StopModeOnExit` | true | Interrupts the Mode when leaving the AI State. |

- **Done:**
  - PlayOnce: when the Mode finishes (`!IsPlayingMode && !IsPreparingMode`). This is checked before the `near` and `ActivateDistance` gates, so a target that steps out of range during the attack does not leave the Task unfinished.
  - Interrupt: immediately. It calls `Mode_Interrupt()` on Self or on the Target Animal, whatever the `CoolDown`.
  - PlayForever: never.
- **`StopModeOnExit`** interrupts only a Mode this Task played: the Task must have activated a Mode during this state, and the animal's active Mode must be `modeID`.
- **Gotchas:**
  - Needs **Eyes** on the Brain.
  - With `ActivateDistance` above 0 and no Target, nothing plays.
  - The Task does nothing while `AIControl.IsWaitingOnTarget` is true. That happens when the AI is queued on a limited AI Target.
  - Attacks and Modes in depth: `malbers-ac-modes`.

### Set State — `PlayStateTask`
Menu: `Animal/Set State` · Create: `Pluggable AI/Tasks/Play Animal State`

| Field | Default | Notes |
|---|---|---|
| `StateID` | — | State to act on. |
| `PlayNearTarget` | false | Only once arrived. |
| `affect` | Self | Self or Target. |
| `action` | `StateAction.Activate` | `Activate`, `AllowExit`, `ForceActivate`, `Enable`, `Disable`, `SetExitStatus` (no-op here), `None`. |
| `Play` | `ExecuteTask.OnStart` | `OnStart` (done immediately), `OnUpdate` (every interval, never done), `OnExit`. |

### Set Stance — `SetStanceTask`
Menu: `Animal/Set Stance`

- **Fields:**
  - `affect` (Self), `stanceOnEnter` (StanceID), `stanceOnExit` (StanceID).
  - `restoreDefaultOnEnter` / `restoreDefaultOnExit` (false): shown only when the matching stance is empty.
- Done immediately.

### Set Strafe — `SetStrafeTask`
Menu: `Animal/Set Strafe`

- **Fields:**
  - `affect` (Self), `strafe` (BoolReference, true).
  - `TargetIsStrafeTarget` (false), `SelfIsStrafeTarget` (true), `NewStrafeTarget` (TransformVar).
- **What it does:** sets `Animal.Strafe`. It can also set the Aim target, used as the strafe target, to `NewStrafeTarget` or the current AI target.
- Strafe is **not** reset on exit. Add another Set Strafe Task in the next AI State to turn it off.

---

## Movement

### Movement-Stop — `MoveStopTask`
Menu: `Movement/Movement-Stop` · Create: `Pluggable AI/Tasks/Movement Task`

**Shared fields:**

| Field | Default | Notes |
|---|---|---|
| `task` | `MoveToCurrentTarget` | See the table below. |
| `distance` | 10 | Radius used by Flee, CircleAround and KeepDistance. |
| `distanceThreshold` | 1 | Tolerance band for KeepDistance. |
| `stoppingDistance` / `slowingDistance` | 0.5 / 0 | Written to the AI Control by Flee, CircleAround and KeepDistance (`slowingDistance` also by MoveToLastKnownDestination). The AI Control's own Stopping Distance and slowing distance are restored when the AI State exits. |
| `direction` | Left | Circle direction (`Left` / `Right`). |
| `arcsCount` | 12 | Number of points on the circle. |
| `LookAtTarget` | false | Written to `AIControl.LookAtTargetOnArrival` on every start. |
| `FleeForever` | true | Flee never finishes. |
| `StopOnArrive` | true | Calls `AIControl.Stop()` when the AI arrives. |

**`MoveType` values:**

| Value | What it does | Done |
|---|---|---|
| `MoveToCurrentTarget` | Re-sends the current `AIControl.Target` and turns `UpdateDestinationPosition` on, so it chases a moving target. It only warns if there is no target. | On arrival |
| `MoveToNextTarget` | `AIControl.MovetoNextTarget()`, for waypoint chains. | On arrival |
| `LockAnimalMovement` | `Animal.LockMovement = true`. It is unlocked on exit. | Immediately |
| `Stop` | `AIControl.Stop()` and `UpdateDestinationPosition = false`. The target is kept. | Immediately |
| `RotateInPlace` | Stops and marks arrived, so the arrival look-at rotates towards the target. | Immediately |
| `Flee` | While the Target is closer than `distance × ScaleFactor`, runs to a point on the opposite side, then stops. | Only if `FleeForever` is off |
| `CircleAround` | Orbits `brain.Target` over `arcsCount` points of radius `distance` (not scaled). Re-seeks when the target moves. Does nothing while there is no Target or `arcsCount` is 0. | Never |
| `KeepDistance` | Flees when closer than `distance - threshold` and approaches when farther than `distance + threshold`. Holds inside the band. | Never |
| `MoveToLastKnownDestination` | Goes to the last `DestinationPosition` and stops updating it. | On arrival, then Stop |

Flee, CircleAround and KeepDistance move with `SetDestination` while the Target is kept. Reaching one of those points is not a target arrival: `OnTargetArrived` does not fire, the Target's `AITarget` is not told, and the next waypoint is not taken.

### Patrol — `PatrolTask`
Menu: `Movement/Patrol`

| Field | Default | Notes |
|---|---|---|
| `LookAtOnArrival` | false | Written to `AIControl.LookAtTargetOnArrival`. |
| `IgnoreWaitTime` | false | Skip each waypoint's `Wait Time`. |
| `patrolType` | `LastWaypoint` | `LastWaypoint` (continue from `brain.LastWayPoint`, the waypoint the AI was on when the Brain started), `UseRuntimeSet` (pick from a `RuntimeGameObjects` set), `LocalRuntimeSet` (needs a `GetRuntimeGameObjects` component on the Brain GameObject). |
| `RuntimeSet`, `rtype`, `RTIndex`, `RTName` | Random | Which item of the set to pick: `First`, `Random`, `Index`, `ByName`, `Closest`. |

- Sets `AIControl.AutoNextTarget = true` and moves to the first waypoint. **Done immediately.**
- Patrolling continues through `OnTargetArrived` after that. Waypoints chain through their `Next Targets`.
- `LastWaypoint` needs the AI Control's initial **Target** to be an `MWayPoint` or `AIWanderArea`.

### Set Destination — `SetDestinationTask`
Menu: `Movement/Set Destination`

| Field | Default | Notes |
|---|---|---|
| `targetType` | `Transform` | `Transform` (TransformVar), `GameObject` (GameObjectVar), `RuntimeGameObjects`, `Vector3` (Vector3Var), `Name` (`GameObject.Find(RTName)`). |
| `SlowMultiplier` | 0 | `CurrentSlowingDistance = StoppingDistance × SlowMultiplier`. |
| `MoveToTarget` | true | false = store the destination only. |

- Clears the current target, then calls `AIControl.SetDestination(pos, MoveToTarget)`. Done immediately.
- If the Transform or GameObject hook is missing or empty, it logs the error "Set Destination Task is missing the Transform Hook" (or "GameObject Hook"). The target is already cleared and the Task is still done.
- A destination is a point, not a Target, so `OnTargetArrived` Tasks and Decisions that compare names do not see it. Use `Has Arrived` with `CheckBy = None`.

### Set Target — `SetTargetTask`
Menu: `Movement/Set Target`

| Field | Default | Notes |
|---|---|---|
| `targetType` | `Transform` | `Transform`, `GameObject`, `RuntimeGameObjects`, `ClearTarget`, `Name`, `LastDamager` (whoever last hit this animal, read from `MDamageable.LastDamage`), `Tag` (a Malbers Tag's registered GameObjects). |
| `TargetT` / `TargetG` / `TargetRG` / `TargetTag` | — | Hook for the selected type. |
| `rtype` / `tagType` | Random / First | `First`, `Random`, `Index`, `ByName`, `Closest`. |
| `RTIndex` / `RTName` | — | Used by `Index` / `ByName`. |
| `MoveToTarget` | true | true: `UpdateDestinationPosition = true` and the AI moves. false: the target is only assigned, and a moving AI is stopped. |

- Done immediately. The Brain picks up the new target through `OnTargetSet`, and `brain.Target` / `TargetAnimal` / `TargetStats` refresh.
- `Transform` and `GameObject` have no null checks: make sure the variable is assigned (an empty `GameObject` value throws and the Task is not done). `LastDamager` does nothing until the animal has been hit. `RuntimeGameObjects`, `Tag` and `Name` do nothing when they find no object.

---

## Variables & Stats

### Set Var Listener — `SetVarListener`
Menu: `Variables/Set Var Listener`

- **Fields:**
  - `ListenerID` (0 = any), `checkOn` (Self / Target), `varType` (`Bool`, `Int`, `Float`).
  - `boolValue`, `intValue`, `floatValue`.
- **What it does:** writes the value into matching `BoolVarListener` / `IntVarListener` / `FloatVarListener` components on the Animal or the Target. Done immediately.

### Set Stat — `SetStatTask`
Menu: `General/Set Stat`

- **Fields:** `affect` (Self), `stat` (StatModifier).
- **What it does:** modifies a Stat on the Animal or on the Target's `Stats`. Done immediately.
- With `affect = Target` the Target needs a `Stats` component.
- See `malbers-ac-damage-stats`.

### Set Local Var — `SetLocalVarTask`
Menu: `Variables/Set Local Var` · Create: `Pluggable AI/Tasks/Set Local Var`

- **Fields:** `checkOn` (`Affected`, Self), `variables` (list of `LocalVar`: name, type and value).
- **What it does:** writes every entry into the `MLocalVars` of the Animal (`brain.LocalVars`) or of the Target (`brain.TargetVars`). Done immediately.
- If that object has no `MLocalVars` component, nothing is written and the Task is still done.
- Read the values back with the `Variables/Check Local Variable` Decision, or as a blackboard range/angle in the Look Decision.

---

## Weapons (legacy Weapon Manager)

### Weapon Tasks — `WeaponTask`
Menu: `Weapons/Weapon Tasks` · Create: `Pluggable AI/Tasks/Weapon Tasks`

Drives the legacy `MWeaponManager` found on the Animal or its children. For Super Item characters use the Super Item Tasks instead (`malbers-ac-super-item`).

| Field | Default | Notes |
|---|---|---|
| `near` | false | Only act once `AIControl.HasArrived`. |
| `ActivateDistance` | 0 | Shown when `near` is off. Above 0, the action waits until the Target is closer than this, and then plays. |
| `Actions` | `Attack` | `BrainWeaponActions`: `Draw_Holster`, `Store_Weapon`, `Equip_Weapon`, `Unequip_Weapon`, `Aim`, `Attack`, `StopAttack`, `Reload`. |
| `Weapon` | — | `MWeapon` for `Equip_Weapon`. |
| `HolsterID` | — | Holster for `Draw_Holster`. |
| `AimValue` | true | Value for `Aim`. |
| `Branch` | 0 | Attack branch for `Attack`. |
| `IgnoreDrawStore` | false | Skip the draw / store animations. |

| Action | Done |
|---|---|
| `Unequip_Weapon` | Immediately. |
| `Draw_Holster` | When the weapon of that holster is drawn and idle. It retries the draw if it did not start. |
| `Store_Weapon` | When the weapon is stored. Aim is turned off first. |
| `Aim` | As soon as a weapon is equipped. |
| `Reload` | When the reload ends. |
| `Attack` | Never. Attacks every `UpdateInterval`, and releases the attack while the AI is not arrived (`near`) or out of `ActivateDistance`. |
| `Equip_Weapon`, `StopAttack` | Never. |

With no `MWeaponManager` the Task logs "No Weapon Manager Found on the Animal" and is done, provided the `near` / `ActivateDistance` gate passes when the state starts. Otherwise it does nothing. The attack is not released when the AI State exits: add a `StopAttack` Task to the next state.
