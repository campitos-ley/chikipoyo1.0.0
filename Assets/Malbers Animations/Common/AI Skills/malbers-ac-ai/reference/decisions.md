# AI Brain Decisions — full catalogue

The built-in Decisions live in `Assets/Malbers Animations/Common/Scripts/Animal Controller/AI Brain/Decisions/`. They use the namespace `MalbersAnimations.Controller.AI` and inherit from `MAIDecision`. `Check Local Variable` is in `Common/Scripts/Local Vars/` and `Check Weapon` in `Common/Scripts/Weapons/Scripts/`.

- **Add one:** open the AI State asset, go to the Decisions list, click `+`, and pick the menu name shown below. The Decision is created as a sub-asset named `D_<ClassName>`.
- **Create a standalone asset:** `Assets ▸ Create ▸ Malbers Animations ▸ Pluggable AI ▸ Decision ▸ <name>`. `CheckRuntimeSet` has no create menu, so you can only add it through `+`.
- **Super Item Decisions:** `Super Item/Is Action Playing`, `Find Super Item`, `Has Item`, `Target In Range`, `Check Item Stat` and `Manager State` are covered by `malbers-ac-super-item`.
- **Decisions from other assemblies** (add-ons, your own scripts) appear in the same `+` menu.

## Fields every Decision has (from `MAIDecision`)

| Inspector | Field | Default | Meaning |
|---|---|---|---|
| Description | `Description` | text | Notes only. |
| Send | `send` (`WSend`) | `None` | `SendTrue` or `SendFalse` fires `brain.OnDecisionSucceeded(DecisionID)` when a transition happens with that result. It only fires if a transition actually happens. |
| Decision ID | `DecisionID` | 0 | The ID sent by `send`. |
| Interval | `interval` | 0.2 | How often, in seconds, `Decide()` runs. 0 means every frame. |
| Wait For All Tasks | `WaitForAllTasks` | false | Skips the decision until every Task in the AI State is done. |
| Wait For Task | `waitForTask` | -1 | Skips the decision until the Task at this index is done. -1 turns this off. |
| (list toggle) | `active` | true | An inactive Decision is skipped. |

Every Decision inspector shows **Wait For All Tasks** and **Wait For Task**, including `AND`, `OR` and `Check Stat`. Only the top-level Decision of a transition is gated: on children inside an AND or OR these two fields are ignored.

## Evaluation rules (MAIState / MAnimalBrain)

1. The Brain evaluates transitions in list order, every frame, **after** the Tasks update.
2. For each Decision:
   - skip it if it is waiting for tasks (it then decides as soon as the wait ends, without waiting one more interval);
   - check the interval;
   - run `Decide(brain, index)`;
   - go to the transition's **True** state if the result is true, or its **False** state if false.
3. An empty (None) state means "do nothing" for that result. The inspector shows `True (Do Nothing)` or `False (Do Nothing)`.
4. A transition only happens when all of these hold:
   - **Transition Cool Down** (0.2 s by default) has passed since the last transition;
   - the target state is not null;
   - the target state is not the current state.
5. When the transition fires, `FinishDecision` is called on that Decision, then `send` is raised, then the new state starts.
6. A null Decision slot is skipped and the rest of the list is still evaluated. The inspector shows "The Brain cannot contain empty Decisions. Set the missing decisions".
7. `PrepareDecision` runs for every Decision when the AI State starts. Use it to reset per-AI data.
8. If both True and False are set, the AI **always** leaves the state after the first evaluation. The usual pattern is to fill only one of the two.

---

## General

### Look — `LookDecision` (menu `General/Look`)
This decision checks field of view and line of sight from the Brain **Eyes**. It is the standard "do I see the player/enemy" decision.

**What it looks for** (`lookFor`, enum `LookFor`):

