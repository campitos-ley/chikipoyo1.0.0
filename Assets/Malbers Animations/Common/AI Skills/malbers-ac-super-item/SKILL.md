---
name: malbers-ac-super-item
description: Use when giving a Malbers Animal Controller character weapons, tools or any held item with the Super Item system in Unity — SuperItem, SuperItemManager, ItemActionSet, ItemAction, ItemActionID, ItemProcessor (Play Mode, Combo, Charge, Block Actions, Damager, Projectile Fire, Reload), SEquipPoint, SItemHolster, SuperItemOffsets, PouchManager, SuperItemID, HolsterID, ProjectileID, Fast Weapons, Default Item (Unarmed), dual wielding, Super Item AI tasks/decisions (SIActionTask, SIEquipTask, SIPickItemTask), Super Item conditions/reactions, Super Item Actions UI, writing a custom ItemProcessor, or migrating from the legacy MWeaponManager. Also for symptoms: "button does nothing", "throw while aiming does nothing", "parry and attack both fire", "weapon offset wrong on another character", "melee does no damage", "bow does not fire", "enemy AI switches my camera to aim", "Holster NOT Found! Dropping Item", "[Fast Weapons] SKIPPED", "already preparing another Mode".
---

# Super Item System (Animal Controller 1.5.x)

## Overview

The Super Item system is the generic "things a character holds" framework (swords, shields, bows, guns, torches, spells, fists). It replaces the legacy **Weapon Manager**.

**Mental model — two components:**
- **`SuperItem`** (on the item prefab) = a list of **Action Sets** → each Set has **Item Actions** → each Action has an **ItemActionID** (the input link), conditions, reactions, a **Priority**, an optional **Master Action**, and a list of **Processors** that do the actual work (play a Mode, fire a projectile, charge, deal damage…). There is one `ItemAction` class; behaviour is composed from processors, never from subclasses.
- **`SuperItemManager`** (on the character root, next to `MAnimal` and the Animator) owns the **Equip Points** (hands), **Holsters**, the **Inputs** table (ItemActionID → input name), the per-character **`SuperItemOffsets`** asset, and references to `Aim`, `PouchManager`, `ComboManager`, `IKManager`.

An item is *free* (in the world), *holstered*, or *equipped*. Only an equipped item's **Active Action Set** listens to input. Everything an item does is expressed as `Processor` + `Execute` flags (On Action Start / Updated / Released / Trigger Enter / Animation / Prev Completed / Action End…).

## When to Use

- Add weapons/items to a character, author a new item, or tune an existing demo item.
- Wire a new attack/aim/block input, combos, charge, reload, ammo, projectiles, melee damage.
- Holsters, draw/store animations, Fast Weapons (AC-style draw+attack), Auto Holster, dual wielding, unarmed fallback.
- AI that picks up, equips and uses items; UI that shows equipped items or key prompts.
- Writing a custom `ItemProcessor`, or driving items from code/UnityEvents.

**Not this skill:** Modes/abilities/combos themselves → `malbers-ac-modes`. Stats, `MDamageable`, projectiles' damage receiving, death → `malbers-ac-damage-stats`. IK sets, Aim component, aim cameras → `malbers-ac-ik-aim`. MEvents, Reactions, Conditions, Interactor/Pickables in general → `malbers-ac-events-scriptables`. AI brain basics → `malbers-ac-ai`. Riding combat (rein hands, Riding Sets) → `malbers-ac-riding`. Building the character → `malbers-ac-character-setup`. Hub → `malbers-ac-core`.

If you have Unity Editor access (e.g. an MCP for Unity server), inspect the live prefab/scene values instead of guessing, and edit prefabs through `SerializedObject` / `PrefabUtility`, never by hand-editing YAML.

## Reference files

- [reference/actions-and-sets.md](reference/actions-and-sets.md) — Action Set & Item Action fields, input mapping, activation pipeline, priority rules, Fast Weapons.
- [reference/processors.md](reference/processors.md) — every built-in processor with fields, execute flags, lifecycle hooks, `OnCreated`.
- [reference/manager-and-item.md](reference/manager-and-item.md) — Manager/Item inspector tabs + public API, Manager events/reactions, equip points, holsters, offsets asset, Equivalents, Pouch.
- [reference/ai-ui-events.md](reference/ai-ui-events.md) — AI tasks/decisions, conditions, reactions, MEvents and owner scoping, Actions UI.
- [reference/authoring-recipe.md](reference/authoring-recipe.md) — clone-a-sibling recipe, scripted editing traps.
- [templates/ItemProcessorDurability.cs.txt](templates/ItemProcessorDurability.cs.txt) — custom processor. [templates/SuperItemCommands.cs.txt](templates/SuperItemCommands.cs.txt) — driving the Manager from code.

