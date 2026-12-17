# Stances and Speed Sets

## Stances

Source: `Animal Controller/Stances/Stance.cs` (`[Serializable] class Stance`, lives in `MAnimal.Stances`), `MAnimalVariables.cs` (`Stance` property, `SetAdvancedStance`), `MAnimalCallBacks.cs` (API). IDs: `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ Stance`; shipped in `Common/Scriptable Assets/IDs/StanceID/`: Default 0, Sneak 1, Combat 2, Wounded 3, Stand 4, Guard 5, Roll 6, Crouch 7, Smell 8, Balance 9, Against Wall Left 10, Against Wall Right 11.

A Stance is a posture *inside* the current State (Crouch while in Locomotion, Combat idle). It changes the `Stance` Animator parameter, can change the Speed Set, capsule, strafing, and which States/Modes are allowed. The **Default Stance** (normally ID 0) is "no stance".

### MAnimal ▸ Stances tab

Top: **Default Stance** ("Default Stance ID to reset to when the animal exit an Stance"), **Current Stance**. List of Stances; selected Stance shows:

| Field (tooltip) | Default | Behaviour |
|---|---|---|
| `ID` | | StanceID |
| `enabled` (Active) | true | "Enable Disable the Stance" |
| `Input` | | Input name. **Press = activate, release = back to Default** (or `Stance_ResetPersistent` if persistent). For toggle behaviour use `Stance_Toggle(StanceID)` from an input event instead |
| `CoolDown` | 0 | "After the Stance has exited, it cannot be activated again after the cooldown has passed" |
| `ExitAfter` | 0 | "If this Stance was activated, it cannot be Exit until the Exit cooldown has passed" |
| `persistent` | false | "Lock the Stance if its Active. No other Stances can be enabled." |
| `activeOnly` | false | "When this stance is active, no other stance can be activated, except the Default Stance." |
| `OverrideCapsule` + `newCapsule` | false | Capsule override while active (skipped while the animal is Sleep) |
| `CanStrafe` + `IdleStrafe`, `MovementStrafe` (0–1) | | Strafe allowed in this stance and alignment multipliers |
| `States` (`IDListCheck<StateID>`) | empty = all | "Include/Exclude the States on this list that can be used with the Stance" |
| `stateQueue` | | "What States can queue the activation of this Stance" |
| `disableStances` | | "Stances to Block while this stance is active" (temporary disable counters) |

Legacy lists `states`, `DisableStances`, `StateQueue` and bool `Include` are migrated automatically to the IDList fields (OnValidate / Awake). Save the prefab after upgrading.

Events: MAnimal ▸ Events: `OnStanceChange` (IntEvent, new stance ID), per-stance `OnEnterExitStances` (`EnterExitIDEvent<StanceID>` with `OnEnter`/`OnExit`); C# `Action<int> OnStance`.

### What happens on a Stance change (`animal.Stance = id`)

1. Ignored if same stance or null. `Stance_Get(id)` must exist (else debug "Fail to Activate. [NOT Found]").
2. `CanActivate`: enabled, animal enabled, not temporarily disabled, current stance not `ActiveOnly` (unless going to Default), not `Persistent`, this stance not in cooldown, current stance `CanExit` (`ExitAfter`), the active State's **Allowed Stances** (State ▸ Limits; empty = all, Default Stance always allowed) includes this stance, and the active State passes this stance's `States`.
3. Old stance `Exit()`, new `Activate()`, `OnStanceChange`, disable/restore `disableStances` counters, sleep States with **Sleep From Stance**.
4. Animator: `Stance`, `LastStance`, `LastState` and the **`StateOn`** trigger.
5. Strafe re-evaluated, `ActiveState.SetSpeed()` (Speed Set may change), capsule override.

Capsule overrides stack: when a Mode Ability with its own capsule ends (or the collider is restored), `Restore_MainCollider()` resets to the default capsule and re-applies the active **State** override, then the active **Stance** override on top. A Crouch capsule therefore survives an attack played while crouched.