| Value | Candidates |
|---|---|
| `MainAnimalPlayer` | **Obsolete. Always false.** It warns once with "[name] Look Decision: Main Animal Player is obsolete and no longer finds anything...". Convert with `Tools ▸ Malbers Animations ▸ Tools ▸ Convert Obsolete Look Decisions to Malbers Tag [Player]`. |
| `MalbersTag` (default) | GameObjects that carry any of `m_Tags`. The list is re-read on every evaluation. Use the **Player** tag to find players. |
| `UnityTag` | `GameObject.FindGameObjectsWithTag(UnityTag)`. This is a snapshot taken when the AI State starts. |
| `Zones` | All active `Zone`s and `Zone2`s (Reaction Zones). With `AllZones` on (default) every Zone passes. With it off, a Zone must match `zoneType`, **and** `ZoneID` (-1 = any), **and**, on Mode Zones, `ZoneModeAbility` (-1 = any). The closest one in view wins. |
| `GameObject` | `GameObject.Find(GameObjectName)`. |
| `ClosestWayPoint` | All `MWayPoint`s. |
| `CurrentTarget` | `brain.Target`. |
| `TransformVar` / `GameObjectVar` | The variable's value. An empty variable (or, for `GameObjectVar`, a prefab asset) returns false. |
| `RuntimeGameobjectSet` | `gameObjectSet`. This is a snapshot taken at state start. |
| `LastDamager` | `MDamageable.LastDamage.Damager` on this animal. The view test aims at the damager's own `MAnimal` center, or its position when it has none. |

**Fields:**

| Field | Default | Notes |
|---|---|---|
| `LookRange` / `UseBlackBoardRange` + `LookRangeBlackboard` | 15 / false / `"LookRange"` | The range is scaled by the Scale Factor. Blackboard mode reads a float from the AI's Local Vars. |
| `LookAngle` / `UseBlackBoardAngle` + `LookAngleBlackboard` | 120 / false / `"LookAngle"` | Cone around `Eyes.forward`. The angle is measured on the animal's ground plane (both directions are flattened along the animal's Up), so a height difference does not count as angle. **A range or angle of 0 disables the view test, so the decision always sees the target.** |
| `LookMultiplier` | 0.9 | Shortens the ray so it does not hit the ground under the target. |
| `ObstacleLayer` | Default | Layers that block sight. Candidates' own colliders on these layers are ignored, but a target standing behind another object on these layers is not seen. |
| `Selection` | `Closest` | For tag and set searches: `First`, `Random`, `Index`, `ByName`, `Closest`. Also `SelectionIndex` and `SelectionName`. |
| `AssignTarget` | true | When the transition fires, the found object becomes `AIControl.SetTarget(found, MoveToTarget)`. |
| `MoveToTarget` | true | The AI starts moving to it. **Turn this off for static shooters or turrets.** It is also the reason AIs that can fly take off toward targets they cannot reach. |
| `ReactionOnSelf` / `ReactionOnTarget` | — | Reaction2. **They are only used by the `Zones` mode**, and they run every time a Zone is found: on each evaluation that sees one, and again when the transition fires. |

**Behaviour:**
- `Decide()` only tests; it never assigns anything.
- The target is assigned in `FinishDecision`, which runs the look again when a transition fires. In every mode the target is assigned only if it is in view at that moment, so a False-branch transition (nothing seen) normally assigns nothing.
- The Look Decision needs `brain.Eyes`. Without Eyes it throws.
- Point Eyes **forward**, because the cone is measured from `Eyes.forward`.

Gizmo: with the Brain's Debug option on, a view arc is drawn at the Eyes in `debugColor`.

### AND — `ANDDecision` / OR — `ORDecision` (menu `General/AND`, `General/OR`)

**Fields:**
- `decisions` (list of Decisions, created as sub-assets with the list `+`);
- `invert` (one bool per child, meaning NOT);
- `debug` (logs `[Animal] -> [NOT D_x] -> [True]`).

**Behaviour:**
- AND returns false at the first false child. OR returns true at the first true child.
- The children run with the parent's index and interval. Their own interval and wait settings are ignored.
- `PrepareDecision`, `FinishDecision` and the AI's State / Stance / Mode event callbacks are forwarded to every child.
- An empty child slot is skipped.
- Look, Check Stat, Wait and the Var Listener checks key their per-AI data by Decision asset, so two children of the same type keep separate data. A custom child should use `brain.DecisionState<T>(index, this)` for the same reason.

### Check Stat — `CheckStatDecision` (menu `General/Check Stat`)

**Fields:**
- `checkOn` (Self or Target)
- `Stat` (StatID)
- `Option`
- `StatIs` (`ComparerNumber`, default `Less`)
- `m_Value`
- `TryGetValue` (true)

**Values of `Option` (`checkStatOption`):**

