---
name: malbers-ac-modes
description: Use when adding or debugging one-shot or held actions on a Malbers Animal Controller (AC) character in Unity — attacks, dodges/rolls, emotes/Actions (MAction IDs), charge attacks, block/parry, hit reactions, combos — or working with Mode, Ability, AbilityStatus, ModeID, ModeModifier (ModifierDodge, ModifierForce, ModifierIndexByState, ModifierInputAxis, ModifierByCondition, MAttackAligner, MDirectionalDamage), ModeBehaviour, ModeAligner2, ModeSequence, ComboManager, ComboSet, ComboReaction, AttackTriggerBehaviour, Stances (Stance, StanceID) or Speed Sets (MSpeedSet, MSpeed). Symptoms: "mode never plays", "Its already preparing another Mode", "needs to finish the current ability", "Mode Behaviours can't be on the Base Layer", character frozen on the last attack pose, combo drops presses, wrong dodge direction, stance or speed not changing. Covers Mode_TryActivate, Mode_ForceActivate, Mode_Interrupt, Mode_Stop and the Mode/ModeStatus/ModePower/ModeOn Animator setup.
---

# Animal Controller Modes, Combos, Stances and Speeds

## Overview

A **Mode** is an animation that plays *on top of* the active State (attack, dodge, emote, hit reaction). Each Mode (a `ModeID`, e.g. `Attack1` = 1, `Action` = 4, `Dodge` = 5) owns a list of **Abilities**; each Ability has an int **Index**. Activation writes one int to the Animator: **`Mode = ModeID * 1000 + AbilityIndex`** (Attack1 ability 2 → `1002`; Action "Eat" → `4002`), raises the `ModeOn` trigger and sets `ModeStatus`. A `ModeBehaviour` on the Animator state then reports back *"the animation really started / ended"* — the Mode is only **Playing** (and its events only fire) once that happens.

Core mental model:

```
Input / Mode_TryActivate / Zone / Reaction / ComboManager
   → Mode.TryActivate(ability)       checks: Active, State "No Modes", Ability Active + Conditions,
                                     Ability Limits (States/Stances), priority/cooldown, Enter Conditions
   → PreActivate  → Animator: Mode=ID*1000+Index, ModeOn trigger, ModeStatus   [PREPARED]   (IsPreparingMode = true)
   → ModeBehaviour.OnStateEnter → Mode.AnimationTagEnter  [ANIM-ENTER]  OnModeStart + Enter events (PlayingMode = true)
   → ModeBehaviour.OnStateExit / auto-exit → Mode.AnimationTagExit [ANIM-EXIT] → Reset + Exit → OnModeEnd + Exit events
```

**Stances** change *how* a State looks and moves (Crouch, Sneak, Combat) through the `Stance` Animator parameter and Speed Sets. **Speed Sets** (`MSpeedSet` of `MSpeed`) define walk/trot/run per State+Stance.

## When to Use / When NOT

Use for: new attacks, dodges, emotes/Actions, hit reactions, block/parry, charge attacks, combos (ComboManager/ComboSet), Mode Modifiers, aligning attacks to targets, stances, speed sets, and any "mode does not play / never ends" debugging.

Not this skill:
- A new mutually-exclusive locomotion behaviour (Dash-as-movement, Climb, Glide) → `creating-animal-states`.
- Damage numbers, `MDamageable` profiles, `MAttackTrigger` fields, Stats, elements, death → `malbers-ac-damage-stats` (this skill covers only *when* attack triggers are enabled).
- Weapons/items driving modes (Item Actions, Play Mode processor, Combo processor) → `malbers-ac-super-item`.
- AI choosing attacks, brain tasks that play modes → `malbers-ac-ai`.
- MAnimal architecture, parameter list, input wiring basics → `malbers-ac-core`. Animator controller creation → `malbers-ac-character-setup`.

If you have Unity Editor access (e.g. an MCP for Unity server), inspect the live MAnimal (Modes tab, Debug tab ▸ Mode) and the Animator window before guessing. Edit prefabs through `SerializedObject`/`PrefabUtility`, never by hand-editing YAML (Abilities are nested serialized classes with `[SerializeReference]` reactions).

## Workflow A — Add a new ability (attack) to an existing Mode

