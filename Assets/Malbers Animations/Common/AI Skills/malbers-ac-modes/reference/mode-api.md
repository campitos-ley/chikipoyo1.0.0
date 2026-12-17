# Mode API Reference

Source: `Assets/Malbers Animations/Common/Scripts/Animal Controller/Modes/Mode.cs` (classes `Mode`, `Ability`, `ModeProperties`, enum `AbilityStatus`), `MAnimalCallBacks.cs` / `MAnimalVariables.cs` (MAnimal side). Namespace `MalbersAnimations.Controller`. `Mode` and `Ability` are `[Serializable]` plain classes living in `MAnimal.modes` (not ScriptableObjects, not cloned — each prefab instance owns its list).

## Mode — inspector fields (MAnimal ▸ Modes tab)

Tabs: **General / Abilities / Events / Reactions**. List row shows Active toggle, ID, priority (`Pri`), and in Play Mode a green **Test** button (calls `Mode_Activate(ModeID)` = random ability).

| Field (label) | Type / default | Notes |
|---|---|---|
| `ID` | `ModeID` | Required. Rows with no ID are skipped at Awake |
| `Input` | string | Input name connected through the animal's `IInputSource` (MInputLink / Malbers Input). Press → `ActivatebyInput(true)` |
| `active` (Active) | bool, true | `Active` property = `active && TemporalActivation > 0` |
| `ignoreLowerModes` (**Ignore Lower**) | false | "It will play this mode even if another Lower Priority Mode is playing" |
| `forceIgnorePriority` (Force Ignore Priority) | true | "When Calling Force Mode it will ignore other modes priority" |
| `hasCoolDown` (Has Cool Down) | false | "If this is set to false then the animations needs to finish before activating a new Ability" |
| `CoolDown` | FloatReference 0 | Only shown when Has Cool Down. Added to the ability's `CoolDown` |
| `allowRotation` / `allowMovement` | false | Additive rotation/movement while playing (Animator Tools creates modes with both true) |
| `modifier` (**Modifier**) | `ModeModifier` | Mode-level modifier. `OnModeEnter` runs on every activation attempt, before resolving the ability |
| `m_Source` | AudioSource | Global audio source for ability clips |
| `EnterConditions` / `InterruptConditions` / `ExitConditions` | `Conditions2` | Enter: checked last in TryActivate. Interrupt: evaluated every frame while playing → `Interrupt()`. Exit: every frame → `Reset(); Exit();` |
| `m_AbilityIndex` (**Active**) | IntReference **-99** | "if set to -99 it will Play a Random Ability / if set to 0 it wont play anything" |
| `DefaultIndex` (**Default**) | IntReference 0 | Index restored on exit when **R** (`ResetToDefault`) is on; also the fallback when a found ability is disabled |
| `ResetToDefault` (**R** button) | false | Reset Active index to Default when exiting (not while the input is still held) |
| `ActiveAbilityConditions` | `List<Conditions2Int>` | "Conditions to override the Active Ability when called Mode_Activate(). First True Condition wins" |
| `Abilities` | `List<Ability>` | |
| Events tab | `OnEnterMode`, `OnExitMode`, `OnModeEnabled`, `OnModeDisabled` (UnityEvent), `OnAbilityIndex` (IntEvent) | Labels "On [Mode] Enter" etc. |
| Reactions tab | `OnEnterReaction`, `OnExitReaction`, `OnEnabledReaction`, `OnDisabledReaction` (`Reaction2`) | |

Play-Mode read-outs (General tab): *Playing Mode*, *Mode [X] Input*, *In CoolDown*, *Temporal Activation*, each *Ability [X] Input*. Abilities tab has **Interrupt** and **Stop** buttons.

### Mode — runtime members (public unless noted)