| Option | True when |
|---|---|
| `Compare` | Value compared to `m_Value` passes. |
| `CompareNormalized` | Normalized value (0–1) compared to `m_Value` passes. |
| `IsInmune` | The Stat is immune. |
| `Regenerating` | The Stat is regenerating. |
| `Degenerating` | The Stat is degenerating. |
| `IsEmpty` | Value == Min. |
| `IsFull` | Value == Max. |
| `IsActive` | The Stat is active. |
| `ValueChanged` | Value != the value when the AI State started. |
| `ValueReduced` | Value < the value when the AI State started. |
| `ValueIncreased` | Value > the value when the AI State started. |

Examples: "Health dropped" is `ValueReduced` on Health, which is how the "Find who hurt me" states work. "Health below half" is `CompareNormalized Less 0.5`.

`ComparerNumber` has six values: `Equal`, `Greater`, `Less`, `NotEqual`, `GreaterEqual`, `LessEqual`. Check Stat, Check Scriptable Variable and Check Var Listener support all six.

### Compare Stats — `CompareStatsDecision` (menu `General/Compare Stats`)
- **Fields:** `OwnStat`, `compare` (default `Less`), `TargetStat`.
- Compares this animal's Stat value with the Target's. Both need a `Stats` component.

### Check Malbers Tag — `CheckMalbersTag` (menu `General/Check Malbers Tag`)
- **Fields:** `CheckOn` (Self or Target), `CheckInParent` (true), `tags`.
- True if the object has any of the tags.

### Malbers Conditions2 — `Condition2Decision` (menu `General/Malbers Conditions2`)
- **Fields:** `checkOn`, `MCondition` (Conditions2).
- Evaluates the conditions on the Animal or the TargetAnimal.
- With Target there must be a target animal.
- This is the most flexible decision, because any Conditions2 check works. See `malbers-ac-events-scriptables`.

### Random Chance — `RandomChanceDecision` (menu `General/Random Chance`)
- **Fields:** `chance` (0.5).
- Rolls again on every evaluation, so combine it with `interval`.

### Is Task Done? — `TaskDecision` (menu `General/Is Task Done?`)
- **Fields:** `TaskIndex` (0).
- True when that Task of the current AI State is done.

### Wait — `WaitDecision` (menu `General/Wait`)
- **Fields:** `WaitMinTime` (5), `WaitMaxTime` (5).
- True after a random time. The timer starts at the first `Decide()` call.

---

## Movement

### Has Arrived — `ArriveDecision` (menu `Movement/Has Arrived`)
- **Fields:**
  - `CheckBy`: `None`, `Name` (**default**) or `Transform`
  - `TargetName`
  - `ReferenceTransform` (TransformVar)
- False while `!AIControl.HasArrived`.
- `CheckBy = Name` with an empty `TargetName` means "any target" (same as `None`). `None` is the clearest choice for a plain "arrived anywhere" check, and the one to use after `SetDestination`, which has no Target.

### Check Target — `CheckTarget` (menu `Movement/Check Target`)
- **Fields:** `compare`, `set`, `transform`, `m_name`.

| `compare` | True when |
|---|---|
| `IsNull` | There is no Target. This is the usual way to go back to patrol after the target was cleared or destroyed. |
| `isTransformVar` | The Target is the variable's value. |
| `IsInRuntimeSet` | The Target exists and is in the set. |
| `HasName` | The Target exists and its name contains `m_name` (an empty `m_name` never matches). For tags, prefer `Check Malbers Tag`. |
| `IsActiveInHierarchy` | The Target exists and is active. |

### Is Target too High — `TargetTooHighDecision` (menu `Movement/Is Target too High`)
- True when the AI Control flagged `TargetTooHigh`, meaning no NavMesh was found under the target within **Target Height**.
- Use it to stop chasing flying or climbing targets.
- Only works with `MAnimalAIControl`. With any other `IAIControl` it returns false.

---

## Animal