1. **Pick the Mode and an unused Index.** MAnimal ▸ **Modes** tab ▸ select the Mode (e.g. `Attack1`) ▸ **Abilities** tab. Indices must be unique inside the Mode and ≤ 999 (the `*1000` encoding). Index `0` means "nothing" and `-99` means "random".
2. **Animator.** Open the character's controller. Mode animations live on a **non-Base layer** (humans: `Modes (Full Body)`, `Mode (Upper Body)`, `Mode (Left Arm)`...; wolf: `Modes`). Add the clip as a state inside that Mode's sub-state machine.
3. **Wire it with Animator Tools** (shortcut: select the FBX/clips ▸ right-click ▸ `Malbers Animations ▸ Add Mode Animations` ▸ **Auto Setup Mode** does steps 3–4 in one go, see [reference/animator-setup.md](reference/animator-setup.md)). By hand: `Tools ▸ Malbers Animations ▸ Animator Tools` ▸ **Modes** tab: assign the Animal + Controller, set **Mode**, select the new Animator state(s), then **Set Everything** (or **Entry Transitions** + **Exit Transitions** + "Adds Mode and Abilities"). It creates:
   - `Any State → state`: `ModeOn` (trigger) **and** `Mode Equals ID*1000+Index`, no exit time.
   - a `ModeBehaviour` with the ModeID on the state.
   - `Exit` (exit time 0.8, no conditions) and `Interrupted [N]` (`Mode NotEqual ID*1000+Index`) exit transitions.
   - the Ability on the MAnimal (name = state name). Toggle **Add Loop Transition** first for looping abilities (adds self-transition `ModeStatus Equals -1`).
4. **Configure the Ability** (tabs General / Status / Limits / Audio / Events): Status (`Play One Time` for attacks), Limits ▸ States (e.g. exclude Fall/Swim), Limits ▸ Stances, cooldown, Override Capsule, events.
5. **Enable the hit window.** Add `AttackTriggerBehaviour` (Add Behaviour ▸ "Attack Trigger") to the same Animator state: `AttackTrigger` = the `MAttackTrigger` **Index** (0 = disable all, -1 = all), `Profile`, `AttackActivation` normalized range (default 0.3–0.6). Multiple windows in one clip → `AttackTriggers_Behaviour`. See [reference/animator-setup.md](reference/animator-setup.md).
6. **Trigger it**: Mode **Input** field, ComboManager sequence, `animal.Mode_TryActivate(1, 5)`, a `ModeReaction`, or the green **Test** button next to the ability (Play Mode).
7. **Verify** (see Verification): `[PREPARED]` → `[ANIM-ENTER]` → `[ANIM-EXIT]` in the console.

## Workflow B — Add a brand-new Mode