| Member | Notes |
|---|---|
| `bool Active {get;set;}` / `SetActive(bool)` / `Enable()` / `Disable()` | `Disable()` interrupts a playing non-PlayOnce ability; PlayOnce is allowed to finish |
| `int TemporalActivation` / `Enable_Temporal()` / `Disable_Temporal()` / `Enable_Temporal(bool)` / `Reset_Temporal()` | Counter (starts at 1). Mode is active only while > 0. Each call also clears the Mode input |
| `int Priority {get;set;}` | Set at Awake: `modes.Count - listIndex` (top = highest) |
| `bool PlayingMode` / `Playing` | True after `AnimationTagEnter` |
| `bool InCoolDown`, `bool HasCoolDown`, `float ActivationTime` | |
| `bool IgnoreLowerModes`, `AllowRotation`, `AllowMovement` | |
| `int AbilityIndex {get;set;}` / `SetAbilityIndex(int)` | Setting invokes `OnAbilityIndex` |
| `Ability ActiveAbility`, `int LastAbilityIndex` | |
| `bool InputValue` / `SetInputValue(bool)` | Also adds/removes the mode from `animal.ModeQueueInput` (retried on State/Stance changes) |
| `float ChargeValue` | Current charge (also sent to `ModePower`) |
| `int LayerIndex` | Animator layer that entered the ability |
| `bool JustEnter` | True for one frame after enter |
| `MAnimal Animal` | |
| `bool TryActivate()` / `TryActivate(int index)` / `TryActivate(int index, AbilityStatus status, float time = 0, float charge = 0)` / `TryActivate(Ability)` | All `virtual` |
| `bool ForceActivate()` / `ForceActivate(int abilityIndex)` / `ForceActivate(int abilityIndex, AbilityStatus status, float time = 0, float charge = 0)` | See "Force" below |
| `void Interrupt()` | Only if this is the active mode → `animal.Mode_Interrupt()` |
| `virtual void Reset()` / `virtual void Exit(bool forced = false)` | Low level; prefer `Mode_Interrupt`/`Mode_Stop` |
| `void ActivatebyInput(bool)` / `void ActivateAbilitybyInput(Ability, bool)` | What input and `Mode_Pin_Input` call |
| `Ability GetAbility(int)` / `GetAbility(string name)` / `GetCachedAbility(int)` (uses `Mathf.Abs`) / `HasAbilityIndex(int)` / `GetTryAbility(int)` | |
| `bool StateCanInterrupt(StateID, Ability = null)` / `StanceCanInterrupt(StanceID, Ability = null)` | True when the ability's Limits reject that State/Stance |
| `SetAllAbilityInputs(bool)`, `ResetAbilityIndex()` | |
| `internal void Debugging(string, string color = "white")` | Internal — not callable from your assembly |

## Ability — fields

Ability tabs: **General / Status / Limits / Audio / Events**. Header shows "[Name] Combined Index → ..." .

| Field | Default | Notes |
|---|---|---|
| `active` | true | `Active` property |
| `Name` | | Visual only (used by `GetAbility(string)`, `Mode_Ability_Enable(string)`, combo popups) |
| `Index` | 0 | Unique in the Mode, 1..999 |
| `Input` | StringReference | "Unique Input to play for each Ability" — per-ability input (`ActivateAbilitybyInput`) |
| `modifier` | `ModeModifier` | "Local Mode Modifier to Add to the Ability" (runs after validation) |
| `Limits` | `ModeProperties` | see below |
| `Status` | `PlayOnce` | `AbilityStatus` |
| `abilityTime` (Charge Time / Ability Time) | 3 | Seconds for `ActiveByTime`; charge duration for `Charged` (0 = no charge logic, plain hold) |
| `ChargeCurve`, `ChargeValue` (1), `Release` (false) | | Charged only: `ModePower = curve(t/ChargeTime) * ChargeValue`; `Release` = auto-interrupt when fully charged |
| `MultiplierPosition` / `MultiplierRotation` | 1 | Multiply Additive speed while playing (0 = pure root motion) |
| `AdditivePosition` / `AdditiveRotation` | 0 | Extra additive speed while playing |
| `IgnoreGrounded`, `IgnoreGravity`, `NoYMovement` | false | |
| `Persistent` | false | "No other State is allow to be Activated" while playing |
| `IncludeInRandom` | true | Part of the `-99` random bag |
| `OverrideCapsule` | `CapsuleColliderPreset` | Main capsule override while playing; restored on exit. **C** button copies the current capsule into the preset |
| `CoolDown` | 0 | Added to the Mode cooldown |
| `audioClip`, `ClipDelay`, `audioSource`, `m_stopAudio` (true) | | Audio tab |
| `OnEnter`, `OnExit` (UnityEvent), `OnCharged` (FloatEvent), `ReactEnter`, `ReactExit` (`[SerializeReference] Reaction`) | | Events tab |