| Menu | Class | Fields | True when |
|---|---|---|---|
| `Animal/Check State` | `CheckStateDecision` | `check` (Self/Target), `StateID`, `when` (`Enter` / `Exit`) | Enter: the active State is `StateID`. Exit: the last State was `StateID` (false until the animal has changed State once). |
| `Animal/Check Stance` | `CheckStanceDecision` | `check`, `when`, `stanceID` (required) | Enter: current Stance. Exit: last Stance. |
| `Animal/Check Mode` | `CheckModeDecision` | `checkOn`, `ModeState` (`Enter`, `Exit`, `PlayingMode`), `ModeID`, `Ability` | Enter: the active Mode is `ModeID`, and the Ability matches when it is above 0. Exit: the last Mode was `ModeID`. PlayingMode: any Mode is playing. |
| `Animal/Check in Zone` | `CheckInZone` | `check` | The animal (or the target animal) is inside a Zone. |

With `Target`, all of these return false when the Target is not an `MAnimal`.

"Is the player attacking" pattern: `Check Mode` with `checkOn = Target`, `ModeState = Enter` and `ModeID = Attack1`.

---

## Variables

| Menu | Class | Key fields | Notes |
|---|---|---|---|
| `Variables/Check Scriptable Variable` | `CheckScriptableVar` | `varType` (`Bool` / `Int` / `Float`), `Bool`/`Int`/`Float` var, `compare`, `boolValue`/`intValue`/`floatValue` | Compares a global Scriptable Variable. A null var gives false. |
| `Variables/Check Transform Var` | `CheckTransformVar` | `Var`, `compare` (`IsNull`, `IsCurrentTarget`, `IsInRuntimeSet`), `Set` | `IsInRuntimeSet` is false while the variable is empty. |
| `Variables/Check Variable Listener` | `CheckVarListener` | `ListenerID` (0 = any), `checkOn` (`Self`, `CurrentTarget`, `Tag`, `TransformHook`, `GameObjectHook`, `RuntimeGameObjectSet`), `PlacedOn` (`SameHierarchy`, `Parent`, `Children`), `varType`, `comparer`, values, `debug` | Reads `Bool/Int/FloatVarListener` components, which act as per-object local variables. The listeners are collected once, when the AI State starts, from every object the targeting returns (all objects of a Tag or Runtime Set). True when **any** matching listener passes the comparison. |
| `Variables/Check String Listener` | `CheckVarStringListener` | same targeting as above, `value` (StringReference[]) | True if any listener's value equals any entry. |
| `Variables/Check Local Variable` | `CheckLocalVarDecision` | `checkOn` (`Self`, `Target`, `TransformHook`, `GameObjectVar`), `TransformHook`, `GameObjectVar`, `compare` (shown for Int / Float), `value` (`LocalVar`: name, type, value) | Compares one variable of the `MLocalVars` component on the Animal, the Target or the hooked object. False when there is no `MLocalVars`. The component is resolved when the AI State starts. Create menu: `Pluggable AI/Decision/Check Local Var`. Written by the `Variables/Set Local Var` Task. |

All Check Local Variable Decisions of one AI State share a single resolved `MLocalVars` per Brain (the last one prepared wins), so keep the same `checkOn` on all of them inside one state.

## Weapons (legacy Weapon Manager)

| Menu | Class | Fields | True when |
|---|---|---|---|
| `Weapon/Check Weapon` | `WeaponDecision` | `CheckOn` (Self / Target), `weapon` (`WeaponEquipped`, `WeaponIs`, `IsReloading`, `IsAiming`, `IsAttacking`, `AmmoInChamber`, `TotalAmmo`, `ChamberSize`, `NoWeapon`), `weaponType` (WeaponID), `comparer`, `value` | The legacy `MWeaponManager` on the Animal or the Target matches the option. The ammo options need a shootable weapon. |

Check Weapon needs an `MWeaponManager` on the checked object (and a Target when `CheckOn = Target`); without one it throws. For Super Item characters use the Super Item Decisions (`malbers-ac-super-item`).

## Runtime Set

| Menu | Class | Fields | True when |
|---|---|---|---|
| `Runtime Set/Check Runtime Set` | `CheckRuntimeSet` | `Set` (required), `CheckSize` (`Empty` / `Equal` / `Greater` / `Less`), `Size` | The set's count matches. |
| `Runtime Set/Is Target in RuntimeSet` | `IsTargetInSetDecision` | `Set`, `IsClosest`, `ClosestIsNewTarget`, `Move` | The Target is in the set, and with `IsClosest` it must also be the closest item. With `ClosestIsNewTarget` it **retargets the AI to the closest item from inside `Decide()`**. |