Strafing needs no Aim component: without one the character strafes around its own Forward direction.
6. If a Mode is playing and its ability's Stance limits reject the new Stance ⇒ `Mode_Interrupt()`; otherwise queued Mode inputs are retried.

On a **State change**: if the active Stance cannot be used in the new State, its persistence is cleared, it is marked **Queued** when the new State is in its `stateQueue`, and the animal returns to the Default Stance. A queued stance re-activates automatically when a valid State becomes active. The State's own **Allowed Stances** (State ▸ Limits) lists stances allowed during that State.

### Stance API (`MAnimal`, all `public virtual` unless noted)

| Method | Notes |
|---|---|
| `StanceID Stance {get;set;}` | Setting = activation attempt |
| `Stance_Set(StanceID)`, `Stance_Set(int)`, `Stance_Activate(StanceID)` | |
| `Stance_Toggle(StanceID)` | Toggle between that stance and Default |
| `Stance_Reset()` / `Stance_Reset_To_Default()` | Back to Default Stance |
| `Stance_SetPersistent(StanceID)`, `Stance_Activate_Persistent(StanceID)`, `Stance_ResetPersistent()`, `Stance_ResetPersistent(StanceID)`, `Stance_Persistent(StanceID, bool)`, `Stance_PersistentOn(StanceID)` | |
| `Stance_SetDefault(StanceID)`, `Stance_ResetDefaultValue()` / `Stance_RestoreDefaultValue()` / `Stance_RestoreDefault()` | Change / restore the Default Stance |
| `Stance_Enable/Disable(StanceID)`, `Stance_Enable(StanceID, bool)`, `Stance_Enable_Temporal`, `Stance_Disable_Temporal` | Temporal = counter |
| `Stance Stance_Get(StanceID)`, `bool Stance_TryGet(StanceID, out Stance)` | |
| `Stance_SetLast(int)` | Writes `LastStance` |
| `Stance_EnterEvent_AddListener/RemoveListener`, `Stance_ExitEvent_AddListener/RemoveListener` (StanceID, UnityAction) | |
| Properties: `ActiveStance`, `LastActiveStance`, `LastStanceID`, `DefaultStanceID`, `HasStances` | |

Reactions: "Malbers/Animal/Stance" (`StanceReaction`), "Malbers/Animal/Stance Enable-Disable". Condition: "Animal/Stances" (`C2_AnimalStance`).

Debug: MAnimal ▸ Debug ▸ **Stances** → `[Animal] - [Stances:Crouch(7)] - Failed. Active State [Fall] is Not Included in the allowed States...`, and `Set: [Stance - Crouch - 7]` on success.

### Animator for a stance

Stance animations are part of the State: Base Layer, inside the State's sub-state machine, tagged with the **State** name. Transitions `Any State → CrouchIdle`: `StateOn` + `State == <StateID>` + `Stance == <StanceID>` (Animator Tools ▸ Stances creates them; see [animator-setup.md](animator-setup.md)). Remember the reverse transition when returning to Default (`Stance == 0`).

## Speed Sets

Source: `Animal Controller/MSpeed.cs` (`MSpeedSet` class, `MSpeed` struct). MAnimal ▸ **Speeds** tab (second toolbar row: Advanced / Speeds / Events / Debug). A State can also own custom `SpeedSets` (State ▸ Speeds tab); when a State has none, it collects every MAnimal set whose `states` list contains it.

### MSpeedSet

| Field (inspector group) | Default | Meaning |
|---|---|---|
| `name` | "Set Name" | Used by `SpeedSet_*` methods and `OnEnterExitSpeeds` (case sensitive) |
| `StartVerticalIndex` (Indexes ▸ Start Index) | 1 | Speed index when the set becomes active. **1-based** |
| `TopIndex` | 2 | Max index reachable with SpeedUp |
| `m_SprintIndex` (Sprint Index) | 10 | Speed used while sprinting (clamped to the list) |
| `BackSpeedMult` | 0.5 | Backwards multiplier |
| `m_RootMotionPos` / `m_RootMotionRot` (RootMotion) | 1 / 1 | 0 removes root motion |
| `m_LockSpeed` / `m_LockIndex` (Lock Speed) | false / 1 | Force one speed; also disables sprint |
| `PitchLerpOn`, `PitchLerpOff`, `BankLerp`, `UpDownMult` (Free Movement Lerp Values) | 10, 10, 10, 1 | Flying/swimming |
| `states` (Limits ▸ States) | | States using this set |
| `stances` (Limits ▸ Stances) | | Stances using this set. Empty = "no stance requirement" |
| `Speeds` (`List<MSpeed>`) | one "SpeedName" | Index 1 = first element |