### ModeProperties (Ability ▸ Limits)

| Field | Semantics |
|---|---|
| `states` (`IDListCheck<StateID>`) | Include/Exclude toggle. Empty = allowed in every State. Checked on activation and on every State change (rejected ⇒ `Mode_Interrupt`) |
| `stances` (`IDListCheck<StanceID>`) | Same for Stances |
| `TransitionFrom` (`List<int>`) | "Modes can transition from other abilities inside the same mode. E.g Seat -> Lie -> Sleep". While this Mode plays ability A, an ability listing A may start; `ModeStatus` is set to A so the Animator can transition A→B |
| `AbilityCondition` (`Conditions2`) | Must be true to activate |
| `InterruptCondition` (`Conditions2`) | True ⇒ interrupt while playing |

Button: "Copy these limits to all other Abilities".

## AbilityStatus → ModeStatus written at enter

| Status | ModeStatus at `[ANIM-ENTER]` | Cooldown starts | Ends by |
|---|---|---|---|
| PlayOnce (0) | `1` | on enter | animation exit |
| Charged (1) | `-1` | on exit | input release (`Mode_Interrupt`), or `Release` at full charge |
| ActiveByTime (2) | `-1` | on exit | coroutine after `AbilityTime` → `ModeStatus 0` + `Mode_Interrupt` |
| Toggle (3) | `-1` | on exit | next activation of same ability → `Mode_Interrupt` ("Toggle Off") |
| Forever (4) | `-1` | on exit | `Mode_Stop()` / `Mode_Interrupt()` |

Other ModeStatus values: `0` available / exiting (`Int_ID.Available`), `-2` interrupted (`Int_ID.Interrupted`), previous ability index during a `TransitionFrom` hand-off or a `ModeBehaviour.ExitAbility` hand-off.

## MAnimal — Mode API

| Signature | Behaviour |
|---|---|
| `Mode Mode_Get(ModeID)` / `Mode_Get(int)` | Dictionary lookup |
| `bool HasMode(ModeID)` / `HasMode(int)` | |
| `void Mode_Activate(ModeID)` | Random ability (`-99`) |
| `void Mode_Activate(ModeID, int ability)` / `Mode_Activate(int modeID, int ability)` | `TryActivate`. Unknown ID ⇒ warning "You are trying to Activate a Mode but here's no Mode with the ID or is Disabled: X" |
| `void Mode_Activate(int combined)` | `4002` ⇒ mode 4, ability 2. A value under 1000 is a bare mode id and plays a random ability (`4` ⇒ mode 4, ability `-99`) |
| `void Mode_Activate(int modeID, int ability, AbilityStatus)` | **Permanently** changes that ability's `Status`, then tries |
| `void Mode_Activate_By_Input(ModeID, bool)` | Simulates the Mode input |
| `bool Mode_TryActivate(int modeID, int ability = -99)` | Returns success |
| `bool Mode_TryActivate(int modeID, int ability, AbilityStatus, float time = 0)` | Sets the ability Status (and time) then tries |
| `bool Mode_ForceActivate(ModeID, int ability)` / `(int, int)` | Exits the playing mode (forced, no Animator reset), then `TryActivate`. Still checks State/Stance limits, conditions, and this Mode's own cooldown; skips priority when `Force Ignore Priority` |
| `void Mode_ForceActivate(ModeID)` | Random ability (`-99`), like `Mode_Activate(ModeID)` |
| `void Mode_ForceActivate(int combined)` | `4002` style. A value under 1000 is a bare mode id and plays a random ability |
| `bool Mode_ForceActivate(int id, int ability, AbilityStatus, float time = 0)` / `(..., float time = 0, float power = 0)` | Normal (non-forced) Exit of the playing mode, clears this Mode's cooldown, sets status/time/charge. `power` goes to `ModePower` |
| `void Mode_Interrupt()` | If playing: `Mode = 0`, `ModeStatus = -2`, reset `ModeOn`. Animator exits through the Interrupted transition |
| `void Mode_Interrupt_Forced()` | `Mode = 0`, `ModeStatus = 0` (the Empty-window values) |
| `void Mode_Stop()` / `Mode_Stop(bool resetModeStatus)` | Clears input, `Reset()`, interrupt, `ActiveMode = null` |
| `Mode_Enable/Disable(ModeID|int|string)`, `Mode_Enable_All()`, `Mode_Disable_All()`, `Mode_Enable_Temporal`, `Mode_Disable_Temporal` | `string` versions match by `mod.Contains(ModeName)` |
| `Mode_Ability_Enable(int modeID, int ability, bool)` → bool, `Mode_Ability_Enable/Disable(string name)`, `Mode_Ability_Enable/Disable(int combined)` | |
| `Ability Mode_AbilitybyName(string)`, `Mode_AbilitybyIndexCombined(int)` | |
| `Mode_ActiveAbilityIndex(int mode, int ability)` | Sets Active index |
| `Mode_SetPower(float)` | Writes `ModePower` |
| Pin API (UnityEvent friendly): `Mode_Pin(ModeID)`, `Mode_Pin_Ability(int)`, `Mode_Pin_Input(bool)`, `Mode_Pin_Activate()`, `Mode_Pin_AbilityActivate(int)`, `Mode_Pin_Status(int)`, `Mode_Pin_Time(float)`, `Mode_Pin_Enable(bool)`, `Mode_Pin_Ability_Enable/Disable(int)`; property `Pin_Mode` | The shipped Human prefabs wire input rows as `Mode_Pin` + `Mode_Pin_Ability` + `Mode_Pin_Input` |

