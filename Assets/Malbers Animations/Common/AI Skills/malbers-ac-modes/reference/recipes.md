# Recipes

All recipes assume a working AC character (see `malbers-ac-character-setup`) and use the Animator conventions in [animator-setup.md](animator-setup.md). Copy from the shipped prefabs when possible: `Assets/Malbers Animations/Animal Controller/Human/Human Base.prefab` (Action, Dodge, Attack1, Knock Back... modes) and `Human Base (Super Item).prefab`; animals in `Animal Controller/Wolf Lite/Wolf Lite.prefab`. With Editor access, read their Modes list live instead of guessing.

---

## 1. Add a new attack to a character

1. **Mode**: reuse `Attack1` (ID 1) or `Attack2` (ID 2). New Mode only if it needs its own priority/cooldown/input.
2. **Animator**: put the clip in the Mode layer that fits (full body vs upper body). Select the state ▸ Animator Tools ▸ Modes ▸ Mode = Attack1 ▸ **Set Everything**. Note the index it assigned (or edit the entry transition's `Mode` threshold, e.g. `1005`, and the Ability Index together).
3. **Ability** (MAnimal ▸ Modes ▸ Attack1 ▸ Abilities ▸ new row):
   - Status `PlayOnce`.
   - Limits ▸ States: Exclude `Fall`, `Swim`, `Climb`... (or Include `Idle`, `Locomotion`). Use `Attack1Air` (ID 6) for air attacks.
   - `MultiplierPosition` 0 for root-motion attacks (no extra sliding), `AdditivePosition` for a lunge.
   - Optional **Ability** modifier `MAttackAligner` or a `ModeAligner2` component to face the nearest enemy.
4. **Hit window**: child GameObject on the hand/weapon bone with a trigger Collider + `MAttackTrigger` (Add Component ▸ Malbers/Damage/Attack Trigger), **Index** e.g. 2. On the Animator state add `AttackTriggerBehaviour`: `AttackTrigger = 2`, `AttackActivation = (0.35, 0.55)` matching the swing frames. Damage values, hit layers (AI: Default + Item + Animal), reactions → `malbers-ac-damage-stats`.
5. **Trigger**: Mode `Input` = "Attack1" plays the Mode's **Active** index (set it to the new ability, or `-99` for random) — or a ComboManager (recipe 5) — or code: `animal.Mode_TryActivate(1, 5)`.
6. **Priority**: keep attack Modes below Dodge/Damage in the Modes list; give `Damage` **Ignore Lower** so hits interrupt attacks.
7. Verify: `[PREPARED] ... [1005]` → `[ANIM-ENTER]` → trigger gizmo on during the window → `[ANIM-EXIT]`.

---

## 2. Add a dodge / roll

1. Mode `Dodge` (ID 5). Abilities with the index layout of the modifier you will use:
   - 4 directions: 1 Front, 2 Right, 3 Back, 4 Left.
   - 8 directions: 1 F, 2 FR, 3 R, 4 BR, 5 B, 6 BL, 7 L, 8 FL.
   - 2 directions: 1 Left, 2 Right.
2. Mode ▸ General ▸ **Modifier** (the *Mode* slot, not the Ability slot) = `Common/Assets/Modifiers/Dir Dodge 4 Sides.asset` (or 2/8; create your own via `Assets ▸ Create ▸ Malbers Animations ▸ Modifier ▸ Mode ▸ Directional Dodge`). Fill `dodgeDistance` with one row per State you dodge from (e.g. Idle 0, Locomotion 2) if the clips are in place; leave `MoveDodge` off for root-motion rolls.
   - Alternative: `ModifierInputAxis` (`Modifier ▸ Mode ▸ Input Axis`) with custom Direction→Ability entries (e.g. neutral `(0,0,0)` → backstep).
3. Mode ▸ `Input` = "Dodge"; **Ignore Lower** ON and place Dodge **above** the attack Modes, so a dodge cancels an attack. **Has Cool Down** ON with `Cool Down` ≈ 0.3–0.6 to prevent spam.
4. Animator: one state per direction, Animator Tools ▸ Set Everything with explicit Exit transitions.
5. Roll through low gaps: Ability ▸ General ▸ **Override Capsule** = a `CapsuleColliderPreset` (`Assets ▸ Create ▸ Malbers Animations ▸ Preset ▸ Capsule Collider`; the **C** button copies the current capsule as a start).
6. Invulnerability frames: on `MDamageable`, add to `canReceiveDamage` (tooltip: "...E.g. skip the damage while the Animal is playing the Dodge Mode") an "Animal/Modes" condition (`C2_AnimalMode`, Condition `PlayingMode`, Value `Dodge`) with **invert** on. Profiles have their own conditions, so repeat it on any profile that can be active during a dodge.
7. Air dash instead: an Ability-level `ModifierForce` (e.g. `Force` 10, `m_Time` 0.3, `UseInputAxis`) plus `IgnoreGravity`.

---

## 3. Add an emote / interaction (Action mode + MAction IDs)

The `Action` Mode (ID **4**) holds one Ability per action; the Ability **Index is the `MAction` ID** (shipped in `Common/Scriptable Assets/IDs/Actions/`: Stun 1, Eat 2, Pet 3, Level Up 4, Talk 5, Sleep 6, Drink 7, Seat 8, Crawl Under 9, Dig 10, Lie 11, Stand 12, Push 13, Born 14, Enter Hole 15, Smell 16, Bark 17, Open Chest 18, Alert 19, RoarCawHowl 20, Perching 21, Vault 22, Slide 23, Poop 24, Pee 25, Shake 26, PowerUp 27, Interact 28, Groom 29, Open Door 30, Close Door 31, Neigh 32, Shake Hand 50, Yes 107, No 108, Random -99).

1. New action: `Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ Action` (auto-ID; keep unique; Animator Tools ▸ Modes ▸ "[Action] Abilities ID" lists them).
2. Animator: clip in the Action Mode layer; Any State → state with `ModeOn` + `Mode == 4000 + ActionID` (e.g. Wave = 40 → `4040`); `ModeBehaviour` ModeID `Action`.
3. Ability on the Action mode: Index = ActionID, Name = action name. Status:
   - one-shot emote: `PlayOnce`;
   - sit/sleep loops: `Toggle` (same input again stands up) or `Forever` (stop with `Mode_Stop()`), with a Loop transition (`ModeStatus == -1`);
   - chains like Sit → Lie → Sleep: Lie's Limits ▸ **TransitionFrom** = [Sit index], and an Animator transition Sit → Lie on `Mode == 40xx`. `ModeBehaviour.ExitAbility` returns to a previous ability when one finishes (e.g. Howl → back to Sit).
4. Trigger it:
   - Code: `animal.Mode_Activate(4, 40)`, `animal.Mode_Activate(4040)`, `animal.Mode_TryActivate(4, 40)`.
   - Reaction2: "Malbers/Animal/Mode" (`ModeReaction`, type Play, ID Action, Ability 40).
   - World: `Zone` (`Malbers/Animal Controller/Zone`) with `zoneType = Mode`, `modeID = Action`, **Action ID** field = the MAction (for Mode ID 4 the zone uses the Action ID as ability index), `automatic` on enter or press the Action Mode input inside the zone; `ForceMode` to play over another mode.
   - UI buttons / input rows: `Mode_Pin(Action)` + `Mode_Pin_Ability(40)` + `Mode_Pin_Activate()` (or `Mode_Pin_Input(bool)` for hold).
5. Upper-body-only emotes: put them on an upper-body masked layer and enable the Mode's **Allow Movement / Allow Rotation**.

---

## 4. Make a charge attack

Design: a held "wind-up" ability that charges, then a release attack when the button is let go.

1. Ability A "Charge" (e.g. Attack1 index 10): Status **Charged** ("Charged or Hold Input Down"), **Charge Time** 1.5, **Charge Value** 1, **Charge Curve** 0→1, `Release` off (on = auto-release at full charge). While held, `ModePower` = curve × value and the Ability's **On [Charge] Charged** (FloatEvent) fires every frame.
2. Ability B "Charge Release" (index 11): `PlayOnce`, with `AttackTriggerBehaviour` on its state.
3. Animator: state "Charge Loop" with `ModeBehaviour` **ExitAbility = 11**, a Loop transition (`ModeStatus == -1`) and an Interrupted exit (`Mode != 1010`). Release state gets the normal entry (`ModeOn` + `Mode == 1011`) and Exit transitions.
4. Flow: press → Charge plays (`ModeStatus -1`); release → `[INTERRUPTED] ... [Input Released]` → `ModeStatus -2`, exit → `ModeBehaviour.ExitAbility` hands off to 11 → release attack plays.
5. Using the charge amount: `ModePower`/`ChargeValue` are reset to 0 when the next ability is prepared, so capture the value in the Charge ability's **On Charged** event (e.g. into a `FloatVar`) and read it in the release (damage multiplier, profile choice, VFX size).
6. Input: the Charged ability must see the button *held*. Use the Mode `Input` (or the Ability's own `Input`) — not a one-shot UnityEvent — otherwise it is interrupted on its first frame. From code use `Mode_ForceActivate(1, 10, AbilityStatus.Charged, time)` + later `Mode_Interrupt()`.

---

## 5. Make a combo chain

1. Mode `Attack1` with abilities 1 (Light 1), 2 (Light 2), 3 (Light 3 finisher), 4 (Heavy finisher). Mode `Input` **empty**. Keep Mode/ability `Cool Down` at 0 (continuations are forced activations that still respect the Mode's cooldown).
2. Animator: every attack state with `ModeBehaviour` (`OnModeUpdate` on — timing uses `ModeTime`), entry transitions, explicit **Exit** + **Interrupted** transitions (avoid `NoExitTransitions` for fast chains).
3. Add `ComboManager` (`Malbers/Animal Controller/Combo Manager`) on the character. Add a Combo: `Mode = Attack1`, `States` Include Idle + Locomotion. Sequence rows:

   | Branch | Required Ability | Play Ability | Buffer Time (Activation) | Anim (ActivationTime) | Finisher |
   |---|---|---|---|---|---|
   | 0 | 0 (starter) | 1 | — | — | |
   | 0 | 1 | 2 | 0.3 – 0.7 | 0.5 | |
   | 0 | 2 | 3 | 0.3 – 0.7 | 0.5 | ✔ |
   | 1 | 1 | 4 | 0.3 – 0.7 | 0.45 | ✔ |
   | 1 | 2 | 4 | 0.3 – 0.7 | 0.45 | ✔ |

4. Input rows: light button → `ComboManager.Play(0)`, heavy → `ComboManager.Play(1)`.
5. Air variation: second Combo with `Mode = Attack1Air` or same Mode with `States` Include Fall/Jump placed **above** the ground combo; `DisableOnInterrupt` + `EnableOn` (Idle, Locomotion) to allow one air combo per jump.
6. Shareable: move the combos into a `ComboSet` asset (`Assets ▸ Create ▸ Malbers Animations ▸ Combo Set`) and list it in `comboAssets`.
7. Mirrored steps: a negative Play Ability (`-2`) plays ability 2 with a negative `Mode` value; add Animator transitions for `-1002`.
8. Verify with the ComboManager debug icon: `Sequence [i]: [1002] - Branch:[0]. Time: 0.52`, then `Combo Finished` / `Incomplete`.

---

## 6. Block and parry

**Block (hold):**
1. Mode `Block` (ID 9). Ability 1 "Block": Status **Charged** with Charge Time **0** ("The Ability will be active while the input is press down"). Loop transition on its state. Ability 2 "Block Hit": `PlayOnce`; its state's `ModeBehaviour` **ExitAbility = 1** (back to the held block).
2. Mode `Input` = "Block"; **Ignore Lower** ON; place above the attack modes. Limits ▸ States: Idle, Locomotion.
3. `MDamageable` ▸ add a profile named "Block": low/zero `multiplier`, `ignoreDamagerReaction` on, `damageReaction` = "Malbers/Animal/Mode" reaction, type **ForceActivate**, ID `Block`, Ability 2.
4. Block ability Events: **On [Block] Enter** → `MDamageable.Profile_Set("Block")`; **On [Block] Exit** → `MDamageable.Profile_Restore()`.
5. Behaviour to expect (verify in Play Mode):
   - If Block Hit ends through an **interrupt** (`ModeStatus -2`, e.g. `Mode_Interrupt()`) while the Mode input is up, the hand-off back to the Charged Block is skipped — the shield drops.
   - If the button is released while Block Hit plays normally (PlayOnce), Block Hit still hands off to Block at its end, and a Charged activation re-arms its own input, so the shield stays up until the next press + release of the Block input. If that is unwanted, call `animal.Mode_Interrupt()` from the Block ability's **On Enter** when your own input state says the button is up (defer one frame — see the re-entrancy rule).

**Parry (timed):**
1. Mode `Parry` (ID 13), ability 1 `PlayOnce` (short window). Ignore Lower ON, priority above attacks.
2. Damageable profile "Parry": `multiplier` 0, `damagerReaction` (applied to the damager GameObject; reactions look for their target component on it, then its parents, then children — so a weapon/trigger under the attacker reaches the attacker's `MAnimal`) = a Mode reaction playing the attacker's stagger (e.g. `Damage` or `Knock Back` Mode), and profile conditions to only parry frontal hits if needed.
3. Parry ability: On Enter → `Profile_Set("Parry")`, On Exit → `Profile_Restore()`. For a window shorter than the clip, drive the profile from animation instead (e.g. Reaction2 calls at normalized times via `ModifierBehaviour`/custom behaviour) — keep Enter/Exit as the safety restore.

Details of Damageable profiles and reactions: `malbers-ac-damage-stats`. Shield items that block through Super Item Actions: `malbers-ac-super-item`.