1. `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ Mode`. `Reset()` auto-assigns a free ID; keep it unique (shipped IDs: 1 Attack1, 2 Attack2, 3 Damage, 4 Action, 5 Dodge, 6 Attack1Air, 7 PickUp, 8 Dash, 9 Block, 10 Knock Back, 12 Magic Spells, 13 Parry, 30 Heavy Damage — in `Common/Scriptable Assets/IDs/ModeID/`).
2. Pick/create a Mode layer: **Override** or additive layer with a default state named exactly **`Empty`** (Animator Tools ▸ Modes, with the layer's root state machine selected ▸ "*New Default Empty Animation State"). `ModeBehaviour` plays `"Empty"` by name when it must evict a stale mode.
3. Add animations + Workflow A step 3. **Set Everything** also adds the Mode to the MAnimal if missing (created with Active index `0` — set **Active** to a real index or `-99`, otherwise input plays nothing).
4. Mode **General** tab: `Input` (input name in MInputLink / Malbers Input), `Ignore Lower`, `Force Ignore Priority`, `Has Cool Down` + `Cool Down`, `Allow Rotation`, `Allow Movement`, `Modifier`, audio source, Enter/Interrupt/Exit Conditions.
5. **Order the Modes list**: row order *is* priority (top row = highest, `Priority = modes.Count - index`).

## Workflow C — Add a Stance with its own speeds (e.g. Crouch)

1. StanceID: reuse `Crouch` (7) or `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ Stance`. The **Default Stance** must stay ID 0.
2. MAnimal ▸ **Stances** tab ▸ add the Stance: `Input` "Crouch" (press = enter, release = back to Default; use `Stance_Toggle(StanceID)` from an input event for toggle), `States` Include Idle/Locomotion, optional Override Capsule, `CanStrafe`.
3. Animator (Base Layer, inside the State's sub-state machine, tagged with the **State** name): Animator Tools ▸ **Stances** tab creates `Any State → CrouchIdle` (`StateOn` + `State == id` + `Stance == 7`). Add the way back (`Stance == 0`).
4. MAnimal ▸ **Speeds** tab: new Speed Set "Crouch" with Limits ▸ States Idle + Locomotion and Stances Crouch; speeds (1-based) with `Vertical Speed`, `Position` (for in-place clips).
5. Verify: Debug ▸ Stances logs `Set: [Stance - Crouch - 7]`; Debug tab ▸ Speeds shows the set. Details: [reference/stances-speeds.md](reference/stances-speeds.md).

## Recipes

Full step-by-step in [reference/recipes.md](reference/recipes.md): new attack · dodge/roll (Directional Dodge modifier) · emote/Action with MAction IDs and Zones · charge attack (`Charged` status + `ModePower`) · combo chain (ComboManager / ComboSet) · block & parry (held `Charged` ability + Damageable profile).

## Cheat Sheet

| Animator parameter | Type | Written by | Meaning |
|---|---|---|---|
| `Mode` | int (required) | `SetModeParameters` / `ModeAbility` | `ID*1000+Index`; **negative** when the requested index was negative (mirrored ability); `0` = no mode |
| `ModeStatus` | int (required) | `SetModeStatus` | `0` Available · `1` PlayOnce started · `-1` looping (Charged/Toggle/Forever/ByTime) · `-2` Interrupted · `n>0` previous ability index on an in-Mode transition |
| `ModeOn` | trigger (required) | `SetModeParameters`, `SetModeTrigger` | raised on each activation; reset on interrupt/exit |
| `ModePower` | float (optional) | `Mode_SetPower` | charge value of a `Charged` ability (curve × Charge Value) |
| `ModeLayer` | int (optional) | `SetModeLayer` | layer index of the playing Mode (0 = none) |

| AbilityStatus (inspector name) | Value | Ends when |
|---|---|---|
| `PlayOnce` | 0 | animation exits |
| `Charged` ("Charged or Hold Input Down") | 1 | input released (or charge time reached with **Release**) |
| `ActiveByTime` ("Play for x sec") | 2 | `abilityTime` seconds |
| `Toggle` | 3 | next activation of the same ability |
| `Forever` | 4 | `Mode_Stop()` / `Mode_Interrupt()` |

| Want to... | Call |
|---|---|
| Try an ability (respects everything) | `animal.Mode_TryActivate(int modeID, int ability = -99)` → bool |
| Same, with ModeID asset | `animal.Mode_Activate(ModeID id, int ability)` (void) |
| Combined int (`4002`) | `animal.Mode_Activate(int combined)` / `Mode_ForceActivate(int combined)` |
| Cut the current mode and play | `animal.Mode_ForceActivate(int modeID, int ability)` → bool (pass a real index, not 0) |
| Force with status/time/power | `animal.Mode_ForceActivate(id, ability, AbilityStatus, time, power)` |
| Interrupt (graceful, `ModeStatus -2`) | `animal.Mode_Interrupt()` / `mode.Interrupt()` |
| Hard-stop | `animal.Mode_Stop()` |
| Enable/disable | `Mode_Enable/Disable(id)`, `Mode_Disable_Temporal(id)` / `Mode_Enable_Temporal(id)` (counter) |
| Query | `IsPlayingMode`, `IsPreparingMode`, `ActiveMode`, `ActiveModeID`, `ModeAbility`, `ModeStatus`, `ModeTime` |
| Listen | `animal.OnModeStart` / `OnModeEnd` (`Int2Event` modeID, abilityIndex) |

Full API, fields and every console message: [reference/mode-api.md](reference/mode-api.md). Modifiers & aligners: [reference/modifiers-aligners.md](reference/modifiers-aligners.md). Combos: [reference/combos.md](reference/combos.md). Stances & Speed Sets: [reference/stances-speeds.md](reference/stances-speeds.md). Custom modifier: [templates/ModifierIndexByStance.cs.txt](templates/ModifierIndexByStance.cs.txt).

## Rules the Code Enforces

- **The ModeBehaviour is the contract, not tags.** Modes ignore Animator tags. No `ModeBehaviour` (with the right `ModeID`) on the state ⇒ the Mode stays "preparing", no events, and after 0.5 s the watchdog resets `Mode`/`ModeStatus`.
- **Never put a ModeBehaviour on the Base Layer** — it logs an error on every enter. Base layer = States.
- **Priority = list order.** A higher Mode interrupts a playing lower one only with **Ignore Lower** on. Otherwise the playing Mode must finish, or (with **Has Cool Down**) its cooldown must have elapsed.
- **Has Cool Down off** ⇒ the active ability must finish its animation before *any* new ability of that Mode (or a lower Mode) can start ("needs to finish"). On ⇒ it can be restarted once `Cool Down + Ability.CoolDown` elapsed; `PlayOnce` starts the cooldown on enter, other statuses on exit.
- **Only one Mode prepares at a time.** While `IsPreparingMode` any other activation fails with "already preparing another Mode [Skip]"; after 0.1 s a new attempt interrupts the stuck one.
- **State changes interrupt modes** whose active ability's Limits exclude the new State (same for Stances). A State with **No Modes** rejects every Mode; **Sleep From Mode** / **Disable Modes** (State ▸ Limits) put states/modes to sleep while a Mode plays.
- **Active index `-99` = random** among abilities with **Include In Random** (shuffled bag, no repeats until all played). A new Mode created in code/inspector defaults to `-99`; the Animator Tools create it with `0` (= plays nothing).
- **`Mode_ForceActivate(id, 0)` plays nothing** unless a Mode Modifier or an *Active Ability Condition* picks the index. `Mode_ForceActivate(ModeID)` (no index) plays a random ability (`-99`).
- **The 2-int ForceActivate still respects this Mode's own cooldown** ("still in Long Cooldown"); the overload with `AbilityStatus` clears the cooldown first. `Force Ignore Priority` (default on) lets Force skip priority.
- **Mode-level Modifier `OnModeEnter` runs on every attempt**, before the ability is resolved (it may change `AbilityIndex`). **Ability-level** modifier `OnModeEnter` runs only after all checks passed, in `PreActivate` — changing the index there is too late. `OnModeMove` runs only while playing *and* the state's `ModeBehaviour.OnModeUpdate` is on; `OnModeExit` runs in `Reset()`.
- **Modifier assets are shared ScriptableObjects** (not cloned per character). Do not keep per-character runtime data in their fields.
- **Do not start a Mode from inside `OnModeStart`/`OnModeEnd`/Mode Enter/Exit events.** They are raised from inside the `ActiveMode` setter (and `Mode_ForceActivate` raises the *previous* mode's End synchronously, on your call stack). Re-entering corrupts `LastMode`/`ActiveMode`. Defer one frame: `this.Delay_Action(() => animal.Mode_TryActivate(...))` (extension in `MalbersAnimations`).
- **A Mode End on the same frame you just started a Mode belongs to the previous activation** — ignore it in your listener (compare `Time.frameCount` with the frame you activated).
- **Negative ability index = mirrored**: the Ability is looked up by `Mathf.Abs`, the `Mode` parameter becomes negative (`-1002`); add Animator transitions for the negative value.
- **Charged abilities force their Input ON when activated from code**, and are interrupted by input release; `AnimationTagEnter` interrupts immediately if the input is already up.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Nothing happens; log `[PREPARED]` but no `[ANIM-ENTER]` | Missing/incorrect `Any State` transition (`ModeOn` + `Mode Equals ID*1000+Index`), layer weight 0, or no `ModeBehaviour` | Re-run Animator Tools ▸ Entry Transitions; check layer weight and the behaviour's ModeID |
| `Failed to play. Its already preparing another Mode [Skip] [0.00]` | Two activations in the same frame (often one fired from a Mode End listener or a held item) | Defer the second activation one frame; don't activate from Mode callbacks |
| `...needs to finish the current ability` / `Ability [X] needs to finish` | Playing mode has **Has Cool Down** off, or higher priority | Enable Has Cool Down (+ small Cool Down) or **Ignore Lower** on the higher Mode, or use `Mode_ForceActivate` |
| `...is still in Long Cooldown` | Mode/ability cooldown still running | Lower `Cool Down`/`Ability.CoolDown`, or force with the `AbilityStatus` overload |
| `Failed. The Current State [X] won't allow it` / `...Stance [X]...` | Ability Limits include/exclude | Edit Ability ▸ Limits (empty list = allowed everywhere) |
| `[X] state won't allow it. (No Modes is set to True)` | Active State has **No Modes** | Clear it on that State (Limits tab) or exit the state first |
| `Mode Behaviours can't be on the Base Layer...` | ModeBehaviour on layer 0 | Move the state to a Mode layer |
| Character frozen on the last attack pose, base layer in Idle | `No Exit Transitions` state whose `Any State → Empty (Mode=0, ModeStatus=0)` window was consumed by a same-frame activation, or missing that Empty transition | Add the `Any State → Empty` transition on every layer using No Exit Transitions; avoid same-frame chaining; prefer explicit Exit/Interrupted transitions |
| Input plays nothing | Mode Active index `0`, Input name mismatch, Mode inactive, or `LockInput` | Set **Active** index (or `-99`), match the input name, check `Temporal Activation` in Play Mode |
| Charged ability stops instantly | Input already released at enter, or activated by a one-shot event | Keep the input held, or use `ActiveByTime`/`Forever` for code-driven holds |
| Dodge always the same direction / doesn't move | Modifier on the **Ability** instead of the Mode, or `dodgeDistance` has no row for the current State | Put *Directional Dodge* in the Mode **Modifier** field; add a row per State |
| Combo plays first hit only | No `ModeBehaviour`/`OnModeUpdate` (ModeTime stays 0), press outside the `Activation` range, or a Mode cooldown blocking the forced continuation | See [reference/combos.md](reference/combos.md) |
| Hit reaction plays the wrong side | `MDirectionalDamage` mapping, or `MDamageable` not on the MAnimal's GameObject | Turn on the modifier's `debug` rays; see [reference/modifiers-aligners.md](reference/modifiers-aligners.md) |
| `Animal X does not have the mode Y. Please Add it to your character` | ComboManager/ComboSet Mode missing on the MAnimal | Add the Mode |
| `Mode [N] '<name>' uses a duplicate ID (<id>). Each Mode ID must be unique. Only the first entry will be used.` | Two Modes on the MAnimal share a ModeID | Give each Mode its own ModeID; the second one never plays |
| `Speed_GetModifier` returns the default speed | Index is 1-based (0 is out of range) or the set name is wrong | Pass 1..count and the exact Speed Set name |

## Verification

1. **Enable logs**: `Tools ▸ Malbers Animations ▸ Debug Gizmos [On]` (adds the `MALBERS_DEBUG` define — Mode logs are compiled only with it), then MAnimal ▸ **Debug** tab ▸ **Modes** (and **Stances**). ComboManager has its own debug icon.
2. Expected log per activation (`<Animal> → Mode [<ModeID>] - ...`): `[Try Activate] by Input [X]` (input only) → `[PREPARED] Ability: [Name] [1002]` → `[ANIM-ENTER] Ability: [Name] [2] Status: [PlayOnce]` → `[ANIM-EXIT] Ability: [Name] Status: [Mode Reset]...` → `Exit`.
3. Play Mode inspector, Modes ▸ General: *Playing Mode*, *Mode [X] Input*, *In CoolDown*, *Temporal Activation* (>0 means enabled), per-ability input toggles; **Interrupt** / **Stop** buttons; green **Test** buttons on Mode and Ability rows. Debug tab ▸ **Mode** runtime page.
4. Animator window: watch `Mode`, `ModeStatus`, `ModeOn`, and the current state of each Mode layer. Non-zero `Mode` that never returns to 0 = stuck mode.
5. For hits, enable gizmos on the `MAttackTrigger` and confirm the trigger collider enables only inside the `AttackActivation` range.