Properties: `IsPlayingMode`, `IsPreparingMode` (internal set), `ActiveMode` (internal set), `LastMode`, `ActiveModeID`, `ModeAbility` (combined int, = `Mode` param), `ModeStatus`, `ModePower`, `ModeTime` (normalized time of the playing Mode state, written by `ModeBehaviour`), `ModeLayer`, `ModeActivationTime`, `ForcingMode`, `Mode_IgnoreGravity`, `Mode_IgnoreGrounded`, `Mode_PersistentState`, `Mode_Multiplier_Pos/Rot`, `Mode_Additive_Pos/Rot`, `StartWithMode` (IntReference, combined; `x000` ⇒ random), `ModeQueueInput`, `AbilityQueueInput`.

Events: `Int2Event OnModeStart`, `Int2Event OnModeEnd` (modeID, abilityIndex); C# `Action<int,int> ModeStart`, `ModeEnd`. States receive `State.OnModeStart(Mode)` / `State.OnModeEnd(Mode)` (virtual, for custom states).

## Activation pipeline (Mode.TryActivate(Ability)), in order

1. Mode not Active → "Failed to play. Mode Disabled. Temporal Deactivation [n]".
2. Active State `NoModes` → "...state won't allow it. (No Modes is set to True)".
3. Ability null → "Skip Ability is [NULL] Index is n."
4. `IsPreparingMode` → "Failed to play. Its already preparing another Mode [Skip] [t]"; if the pending one is older than 0.1 s it is interrupted.
5. Ability disabled → "Failed. <Disabled>"; Ability Condition → "Failed. Ability Condition not met".
6. Limits: "Failed. The Current State [X] won't allow it" / "...Current Stance [X] won't allow it".
7. **Same Mode playing**: same ability + Toggle ⇒ toggle off; `TransitionFrom` match ⇒ hand-off; `!HasCoolDown` ⇒ "Ability [X] needs to finish"; `InCoolDown` ⇒ "Ability [X] is in cooldown"; else restart.
8. **Other Mode playing**: higher priority + Ignore Lower ⇒ exit it; else if it has no cooldown or is in cooldown ⇒ "[X] needs to finish the current ability"; else exit it.
9. Not playing: last Mode with Ignore Lower + higher priority still in cooldown ⇒ reject; this Mode in cooldown ⇒ "is still in Long Cooldown".
10. `EnterConditions` ⇒ "Enter Conditions Failed".
11. `PreActivate`: set ActiveAbility, write Animator params (`[PREPARED]`), ability modifier `OnModeEnter`, capsule override, force Charged input on, schedule audio.

