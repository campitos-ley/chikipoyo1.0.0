# Animator Setup for Modes, Attack Windows and Stances

## Layer layout

- **Base Layer (index 0) = States only.** A `ModeBehaviour` on layer 0 logs `Mode Behaviours can't be on the Base Layer...` every time it enters.
- Modes live on extra layers. Shipped examples:
  - Human (`Animal Controller/Super Item/AC Human v6.controller`, `Common/Human Anims/AC Human v5.controller`): `States`, `Left Arm Pose`, `Right Arm Pose`, `Mode (Left Arm)`, `Mode (Right Arm)`, `Mode (Both Arms)`, `Modes (Full Body)`, `Mode (Upper Body)`.
  - Wolf Lite (`Animal Controller/Wolf Lite/Animations/Wolf Lite Animal v2.controller`): `States`, `Modes`, `Additive`, `UpperBody`.
- Each Mode layer needs a default state named exactly **`Empty`** (no clip). `ModeBehaviour` calls `animator.Play("Empty")` / `CrossFade("Empty")` on the layer when it must evict a Mode (another Mode started on a different layer, or a stranded No-Exit state). Animator Tools ▸ Modes ▸ with the layer root selected ▸ "*New Default Empty Animation State".
- Full-body attacks: Override layer, weight 1, avatar mask none. Upper-body actions: layer with an upper-body mask so locomotion continues (pair with the Ability's **Allow Movement** on the Mode).
- Optional `ModeLayer` int parameter: the layer index of the playing Mode (0 = none). Tooltip suggests `Any State → Empty` with `ModeLayer != 0` and `ModeLayer != <this layer>` on layers that should clear themselves.

## Fastest start: Add Mode Animations

Select one or more FBX files or AnimationClips in the Project window ▸ right-click ▸ **Malbers Animations ▸ Add Mode Animations** (`Assets/Malbers Animations/Add Mode Animations`). The window lists every clip found (preview clips skipped, duplicates removed; drag more in, `x` removes one).

| Field | Meaning |
|---|---|
| `Animal` | Scene character with an MAnimal and an Animator Controller |
| Mode ID | The Mode the clips become Abilities of |
| `Layer` | Animator layer that receives the states (use a Mode layer, never the Base Layer) |
| `Sub-State Machine` | An existing one, or `[Create New: <Mode>]` (offered only when no sub-state machine already has the Mode's name) |

| Button | Result |
|---|---|
| **Set up Mode in Tools** | Creates one animation state per clip, then opens Animator Tools on the **Modes** tab with Animal, Controller and Mode filled in, so you can run the steps below by hand |
| **Auto Setup Mode** | Creates the states and runs the same pipeline as **Set Everything** (entry and exit transitions, `ModeBehaviour`s, Mode and Abilities on the MAnimal) without opening Animator Tools, then shows the new sub-state machine in the Animator window |

## Per-ability states (what Animator Tools ▸ Modes creates)

Open `Tools ▸ Malbers Animations ▸ Animator Tools` ▸ **Modes** tab. Assign Animal and Controller; set **Mode**; select Animator states in the Animator window. The ability index is read from an existing entry transition, or assigned after the Mode's highest existing index.

| Button / toggle | Result |
|---|---|
| **Entry Transitions** (+ duration field) | For each selected state: `Any State → state`, `hasExitTime = false`, conditions `ModeOn` (If) + `Mode Equals ID*1000+Index`. Adds a `ModeBehaviour` (ModeID set). If **Ignore Exit** is on, the behaviour gets `NoExitTransitions = true` and the slider's `ExitTime` |
| **Add Loop Transition** | Also adds self-transition "Loop": `ModeStatus Equals -1`, exit time 0.7, duration 0.25, offset 0.15 |
| **Exit Transitions** (+ duration) | `Exit`: exit transition, has exit time 0.8, no conditions. `Interrupted [N]`: `Mode NotEqual ID*1000+Index`, no exit time, interruption source None. Disabled when **Ignore Exit** is on |
| "Adds Mode and Abilities to [Animal]" | Adds the Mode (if missing: Allow Rotation/Movement true, Default index 0, **Active index 0**) and one Ability per selected state (Name = state name). Renames the states |
| **Set Everything** | Entry + Exit (unless Ignore Exit) + Mode/Abilities |
| "*New Mode Transitions. <Check Any>" (sub-state machine selected) | `Any State → sub-state machine` with `ModeOn` + `Mode Greater ID*1000` + `Mode Less ID*1000+1000`, plus a state-machine exit |
| "[Action] Abilities ID" | Opens the ID window on the Actions page (MAction IDs) |

Required parameters can be added with the **P** (required) and **p** (optional) buttons at the top of Animator Tools; they use the parameter names set on the window's Animal.

### Hand-made transitions (equivalent)

| From → To | Conditions | Settings |
|---|---|---|
| Any State → ability state | `ModeOn` (trigger) + `Mode == ID*1000+Index` | No exit time, "Can Transition To Self" as needed |
| ability → Exit (normal end) | none | Has Exit Time (~0.8) |
| ability → Exit ("Interrupted") | `Mode != ID*1000+Index` (or `ModeStatus == -2`) | No exit time. Interruption Source *Next State* is what the "Preparing Mode failed" hint asks for when another mode can pre-empt |
| ability → itself (loop) | `ModeStatus == -1` | For Charged / Toggle / Forever / ActiveByTime loops |
| ability A → ability B (in-mode hand-off) | `Mode == ID*1000+B` (+ `ModeStatus == A` if you need to disambiguate) | Used with Ability ▸ Limits ▸ **TransitionFrom** or `ModeBehaviour.ExitAbility` |
| mirrored ability | `Mode == -(ID*1000+Index)` | Triggered by a negative ability index |

## ModeBehaviour (Add Behaviour ▸ "Mode Behavior")

`MalbersAnimations.Controller.ModeBehaviour : StateMachineBehaviour`. Its inspector lists every transition entering the state and warns when a `Mode` condition's ID does not match the behaviour's ModeID (rows can be deleted from there).

| Field | Default | Meaning |
|---|---|---|
| `ModeID` | — | Required. Must be on the MAnimal |
| `EnterMode` | true | "Calls 'Animation Tag Enter' on the Modes" |
| `ExitMode` | true | "Calls 'Animation Tag Exit' on the Modes" |
| `OnModeUpdate` | true | "Calls 'OnModeUpdate' on the Modes" — without it, charge logic, Interrupt/Exit Conditions and modifiers' `OnModeMove` do not run |
| `ExitAbility` | -1 | "Next Ability to do on the Mode... E.g. If the wolf is in the Ability SIT, and you activate the HOWL; When HOWL finish you can play again SIT right after". On exit, `TryActivate(ExitAbility)` then `AnimationTagEnter(0)`, `ModeStatus = exiting index`. Skipped when the exiting ability was interrupted by input release and the next one is `Charged` |
| `NoExitTransitions` | false | Auto-exit at `ExitTime`; "The Mode Layer needs a Transition to an Empty Animator State from Any State. Conditions: Mode = 0 ModeStatus = 0" |
| `ExitTime` | 0.95 | Normalized time for the auto-exit |

Runtime rules:
- `OnStateEnter` skips `AnimationTagEnter` while `ModeStatus == -1` (loop re-entering itself).
- `OnStateExit` ignores self-transitions (current or next state is the same state).
- `OnStateMove` writes `animal.ModeTime = stateInfo.normalizedTime` — **ComboManager timing depends on this**.
- If a different Mode is playing on another layer, this layer plays `Empty` ("Mode Exit By Different Layer").
- Charged/Forever abilities never auto-exit through NoExitTransitions unless `ModeStatus == -2`.

### The "No Exit Transitions" pitfall

A NoExitTransitions state has **no outgoing transition**. At `ExitTime` it runs the exit logic and sets `ModeStatus = 0` (+ `ModeOn`), opening the window for `Any State → Empty (Mode == 0 && ModeStatus == 0)`. If the next Mode is prepared in the **same frame** (queued input, a Mode End listener, a forced item action), `Mode` is non-zero before the Animator ever evaluates that window and the old state would stay current forever — full-body layer frozen on the last pose while the base layer idles. Current versions detect this (`LeftBehindOnLayer`) and cross-fade to `Empty` over 0.2 s, logging "left behind on Layer". Still:
- Always add the `Any State → Empty` transition (`Mode Equals 0`, `ModeStatus Equals 0`) on layers using NoExitTransitions.
- Prefer explicit Exit + Interrupted transitions for anything that is chained quickly (combos, forced actions).
- Diagnosing: inspect each layer's current state and normalized time; a Mode layer sitting on a non-looping clip at normalized time > 1 with `Mode != 0` is the signature.

## Attack windows (hit detection)

`AttackTriggerBehaviour` (Add Behaviour ▸ "Attack Trigger") and `AttackTriggers_Behaviour` ("Attack Triggers", a list of `AttacksBehavior` rows). Both find every `IMDamagerSet` on the Animator's GameObject (`MAnimal`, `MWeaponManager`, `SuperItemManager`) and call `ActivateDamager(id, profile)`.

| Field | Default | Meaning |
|---|---|---|
| `AttackTrigger` | 1 | "0: Disable All Attack Triggers / -1: Enable All Attack Triggers / x: Enable the Attack Trigger by its index" (matches `MAttackTrigger`/`MDamager` **Index**, default 1) |
| `Profile` | 0 | Damager profile index (0 = default) |
| `AttackActivation` | (0.3, 0.6) | Normalized range: ON at min, OFF at max (`normalizedTime % 1`) |

- MAnimal's implementation collects `IMDamager` components in its children at Awake (`UpdateDamagerSet()` re-scans — call it after adding weapons at runtime). It ignores calls while the animal is Sleep or disabled.
- Triggers are forced OFF on state exit if the window never closed.
- `DamagerAnimationStart/End(hash)` notify weapon managers; MAnimal's are empty.
- Damage values, profiles, hit layers and reactions: `malbers-ac-damage-stats`. Weapons/items: `malbers-ac-super-item`.

## Stances in the Animator

- Parameters `Stance` and `LastStance` (int, optional). Changing Stance also fires `StateOn` and writes `LastState`, so the active State's sub-state machine re-evaluates.
- Stance animations belong to the **State** (Base Layer, inside the State's sub-state machine) and must carry the **State's tag**.
- Animator Tools ▸ **Stances** tab ("[Start] Transition from <Entry>" / "<AnyState>"):
  - Entry → state: `Stance == ID` (+ `LastStance == ID`), sets the state tag to the chosen State name.
  - Any State → state: `StateOn` + `State == StateID` + `Stance == StanceID` (+ `LastStance`), duration 0.2, no exit time.

## Other behaviours you will meet on Mode states

- `ModifierBehaviour`: applies an `AnimalModifier` on enter / exit / at a normalized `Time`.
- `EffectBehaviour`, `DamageableBehaviour`, `AllowExitBehaviour`, `SetStateStatusBehaviour`, `StateExitBehaviour` (State-side helpers; see `creating-animal-states`).
