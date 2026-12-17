# Combos: ComboManager, Combo, ComboSequence, ComboSet, ComboReaction

Source: `Animal Controller/ComboManager.cs`, `ComboSet.cs`, `ComboReaction.cs` (namespace `MalbersAnimations.Controller`; `ComboReaction` in `MalbersAnimations.Reactions`).

## Mental model

A **Combo** is a graph of abilities of ONE Mode (e.g. `Attack1`). Each **ComboSequence** row says: *"if the Mode is currently playing ability `PreviewsAbility` (Required Ability) and the player presses branch `Branch` while the animation's normalized time is inside `Activation`, play ability `Ability` (Play Ability)"*. Rows with `PreviewsAbility == 0` are **starters** (green in the inspector). A **Branch** is an input id (e.g. 0 = light attack button, 1 = heavy). A row with **Finisher** ends the combo; **Restarter** lets a finisher chain straight back into a starter.

The manager plays each step through the Mode system (`TryActivate` for starters, `Mode_ForceActivate` for continuations) and reads timing from `animal.ModeTime` (written by the state's `ModeBehaviour`). It listens to `animal.OnModeEnd` to detect "finished" vs "incomplete (interrupted)".

## ComboManager (component, `Malbers/Animal Controller/Combo Manager`, `[DefaultExecutionOrder(3000)]`)

Inspector description: "Use Modes to make combos. Activate using ComboManager.Play(int Branch) Branches are the different Inputs Values".

| Field | Default | Notes |
|---|---|---|
| `animal` | | Required (auto-found) |
| `ActiveComboIndex` (**Active Combo [name]**) | 0 | Which combo in `combos` plays; `-1` = none |
| `Branch` | 0 | "Current Branch ID for the Combo Sequence" |
| `DisableOnSleep` | true | Block while `animal.Sleep` |
| `DisableOnLockInput` | true | Block while `animal.LockInput`. **Turn off for riders** (mounting sets the rider to Sleep, which also locks input) |
| `ComboConditions` (Conditions2) | | Must be true to play |
| `combos` (`List<Combo>`) | | Inline combos |
| `comboAssets` (`List<ComboSet>`) | | Shared assets cloned into this manager at runtime |
| `debug` | false | Debug icon; logs `[Animal] - [Combo - Name] - ...` |

Public API:

| Member | Notes |
|---|---|
| `void Play()` / `bool TryPlay()` | Use current `Branch` |
| `void Play(int branch)` / `bool TryPlay(int branch)` | Wire input rows here (UnityEvent friendly `Play(int)`) |
| `void SetBranch(int)` | |
| `void SetActiveCombo(int index)` / `(ModeID)` / `(ComboSet)` / `(IntVar)` / `(string name)` | `ModeID` picks the first combo of that Mode valid in the current State; `null`/`-1` disables combos |
| `void Restart()` | Resets progress, invokes `OnComboRestart` |
| `Combo_Enable(int|string)`, `Combo_Disable(int|string)`, `Combo_Enable(string, bool)` | Name match is case-insensitive |
| `ResetCoolDown(string comboName)` | |
| `List<Combo> LoadComboSet(ComboSet)` | Clone + append an asset (idempotent) |
| `Combo ActiveCombo`, `ComboSequence ActiveComboSequence`, `int ActiveComboSequenceIndex` (= `ModeID*1000 + Ability` of the last played step), `bool PlayingCombo` | Read-only state |
| `Action OnComboRestart`, `OnComboFinished`, `OnComboIncomplete` | C# callbacks |

`TryPlay` rejects (debug log in brackets): component disabled / inactive ("[Failed] Disabled or InactiveInHierarchy"), `ComboConditions` ("[Failed] Combo Conditions not met"), Sleep, LockInput, Timeline ("[Failed] Animal is in a Timeline"), no active combo ("[Failed] No Active Combo"), Mode disabled ("[Mode Disabled]"), a higher-priority *Ignore Lower* Mode in cooldown ("[Active Mode does not allow playing the combo]"), combo disabled ("[Disabled]"), combo cooldown ("[In CoolDown]"). While `animal.IsPreparingMode` it returns true and does nothing.

State-based variations: when the animal changes State, the manager switches to another combo **of the same Mode and same source** whose `States` list contains the new State (e.g. a ground combo and an air combo). Put State-limited variations **higher** in the list (the inspector shows a State icon as a reminder).

## Combo (per combo in the list)

| Field | Default | Notes |
|---|---|---|
| `active` | true | |
| `Mode` | ModeID | Must exist on the MAnimal, else error "Animal X does not have the mode Y. Please Add it to your character" |
| `Name` | "Combo1" | |
| `CoolDown` | 0 | After finish/interrupt, cannot play again until elapsed |
| `States` (`IDListCheck<StateID>`) | empty = any | "States the Combo can be played" |
| `DisableOnFinish` / `DisableOnInterrupt` | false | Disable the combo after a finisher / an incomplete run |
| `EnableOn` (`IDListCheck<StateID>`) | empty = never | Re-enable a disabled combo when one of these States activates (e.g. an aerial combo re-enabled on Idle/Locomotion) |
| `Sequence` (`List<ComboSequence>`) | | |
| `OnComboFinished`, `OnComboInterrupted` | IntEvent | Receive the sequence index |

## ComboSequence (a row)

Columns: **Index**, **Branch**, **Required Ability** (`PreviewsAbility`), **Play Ability** (`Ability`), **Finisher** (+ **R** = Restarter).

| Field | Default | Meaning |
|---|---|---|
| `PreviewsAbility` | 0 | Ability that must be playing. `0` = starter |
| `Ability` | 0 | Ability to play. Negative = mirrored |
| `Branch` | 0 | Which branch triggers it. `-1` = any branch |
| `Activation` (**Buffer Time**) | (0.3, 0.6) | Normalized time window of the *required* ability in which a press is accepted |
| `ActivationTime` (**Anim**) | 0.5 | If the press lands inside the window but before this time, it is **buffered** and plays exactly at this time; after it, plays immediately |
| `Finisher` | false | Combo ends when this step's Mode ends (`OnComboFinished`, cooldown starts) |
| `Restarter` | false | A finisher that accepts a new starter press after `FinisherTime` |
| `FinisherTime` | 0.5 | |
| `OnSequencePlay` | IntEvent | Receives `ModeID*1000 + Ability` |

Rules from the code:
- Starters play with `Mode.TryActivate` (full Mode rules: cooldown, priority, limits). Continuations use `Mode_ForceActivate` (cut the current ability).
- Continuations are searched **after** the current row in the list; a sequence row is usable once per run (`Used`).
- Presses outside `Activation` are ignored (no queuing). Buffered presses play at `ActivationTime`.
- If the combo's Mode is not the playing one, the press starts a starter.
- The Mode End of a step that is not the current one is ignored; when the current step's Mode ends without a follow-up it is an **incomplete** combo → `OnComboInterrupted`, `OnComboIncomplete`, `Restart()`.
- Timing uses `animal.ModeTime`. If the step's Animator state has no `ModeBehaviour` or `OnModeUpdate` is off, ModeTime never advances and only the starter plays.
- Continuations use the 2-int `Mode_ForceActivate`, which skips priority but **still fails while the Mode's own cooldown runs** ("still in Long Cooldown"). On combo Modes keep `Cool Down` and the abilities' `CoolDown` at 0 (or shorter than the earliest `Activation` time).

## ComboSet (asset, `Assets ▸ Create ▸ Malbers Animations ▸ Combo Set`)

Shareable combos for **one** ModeID, with per-State variations. Fields: `Mode`, `combos` (each variation is a `Combo`; the asset's Mode is stamped into every variation). Inspector: "Preview Character" (editor-only MAnimal used to show ability names in the sequence popups).

- Add to `ComboManager.comboAssets`, or play from code: `comboSet.Play(ComboManager manager, int branch)` / `Play(GameObject, int)` / `Play(Component, int)` (finds the manager in self/parents/children). The manager clones the asset per character, so shared assets never leak state.
- Shipped examples (Super Item demos): `Animal Controller/Super Item/Super Items/Assets/Combo_Melee.asset`, `Combo_Dagger_1.asset`, `Combo_Dual Melee_1.asset`, `Combo_Small_Axe.asset`, `Combo_Melee_Riding.asset`.

## ComboReaction (`Reaction`, menu "Malbers/Damage/Play Combo")

`Branch` field; `_TryReact` calls `ComboManager.Play(Branch)` on the target's ComboManager. Useful in `Reaction2` lists (input responses, AI tasks, damage responses).

## Wiring input

- MInputLink / Malbers Input row "Attack1" → On Input Down → `ComboManager.Play(int)` with branch 0; "Attack2" → `Play(1)`.
- Leave the Mode's own `Input` field **empty** when a ComboManager drives it, otherwise the Mode input fires a random/active ability on the same press.
- Items/weapons: the Super Item Combo processor drives `ComboSet`s — see `malbers-ac-super-item`.

## Debugging checklist

1. ComboManager debug icon on: expect `Sequence [i]: [1001] - Branch:[0]. Time: 0.00`, then `Sequence [j] [**Buffering**] - Branch:[0]. [0.35]` or the next `Sequence` line, then `Combo Finished`/`Incomplete ... [Restarting]`.
2. "Try Activate First Sequence (Mode) Failed. Check Mode Conditions" → the starter was rejected by the Mode; turn on the MAnimal Modes debug to see why.
3. Watch `ModeTime` in MAnimal ▸ Debug ▸ Mode while attacking; it must go 0→1 per step.
4. Check `PlayingCombo`, `ActiveComboSequence.Used` and the combo's cooldown if presses are ignored after the first run.