Before step 1, `GetTryAbility(index)` resolves the index: sets `AbilityIndex`, applies the first true `ActiveAbilityConditions`, calls the Mode-level `modifier.OnModeEnter` (may rewrite the index), `0` ⇒ null, `-99` ⇒ next ability from the shuffled random bag.

## Event order

Enter (`Mode.AnimationTagEnter`, from `ModeBehaviour.OnStateEnter` on a non-Base layer): `PlayingMode = true` → `animal.ActiveMode = this` (⇒ `OnModeStart`, `ModeStart`, `State.OnModeStart`) → sleep states from **Sleep From Mode** → `Ability.OnEnter` → `Ability.ReactEnter` → `Mode.OnEnterMode` → `Mode.OnEnterReaction` → set ModeStatus → Charged-with-released-input interrupt check.

Exit (`Mode.AnimationTagExit`): cooldown (non-PlayOnce) → `Reset()` (modifiers `OnModeExit`, capsule restore, ability input off, Default index if **R**) → `Exit()` (`ModeTime/Mode/ModeStatus = 0`, `ActiveMode = null` ⇒ `OnModeEnd`, `ModeEnd`, `State.OnModeEnd`) → `OnExitMode` → `OnExitReaction` → `Ability.OnExit` → `Ability.ReactExit` → optional `ExitAbility` hand-off, or re-activation if the Mode/Ability input is still held.

Events fire on animation enter/exit — **not** on `TryActivate`. A missing Animator transition means no events at all.

## Console messages (with MAnimal ▸ Debug ▸ Modes and `MALBERS_DEBUG`)

Prefix: `[<Animal>] → Mode [<ModeID>] - `. Key ones:

| Message | Meaning |
|---|---|
| `[Try Activate] by Input [X]` | Mode input pressed |
| `[PREPARED] Ability: [Name] [1002]. <reason>` | Animator params written |
| `[ANIM-ENTER] Ability: [Name] [2] Status: [PlayOnce]` | ModeBehaviour entered |
| `[ANIM-EXIT] Ability: [Name] Status: [Mode Reset] ...` / `[Exit to another Ability]` / `[Skip Exit Logic] ...` | Exit handling |
| `[INTERRUPTED] Ability: [X] Status: [Input Released]` / `[Toggle Off]` / `[Time elapsed]` | |
| `[FORCED ACTIVATE] Next Ability:[n]` / `[FORCED] Next Ability:[n]` | Force paths |
| `[FORCED ACTIVATE] Ability:[n] rejected after the forced exit → Animator Mode parameters reset` | Force failed its checks; Animator sent back to Empty |
| `Active ability changed to n` | An Active Ability Condition picked the index |
| `Input Axis Mode Modifier Set Index to [Name - n]` | ModifierInputAxis |
| `Enable Temporal ++: n` / `Disable Temporal--: [n]` | Temporal counter |
| `Preparing Mode [n] timed out. The Animator never entered its state → Mode parameters reset` | 0.5 s watchdog: transition missing |
| `Preparing Mode failed, Resetting [Is Preparing Mode]. Make sure your ability transitions are set to Interrupt Source -> Next State` | A mode state exited while another was preparing |
| `Mode Exit By Different Layer...` | A new Mode started on another layer; this layer plays `Empty` |
| `Mode [X] left behind on Layer [n]. Its [Any State → Empty] exit was taken by [Mode:..] [ModeStatus:..] → forced to [Empty]` | No-Exit-Transitions rescue fired |

Always printed (no debug toggle): `Mode Behaviours can't be on the Base Layer. Please check the Animator of [X] and remove the Mode Behaviour from the Base Layer` (error), `Mode behaviour needs an ID`, `There's no [X] mode on your character`, `There's a Mode behaviour without an ID. Please check all your Mode Animations states.`, and the `Mode_Activate` "no Mode with the ID" warning.