Inspector hint: "For [In Place] animations <Not Root Motion>, Increase [Position] and [Rotation] values for each Speed Set".

### MSpeed (one speed row)

| Field (label) | Meaning |
|---|---|
| `name` | e.g. Walk / Trot / Run |
| `Vertical` (**Vertical Speed**) | Multiplier for the Animator `Vertical` (1 = walk blend, 2 = trot, 3 = run by convention) and sent to `VerticalRaw` |
| `position` (**Position**) + `lerpPosAnim` (**A**) + `lerpPosition` (**L**) | Additive position speed (in-place animations), Animator lerp, position lerp |
| `rotation` (**Rotation**) + `lerpRotAnim` (**L**) | Additive turn speed |
| `animator` (**Animator**) + `lerpAnimator` (**L**) | Animator playback speed |
| `strafeSpeed` (**Strafe**) + `lerpStrafe` (**L**) | Strafe movement speed |

### Which set is active

`State.SetSpeed()` runs on State enter and on every Stance change. The State's sets are sorted so sets **with stances come first**; then:
- Default stance (ID 0): first set with **no** stances.
- Other stance: first set whose `stances` contains it, else the first set with no stances.
- No match: a custom one-speed set named after the State (speed = 1 × current Vertical) and `CustomSpeed = true` (speed changes ignored).

So a "Crouch" speed set = `states: Idle, Locomotion` + `stances: Crouch`. The Default Stance **must have ID 0** for the "no stance" rule to work.

### Speed API (`MAnimal`)

| Member | Notes |
|---|---|
| `SpeedUp()`, `SpeedDown()` | ±1, clamped to 1..TopIndex |
| `Speed_CurrentIndex_Set(int)` / `(IntVar)` | 1-based |
| `Speed_SetTopIndex(int)` / `(string set, int)` | |
| `SpeedSet_Set_Active(string set, int index)` / `(string set, string speedName)` | |
| `Speed_Lock(bool)`, `Speed_Lock(string set, bool)`, `Speed_Lock(string set, bool, int lockIndex)`, `SpeedSet_Lock(string)`, `SpeedSet_Unlock(string)` | |
| `Speed_Update_Current()` | Re-apply the current index |
| `MSpeedSet SpeedSet_Get(string)`, `MSpeed Speed_GetModifier(string set, int index)` | `index` is 1-based (1 = first speed). Out of range or unknown set returns `MSpeed.Default` |
| `Sprint` / `SetSprint(bool)`, `UseSprint` / `CanSprint` | Sprint needs movement, an unlocked set and a State that allows sprint |
| Properties: `CurrentSpeedSet`, `CurrentSpeedIndex`, `CurrentSpeedModifier`, `speedSets`, `CustomSpeed` | |
| Events: `OnSpeedChange` (`SpeedModifierEvent`, MSpeed), `OnEnterExitSpeeds` (`OnEnterExitSpeed`: `SpeedSet` name, `SpeedIndex`, enter/exit events) | |

Wire speed inputs as MInputLink events → `MAnimal.SpeedUp()` / `SpeedDown()` / `Speed_CurrentIndex_Set(int)`. Reaction: "Malbers/Animal/Speeds" (`SpeedReaction`); condition "Animal/Speeds" (`C2_AnimalSpeed`).

### Modes and speed

While a Mode plays, the Ability's `MultiplierPosition/Rotation` scale the additive speed and `AdditivePosition/Rotation` add to it; without the Mode's **Allow Movement / Allow Rotation** the character does not move/turn from input during the Mode. Set `MultiplierPosition = 0` on root-motion attacks so walk speed does not slide the character.