## Workflow 1 — Give a character Super Items

1. Easiest: use `Animal Controller/Human/Human Base (Super Item)` or one of its Player/AI variants or `Horse AnimSet Pro/4 - Prefabs/Rider/Rider Base (Super Item)`. Open `1 - PlayGround Human (1 - Holsters) (SUPER ITEM).unity` to see the full setup.
2. From scratch (character already built): on the root add `Malbers/Interaction/Super Item Manager`, `Malbers/Pouch Manager`, a `ComboManager`, an `Aim` and an `IKManager`; assign them in **References**. Keep the Manager on the same GameObject as the Animator: the `AttackTriggerBehaviour` state behaviours look for `IMDamagerSet` components there. Adding the Manager pre-fills Right/Left Hand Equip Points (child Transforms under the humanoid hand bones), Left/Right Holster rows, a Drop Point and the demo Inputs table. Fix everything its validation report (above the tabs) lists.
3. **Equip Points** tab: one row per hand — `ID` (Right Hand / Left Hand EquipPointID; its **Side** drives the Animator hand parameter), `Point` = a child "weapon slot" Transform of the hand bone (the Scene handles refuse to move rig bones), `On Store` (Holster / Drop / Hide).
4. **Holsters** tab: one row per holster — `ID` (HolsterID), `Input` (e.g. `Holster1`), `Slots` (Transforms; at least one), `Capacity` (default 2).
5. Same tabs, top: create/assign the `Item Offsets` asset (`Assets ▸ Create ▸ Malbers Animations ▸ Super Item ▸ Item Offsets`, or assign `Common/Scriptable Assets/Super Item Offsets [Default]` and press **Duplicate**). One asset per rig: it stores every item's hand/holster offset for THIS skeleton, plus the rig's Equip Point / Action **Equivalents**.
6. **Inputs** tab: a row per ItemActionID → input name that exists in the character's input source (demo: Attack → Action1, Aim → Action2…; full table in [actions-and-sets](reference/actions-and-sets.md)).
7. Animator: needs the int parameters `Left Item Type`, `Right Item Type` and bool `Mirror` (names configurable; **References** ▸ `Add Missing Animator Parameters` creates them), plus the Modes the items play (Weapon Draw 99, Weapon Store 98, item-type Modes such as Melee 100 / Bow 200). Easiest is the Super Item controller `Animal Controller/Super Item/AC Human v6.controller`.
8. Optional: `Default Item` (References) = an unarmed Super Item child (see `Unarmed (SI)` inside `Human Base (Super Item)`); General: `Use Fast Weapons`, `Auto Holster Time` (default **3 s**, 0 disables), `Instant Drop`, `Global Action Conditions`; Equip Points: `No Items In State/Mode/Stance`.
9. Put starting items on an Equip Point or Holster row (prefab assets are instantiated automatically) or place items in the world to be picked through the character's `MInteractor`.

## Workflow 2 — New item

Clone the nearest demo item from `Animal Controller/Super Item/Super Items/Items/` — full table and steps in [reference/authoring-recipe.md](reference/authoring-recipe.md). Then: set `Item Type`, `Equip Point`, `Holster`, `Can Be Equipped With` (empty = unique), place it in the hand with the Manager's Scene handles (writes the offsets asset), retarget every Action's ID, processors, **conditions** and **reactions**.

## Workflow 3 — Add an Action

1. Item ▸ **Sets & Actions** ▸ choose the Set ▸ `+` Action. Set `Name`, `ID` (ItemActionID), `Priority`, `Master Action` (for "Fire requires Aim"), `Duration`/`Rate`.
2. Make sure every character that will hold the item has an **Inputs** row for that ID.
3. **Processors** tab: add processors in execution order. Typical melee attack: `Animal/Play Mode` (Mode = the item's Mode ID, Ability N) or `Action/Combo`; `Damager/Do Damage (Attack Stat)` on the Trigger. Typical aim: `Animal/Play Mode` (Aim ability, Forever/Charged), `Animal/Strafe` ON/OFF. Typical fire (Secondary of Aim): `Action/Charge` (On Action Updated) → `Projectile/Fire` (On Action Released) → `General/Sound`.
4. **Conditions** tab: Owner/Target conditions (e.g. `Super Item/Pouch/Has Ammo`). **Reactions** tab: Pressed/Start/Released/Exit/Failed (empty-click sound on *Failed On Owner*).
5. Turn on the Action's `debug` while testing.

## Damage (melee and ranged)

- **Melee**: the Action needs a `Trigger` (Trigger Proxy child; `+` creates one). The attack animation state needs an `AttackTriggerBehaviour` (enable window `AttackActivation`, `AttackTrigger` -1 all / N by proxy ID, `Profile`). Add `Damager/Do Damage (Attack Stat)`; optional `Critical`, `Can Miss`, `Add Element`, `Physics Force`, `Override Hit Reaction`, `Override Target Damageable Profile` (guard break), `General/Surface Hit`.
- **Damage source is an `[Attack]` Stat, not a number on the processor.** The processor's `StatModifier` (target Stat Health, SubstractValue, **Use Sources** expression `[Attack]`) reads from `Source Stats`. Demo pattern: give the item a `Stats` component with an `Attack` Stat whose **Parent Link Value = Additive**, and set the processor's `Source Stats` to the item's own Stats → damage = weapon Attack + wielder Attack while held, weapon-only when dropped. Leaving `Source Stats` empty reads the **wielder's** Stats instead. Do not add a second wielder-Attack term to an expression that already reads a parent-linked Stat — it would count twice.
- **Ranged**: `Projectile/Fire` with `Projectile ID` (ammo from the character's `PouchManager` row) or `Prefab` (pooled by the processor, no Pouch needed). `Pass Attack Stat` overrides only the damage value on the projectile (its Stat, Critical and Element stay as authored on the projectile prefab; a projectile with **Keep Values** ignores it). Guns: `Use Chamber` + a `Chamber` Stat on the item + `Projectile/Reload` on a Reload Action (reload time = the processor row delay).
- Upgrades/buffs: modify the item's Stats with Stat reactions — no code needed. See `malbers-ac-damage-stats`.

## Aiming

The Manager's `Aim` component provides the aim point: `Projectile/Fire` uses `Aim.AimOrigin` when `Projectile Parent` is empty, `Aim.RawPoint` as the destination (`Use Aimer Direction`), and the aim direction for `Align With Aim`. `item.Target` (set by `Update Target From Aimer`, the Interactor, the `[Item] Target` reaction, or AI) takes priority as the destination. Aim IK comes from the Action Set's **IK** tab (`IK Profile` + `Dynamic IK Targets`), resolved per character through the IK Manager's remap (e.g. `Common/Assets/IK/Mixamo/Super Item Remap - Mixamo`) and copied per item when `Runtime IK` is on (keep it on; turn it off only while tuning offsets in Play Mode). Aim cameras/reticles are switched by MEvents (`Set Camera AimState`, `Weapon Reticle`). Details: `malbers-ac-ik-aim`.

## Cheat sheet

| Need | Use |
|---|---|
| Fire requires Aim held | Fire Action `Master Action` = Aim (Secondary) |
| Shield Parry wins over Sword Attack on one button | Same ItemActionID on both + higher Priority on the Parry + Manager `Cross Item Priority` ON (default) |
| Block disables the other hand's attacks | `Action/Block Actions` on Block (Include [Attack Light, Attack Heavy…], Release On End) |
| No actions while dodging | Manager `Action Conditions`: *Mode NOT Playing Dodge* |
| Different moves when riding/with shield | Extra Action Set + `Auto Activation` (Riding / OnEquip) + On/Off conditions |
| Cancel reload if hit/jumping | Set `Interrupt Modes/States` |
| Holding a box | `SuperItemManager.Lock()` / `[Manager] Global ▸ Lock` |
| Hands must be empty in a State (ladder, chest) | `No Items In State/Mode/Stance` |
| Instant draw + attack | `Use Fast Weapons` + Action `Fast Equip` > 0 + Play Mode processor `Forced` |
| Unarmed attacks when nothing equipped | Manager `Default Item` |
| Dual wield | Items list each other in `Can Be Equipped With`, `Secondary Equip Point`/`Secondary Holster`, `Primary Hand Only` on single-hand actions |
| Drive from code/UI/mobile buttons | `Action_Press/Release/Tap(ItemActionID)`, `Item_Draw_From_Holster(HolsterID)`, `Item_Equip_From_Holster` |
| Timed effect inside an animation | `SuperItemProcessorByAnimation` state behaviour + processor flag On Animation |
| Same sword on a wolf / hand-less rig, or a rig with fewer inputs | Its Item Offsets asset: **Equip Point Equivalents** (Right Hand → Head) and **Action Equivalents** (Attack → Attack Light) |
| React to ANY item equip / holster / drop / pick, or any Action press | Manager **Events** / **Reactions** tabs (`OnItemEquipped`, `ItemDroppedReaction`, `OnActionPressed`, per-Action Pressed/Released) |
| Store should drop or hide instead of holstering | Equip Point `On Store` = Drop / Hide |
| Drop with an animation | Item `Drop Mode` + Manager `Instant Drop` OFF (default) |
| "Is the character aiming / attacking?" | Condition `[Manager] Action Is Playing` with the Action list (there is no Is Aiming condition) |

## Rules the code enforces

- **Only equipped items receive input**; inputs connect on Equip/Set change and disconnect on Unequip/disable. An ItemActionID with no row in the Manager's **Inputs** tab (and no Action Equivalent mapping a row to it) never fires.
- **Equivalents never override**: the item's own Equip Point / own Action wins whenever the character or the Active Set has it; list order is the priority.
- **Priority inside an item**: a playing Main Action with a higher priority blocks every lower one (and cuts them mid-play). Equal/lower → the new Action takes over and the old Main is force-exited. A Secondary also needs priority ≥ its Master.
- **Priority across items** is compared only for the **same ItemActionID** (Cross Item Priority, strictly higher wins, equal both start). Different IDs never arbitrate — use the Block Actions processor.
- **Manager `Action Conditions` gate starts only**; a playing Action is never cut by them.
- **Failed reactions fire only on an activation attempt**, never per frame.
- **Play Mode with PlayOnce/ActiveByTime/Charged does not end on release** — the Action ends on that Mode's Mode End. Combo processor also disables stop-on-release.
- **One release pass per activation**: spamming the button during a PlayOnce ability never fires a second projectile.
- **Pending processor delays are cancelled only by forced ends** (takeover, Set swap, unequip, disable), not by a normal release/end.
- **Auto Activation of Sets is first-match top-down**; reorder Sets to change which wins. The Default Set can't be ignored.
- **Offsets live only in the character's `SuperItemOffsets` asset**, keyed by Item Type + Equip Point / Holster. No entry = identity transform, slot 0.
- **`Can Be Equipped With` empty = unique**: equipping it holsters everything else.
- **Holster capacity**: storing on a full holster drops the oldest stored item.
- **Stance/Strafe are recomputed from all equipped items** (Strafe = OR; the latest item's Stance wins).
- **Lock / No Items blocks**: while Locked every Action/Equip/Holster/Drop/Pick is refused; equip requests during a No Items block are parked and drawn when it ends.
- **Manager Action Pressed/Released notifications** fire on `LateUpdate`, after the items handled the press; a press is ignored while Locked.
- Custom processors: public + `[Serializable]` + non-abstract + `[AddTypeMenu]`, in any assembly; override the public virtual hooks; runtime caches must be `[NonSerialized]`.

## Gotchas (read before debugging)

- **One physical button = several input rows.** Demo LMB is `Action1` (Press), `Light Attack` (Up), `Heavy Attack` (LongPress). A processor on **On Action Released** of a Press-driven Action runs on the same button-up that starts an Up-driven Action. Put teardown (Unblock, profile restore) on **On Action End**.
- **Throw/fire while aiming** needs priority ≥ the Aim's AND a **Forced** Play Mode processor, otherwise the press silently does nothing.
- **Cloned actions keep their conditions** (`Has Ammo` still checks the sibling's Projectile ID). Retarget them.
- **ReferenceVar fields** (`IntReference`, `FloatReference`…) edited by script: write `ConstantValue` (with `UseConstant` on), never the parent property.
- **UnityEvent persistent calls are Runtime Only** — processors/events don't fire in edit mode.
- **AI-held items raise the player's MEvents** (aim camera, reticle, UI) unless the listener filters by owner (`MustMatch` + player owner) — see [reference/ai-ui-events.md](reference/ai-ui-events.md).
- **AI:** a held `SIActionTask` (PlayForever, HoldTime < 0) never finishes, so the next task must have `WaitForPreviousTask = false`. `AimAtTarget` replaces a `SetLookAtTask` head target with the target root.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Button does nothing, no log | No Inputs row for the ItemActionID; item not equipped; Set inactive; Manager disabled/Locked; ID blocked; higher-priority Main Action playing; Fast Weapons yield | Turn on the Action `debug` + Manager *Debug* tab; check each gate in [actions-and-sets](reference/actions-and-sets.md) |
| `X cannot be activated yet. Time remaining` | Action `Rate (CoolDown)` | Lower Rate; use `Update Rate` for auto-fire |
| `-> [X] yields to [Item] → [Action] Priority: [a > b]` | Cross Item Priority | Expected; adjust priorities or turn the Manager toggle off |
| Parry and Attack both fire | Different ItemActionIDs on one button | Same ID + priority, or Block Actions |
| Attacks stay blocked / unblocked too early | Unblock on On Action Released of a Secondary | Move to On Action End / keep on the Master |
| Weapon offset wrong on another character | Offsets are per character asset | Author the entry in that character's `SuperItemOffsets` |
| Wrong arm pose | Item Type not handled by the Animator | Use `Item Type Override` on the offset row, or add states |
| `Holster [X] NOT Found! <<Dropping Item>>` | Item's Holster ID missing on the Manager | Add that holster (or change the item's Holster) |
| Inspector `Item [X] uses [Right Hand] instead of [Head]`; item never equips on a creature (no log) | Character lacks the item's Equip Point | Add an Equip Point Equivalent on its Item Offsets asset |
| Stored item drops or vanishes instead of holstering | Equip Point `On Store` = Drop / Hide, or holster full (oldest is dropped) | Set `On Store` = Holster; raise `Capacity` |
| `IsActionPlaying(x, null)` does not compile (ambiguous call) | Two overloads (single ID / ID list) | Cast `(ItemActionID)null` or use `IsAnyActionPlaying()` |
| `The Mode Processor cannot find the Mode X in the Animal Modes` | Character lacks the Mode | Add the Mode on MAnimal |
| Melee no damage | No Trigger on the Action, no `AttackTriggerBehaviour` on the state, damager `profile`/proxy ID mismatch, hit layer, target lacks `MDamageable` | Fix wiring; AI hit layers = Default + Item + Animal |
| Damage ignores the weapon's Attack | `Source Stats` empty (reads the wielder) | Point Source Stats at the item's Stats, Parent Link Additive |
| `The Projectile Processor requires a Pouch Manager fire the projectiles…` | No Pouch / no ammo row | Add Pouch + row, or use Prefab mode |
| Bow won't fire with arrows in pouch | `Has Ammo` condition checks another Projectile ID | Retarget condition |
| Charge resets before the release animation | `Reset On` = Action Released | Use Action End |
| Items vanish entering a State/Mode | `No Items In State/Mode/Stance` | Expected; `Fast Equip Back` for instant return |
| Weapon stores itself after idling | `Auto Holster Time` 3 s | Set 0 to disable |
| `[Fast Weapons] … SKIPPED: <reason>` | A veto (hands blocked, item mid-action on the same button, draw in flight…) | Read the reason |
| `Failed to play. Its already preparing another Mode [Skip] [0.00]` | Two Modes prepared in one frame (a Forced Mode fired from inside another Mode event) | Defer your call one frame |
| Enemy switches the player's camera to aim | Listener FilterMode = Ignore | MustMatch + player owner, or strip AI item MEvents |
| AI archer aims but never shoots | Shoot task waits for the endless Aim task | `WaitForPreviousTask = false` |
| `The IK Set Profile [X] is used un-copied by …` | `Runtime IK` off on an item used by two characters | Turn Runtime back on |

## Legacy Weapon Manager

`MWeaponManager` with `MMelee` / `MShootable` / `MBow` is the old hard-coded system; Super Item replaces it with generic items. Use one manager per character — both answer the Animator's attack-trigger messages. Class-by-class mapping: [reference/manager-and-item.md](reference/manager-and-item.md).

## Verification

- **Item inspector** lists every processor's `Validation()` result as `⚠[Set - Action - Processor] <<message>>` (plus `<<Processor Missing>>` for empty slots and Triggers that are not children of the item); use its **Refresh** button and fix all before playing.
- **Manager inspector** shows its own report above the tabs: errors (break at runtime) and warnings (missing references, unknown input names, missing Animator parameters…), with **Refresh**.
- **Manager ▸ Debug tab**: `Debug Log` prints Equip/Holster/Drop/Auto Store decisions (prefix `[<character>] - [SIM] →`), e.g. `[Equip Sword (SI)] → [Side: Right]`, `[Auto Holster] [X] idle for 3.0s → Store`; in Play Mode it shows the live equip points, holsters and items, and **Test Actions** (`Play` / `Hold` / `Release` per Action ID) to fire an Action without the input device.
- **Action `debug`** prints `[Item] Action Start: Name`, `Action Exit`, failed owner/target/set conditions and priority yields.
- **Item `debug`** prints `[SI: item] → [Equipped by …]`, Set auto-activations and physics-force hits.
- Play test in this order: pick → equip (animation, hand offset, arm pose) → each Action (press, hold, release) → holster input → drop → re-pick; with an AI, confirm the player's camera/UI do not react to the AI.
