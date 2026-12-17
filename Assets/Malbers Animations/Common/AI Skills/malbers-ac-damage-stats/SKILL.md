---
name: malbers-ac-damage-stats
description: Use when adding health, stamina, mana or any value to a Malbers Animal Controller (AC) character in Unity, or working on damage, hit reactions, friendly fire, death and respawn - Stats, Stat, StatID, IMStat, StatModifier, StatOption, ModifyStat, StatReaction (Stat Modify), C_Stats2, Stat Parent Link, Max Value modifiers, MDamageable, MDamageableProfile, IMDamage, MDamager, MAttackTrigger, AttackTriggerBehaviour, MProjectile, MExplosion, StatElement / ElementMultiplier, critical and miss chance, Don't hit Allies, MDirectionalDamage, Death / RagdollDeath state, MRespawner, MRespawnerNPC, SimpleRespawner, MCheckPoint, SurfaceEffects, EffectManager, StatMonitorUI, MFloatingNumbers, StatUnitUI, UI Health Stat MEvent. Also for symptoms like "attack does not damage", "health does not drop but the hit animation plays", "character dies on spawn", "AI cannot hit the player", "enemies hurt each other", "enemy damage moves the player's health bar", "no respawn after death", "One of the Stats has an Empty ID".
---

# Animal Controller Damage & Stats

## Overview

Three components carry the whole system, and none of them know about `MAnimal`:

1. **`Stats`** (`Malbers/Stats/Stats Manager`) holds a list of `Stat` entries keyed by a **`StatID`** asset (Health, Stamina, Mana...). Each Stat has Value/Min/Max, a Multiplier, regeneration/degeneration coroutines, an Immune timer and UnityEvents (full, empty, below, above, value changed).
2. **`MDamageable`** (`Malbers/Damage/MDamageable`) receives hits (`IMDamage`). It plays a **Reaction** on the character (by default a Mode Reaction that plays the **Damage** Mode), applies element and profile multipliers, then hands a **`StatModifier`** to `Stats`.
3. **Damagers** (`MDamager` subclasses: `MAttackTrigger`, `MProjectile`, `MExplosion`, the weapons) find an `IMDamage` on what they touch and call `ReceiveDamage`. Super Item weapons use processors instead (see the `malbers-ac-super-item` skill).

Death is not automatic. A Stat event (Health **On Stat Empty**) calls `MAnimal.State_Activate(Death)`. Respawners listen to `MAnimal.OnStateChange` for the Death state.

```
Attack anim (AttackTriggerBehaviour) ─► MAnimal.ActivateDamager(index,profile) ─► MAttackTrigger enabled
MAttackTrigger.OnTriggerEnter ─► IMDamage.ReceiveDamage(dir, pos, owner, StatModifier, crit, reaction, pure, element, missed)
MDamageable: CanReceiveDamage? ─► Reaction (Damage Mode) ─► element x ─► profile x ─► Stats.Stat_Get(ID).Modify()
Stat: x Multiplier, Immune check ─► OnValueChange… ─► OnStatEmpty ─► MAnimal.State_Activate(Death) ─► Respawner
```

## When to Use / When Not

Use for: adding Health/Stamina/Mana, making anything deal or receive damage, resistances, hit reactions, death, respawn, health bars, stat pickups and zones, fall damage, stamina costs.

Not here:
- The Damage / attack Modes themselves, combos, block and parry animations, `MDirectionalDamage` setup on a Mode: **`malbers-ac-modes`**.
- Super Item weapons (Do Damage processor, projectiles fired by items, hit layers on the manager): **`malbers-ac-super-item`**.
- MEvent / MEventListener mechanics, Reactions2 and Conditions2 in general: **`malbers-ac-events-scriptables`**.
- Death state tuning (Tags, General modifier), custom States: **`creating-animal-states`**.
- AI targeting and brains (who attacks whom): **`malbers-ac-ai`**. Rider/mount damage: **`malbers-ac-riding`**.
- Hub, Animator contract and `MAnimal` API: **`malbers-ac-core`**.

If you can reach the Unity Editor (for example through an MCP for Unity server), inspect the live prefab or scene first: the `Stats` list, the `MDamageable` tabs, the attack trigger layers. Edit prefabs through `SerializedObject` / `PrefabUtility`, never by hand-editing YAML.

## Workflows

### 1. Health + Stamina on a new character

1. On the character root (the `MAnimal` GameObject) add `Malbers ▸ Stats ▸ Stats Manager`.
2. Open the component's context menu (the ⋮ button on its header) and run, in order:
   - `Create/Health` (Value 100, Disable On Empty on, Immune Time 0.1)
   - `Create/Stamina` (Value 100, Regenerate on, Regen 40, Degen 20, Regen Wait 2, Above 15, Below 10, Immune Time 0.5)
   - `Connect/Health Empty to Death State` (Health **On Stat Empty** → `MAnimal.State_Activate(Death)`)
   - `Connect/Health to UI Events` and `Connect/Stamina to UI Events` (player only, see workflow 7)
   - `Connect/Stamina to Animal Sprint` (workflow 6)
   These look up the `Health`, `Stamina`, `Mana` StatIDs, the `Death` StateID and the `UI Health Stat` / `UI Stamina Stat` / `UI Mana Stat` MEvents **by asset name**; if you renamed them, the menu silently does nothing.
3. Add `Malbers ▸ Damage ▸ MDamageable` to the **same GameObject as `MAnimal`**. Its `Reset()` fills Damage Reaction and Critical Reaction with a Mode Reaction playing the `Damage` ModeID, Surface = `Flesh`, and finds (or adds) the `Stats`.
4. Make sure the `MAnimal` has a **Damage** Mode with abilities and a **Death** State (copy them from `Human Base` or `Wolf Lite` under `Assets/Malbers Animations/Animal Controller/`).
5. Put the character on the **Animal** layer (index 20; the asset creates Animal 20, BodyPart 15, Enemy 23 and Item 30 on import).

Fastest path: make a Prefab Variant of `Human Base.prefab` / `Wolf Lite.prefab`, which already have all of this wired.

### 2. Make a weapon / body part deal damage (Attack Trigger)

1. Child GameObject on the bone → `Malbers ▸ Damage ▸ Attack Trigger`. `Reset()` adds a disabled trigger BoxCollider, moves the object to *Ignore Raycast*, sets Target Stat `Health` / `Value/Substract[-]` 10–10, uses the shared **`Hit Layer`** LayerVar and picks the Owner (closest `IObjectCore` parent, else the root).
2. **General** tab: set **Index** (1, 2, 3... one per limb/weapon; 0 and -1 are reserved) and check **Hit Layer**. **Don't hit Allies** skips targets sharing a Malbers Tag with the Owner.
3. **Damage** tab: *Target Stat On Enter* (a `StatModifier`), optional *Target Stat On Exit*, *Pure Damage*, *Element*, Critical Chance/Mult, Miss Chance.
4. In the attack animation state add the StateMachineBehaviour **`AttackTriggerBehaviour`**: `AttackTrigger` = the Index, `Profile` = 0 (or a Damager Profile index), `AttackActivation` = normalized time window (default 0.3–0.6). Use `AttackTriggers_Behaviour` for several windows in one clip.
5. `MAnimal` collects every `IMDamager` child once at startup and sets itself as their Owner. If you add triggers at runtime, call `animal.UpdateDamagerSet()`.
6. Traps and props with no animator: tick **Active** on the trigger so it is always on.

### 3. Resistances, weaknesses and immunity

| Goal | Where | How |
|---|---|---|
| Fire does 0 (or x2) | MDamageable ▸ General ▸ Multipliers ▸ **Elements** | Add `StatElement` + **M** = 0 (immune) / 2 (weak) / 0.5 (resistant). Element assets: `Common/Assets/Stats/Stats Element/` or `Create ▸ Malbers Animations ▸ ID ▸ Element` |
| All damage x0.5 | MDamageable **Multiplier** (Default profile) or a Profile's Multiplier | Skipped when the damager has **Pure Damage** |
| Take less from everything, incl. pure | `Stat` **Mult** on the Health stat | Scales *every* `Modify`, healing included |
| Ignore hits while dodging / from the front | MDamageable **Can Receive Damage** conditions (or per Profile) | Fires `OnDamageIgnored`, no reaction, no stat change |
| Temporarily invulnerable | `Stats.Stat_Immune_Activate(Health)` / Stat Option `Inmune` | Stat ignores Add/Set/Substract; **the hit reaction still plays** |
| Totally untouchable | Disable the `MDamageable` component | `ReceiveDamage` returns immediately |
| Block / Parry | MDamageable **Profiles** tab + `Damageable Set Profile` reaction or `DamageableBehaviour` on the animation | Profile swaps multiplier, reactions, elements and conditions |
| No friendly fire (wolf pack, enemy squad) | Damager ▸ General ▸ **Don't hit Allies** | Give every member a `Tags` component with a common Tag (e.g. `Enemy`). Works on attack triggers, projectiles and explosions |

An element multiplier of 0 still plays the Damage reaction and fires `OnReceivingDamage(0)`. For "no flinch" use a Profile whose Damage Reaction is empty, or Can Receive Damage conditions.

### 4. Heal zone, pickups, damage zones

- **One-shot pickup:** copy `Common/Prefabs/Stats/Health Pack (+20).prefab`: `Trigger Enter` (Layer = Animal) whose *Enter Collider Reaction* is `Malbers/Stats/Stat Modify` (Health, `Value/Add[+]`, 20). Variants: `Health Pack (Full)`, `Health Increase Max (20)`, `Stamina Increase Max (+40)`.
- **Heal while inside:** `Malbers ▸ Animal Controller ▸ Zone2 (Reaction Zone)` with **Enter Reaction** = Stat Modify (Health, `Regenerate/Value`, rate) and **Exit Reaction** = Stat Modify (Health, `Regenerate/Default`) + (Health, `Regenerate/Stop`) if the Stat did not regenerate before. Stat Modify finds the `Stats` on, above or below the entering animal.
- **Tick damage/heal without a hit animation, or with one:** [templates/StatZone.cs.txt](templates/StatZone.cs.txt).
- From code or a UnityEvent: `Stats.Stat_ModifyValue(StatID, float, StatOption)`, a `ModifyStatSO` asset (`Create ▸ Malbers Animations ▸ Modifier ▸ Stat`, e.g. `Common/Assets/Stats/Add 10 Health.asset`), or the `ModifyStat` component (`Malbers/Stats/Stats Modifier`).

### 5. Fall damage

Built into the **Fall** state (Fall ▸ *Fall Damage* header): `AffectStat` = Health, `FallMinDistance` (5), `FallMaxDistance` (15). On landing, if the fall is longer than Min, the Stat loses `distance*100/Max` percent (clamped to 100 → Max or more kills). It modifies `Stats` directly, so **no MDamageable reaction** plays; use the Fall `landStatus` exit statuses for a hard-landing animation.

### 6. Sprint consumes stamina

`Connect/Stamina to Animal Sprint` wires: Stamina **On Stat Below** → `MAnimal.UseSprint = false`, **On Stat Above** → `UseSprint = true`, and `MAnimal.OnSprintEnabled` → `Stats.Stat_Pin(Stamina)` + `Stats.Stat_Pin_Degenerate(dynamic bool)`. Set the Stamina Degen Rate > 0 and Regenerate on. Below/Above are percents while the **%** toggle is on. For per-action costs (dodge, jump) use a `Stat Modify` reaction (`Value/Substract[-]`) on the Mode plus a `General/Stats` condition (`C_Stats2`) so it cannot activate without stamina (the Human Base Dodge does this) — see `malbers-ac-modes`.

### 7. Health bar for the player only

- **Player HUD:** `Common/Prefabs/Stats/UI/Slider Health UI.prefab` (MEventListener on `UI Health Stat`), `Slider Stamina UI`, `Slider Mana UI`, `Hearts Bar (UI)` (`StatUnitUI`). The player's Health Stat invokes `UI Health Stat` from **On Value Change Normalized** (and On Stat Full). `Human Base` calls `UI Health Stat.SetSender(<its transform>)` right before `Invoke`.
- MEvents are global: **an AI that invokes `UI Health Stat` moves the player's bar**. Remove those calls from every AI prefab (see `malbers-ac-ai`), or set the HUD listener's **Filter Mode** = `MustMatch` with **Owner Filter** = the player.
- **Enemy bars / floating numbers:** `Enemy UI Stats Group.prefab` (`StatMonitorUI` on the `Enemy Health Set` RuntimeStats + `MFloatingNumbers` on `Enemy Damageable Set`) and `Enemy Search Health.prefab`, a sphere `TriggerProxy` child of the player that `Item_Add`/`Item_Remove`s nearby enemies into both sets.
- Code-driven bar with no MEvent: [templates/StatBarBinder.cs.txt](templates/StatBarBinder.cs.txt).

### 8. Death and respawn

1. Health **On Stat Empty** → `MAnimal.State_Activate(Death)` (workflow 1). `Human Base` also disables its `MDamageable` there (the respawners enable it again through `Restart()`).
2. `Death` state (`Death/Death (Animation)`) is Persistent, stops Modes, disables input, then after `DelayFrames` optionally disables colliders / every component / the animal (`disableAnimal`, `disableAnimalTime` 5). `RagdollDeath` (`Death/Ragdoll Replace`) swaps in a ragdoll prefab.
3. Scene object: `Malbers ▸ Animal Controller ▸ Respawner` (`MRespawner`). Leave **Player** empty to find the GameObject tagged with the `Player` Tag (a `Tags` component), or assign a prefab (re-instantiated each time) or scene object (reset in place). Set **Respawn State** (e.g. Idle), **Respawn Time** (4), **Restart Scene**.
4. `Malbers ▸ Animal Controller ▸ Check Point` (`MCheckPoint`, trigger collider) moves the respawn point when the player enters.
5. NPCs: `MRespawnerNPC` (re-enables the `MAnimalBrain`); minimal: `SimpleRespawner`.

Respawning a scene object calls `Restart()` on every `IRestart` below the animal (all three respawners do): `Stats` (Active = true, value reset) and `MDamageable` (enabled again, back on its Default Profile, buffered damage cleared; a Damageable disabled in the Inspector stays disabled). Anything else you disabled on death yourself (weapons, AI, IK, child objects) must be re-enabled from `MRespawner.OnRespawned`, or from Health **On Stat Full** (reset to Max fires it).

## Cheat Sheet

| Task | Call / asset |
|---|---|
| Read a stat | `stats.Stat_Get(id)` → `IMStat` (`.Value`, `.MaxValue`, `.NormalizedValue`, `.IsEmpty`) |
| Damage with reaction | `IMDamage.ReceiveDamage(StatID, amount)` or the 9-argument overload |
| Change without reaction | `stats.Stat_ModifyValue(id, v, StatOption.SubstractValue)` |
| Set / reset | `Stat_SetValue`, `Stat_Reset_to_Max`, `Restart()` |
| Start/stop regen | `Stat_Regenerate_On/Off`, `Stat_Degenerate_On/Off` |
| Stackable Max bonus (level, buff, gear) | `if (stats.Stat_Get(id) is Stat s) s.SetMaxModifier(source, +20);` / `RemoveMaxModifier(source)` |
| Buffered multi-part hit | `MDamageable.PrepareDamage(...)` overloads, applied next frame |
| React to damage in code | `MDamageable.DamageReceiving` / `DamageReceived` C# events (`MDamageable`, `in DamageData`) |
| Switch damage profile | `MDamageable.Profile_Set("Block")` / `Profile_Restore()` |
| Enable attack triggers | `MAnimal.ActivateDamager(index, profile)`: -1 all, 0 none |
| Critical chance from code | `damager.CriticalChance`; check `CriticalChanceReference.UseConstant` first (a FloatVar is shared) |
| AI | Brain task `Set Stat`, decision `Check Stat` (`Create ▸ Malbers Animations ▸ Pluggable AI ▸ ...`) |

References: [reference/stats-api.md](reference/stats-api.md) · [reference/damage-pipeline.md](reference/damage-pipeline.md) · [reference/ui-effects-respawn.md](reference/ui-effects-respawn.md)

## Hit Layers (the #1 "no damage" cause)

| Who | Hit mask must include |
|---|---|
| Player attack triggers / weapons | The layers enemies live on (shipped `Hit Layer` LayerVar = Default, Animal, Enemy, Item) |
| **AI characters** (Attack Triggers, `SuperItemManager` *Override Item Layer*, `MWeaponManager` *Override Weapon Layer*) | **Default + Item + Animal** at minimum: the player lives on Animal |
| Zones / pickups detecting characters | Animal (Zone2 default) |

- The shared **`Hit Layer`** LayerVar (`Common/Scriptable Assets/IDs/Layers/Hit Layer.asset`) is used by every new damager. Editing that asset, or writing through `IMLayer.Layer` on a trigger that uses it, changes every character's attacks. Give AI triggers a **constant** mask (`UseConstant = true`).
- An AI cloned from a player keeps the player's mask and cannot hit the player until you change it. Both item managers copy their override onto unarmed Attack Triggers at Awake, but author the masks on the prefab too so the inspector tells the truth.
- `MAttackTrigger` copies its Hit Layer into its `TriggerProxy` in `Awake`; changing `m_hitLayer` later in Play Mode does not affect the proxy. Change masks at edit time.

## Rules the Code Enforces

- **The target Stat must exist.** A damager targeting a Stat the victim lacks (or a victim with no `Stats`) still plays the reaction and the damage events, but no Stat changes and `MDamageable` logs a warning once per Stat ID (`... has no Stat with that ID. The Stat was not modified.`).
- **Reaction first, stat second.** The Damage reaction plays before the Stat is modified, so an Immune / disabled / zero-damage hit still flinches. The killing blow plays the Damage Mode, then Death takes over.
- **Order of multipliers:** Critical (damager) → Element (profile) → Profile Multiplier → Stat Mult. *Pure Damage* skips Element and Profile, never the Stat Mult.
- **`Disable On Empty`** deactivates the Stat at Min: it ignores healing until `Restart()`, `Stat_Enable` or `Active = true`.
- **Immune Time** starts after every successful `Modify`; during it Add/Set/Substract modifiers are ignored (regeneration still runs).
- **Events fire two frames after enable** (`ValueEvents`): a Stat serialized at Value 0 fires On Stat Empty at startup. Turn off **Options ▸ Events On Enable** on a Stat to skip that startup pass.
- **`PinnedStat` is overwritten by every `Stat_Get`**, including the one inside `ReceiveDamage`. Use `Stat_Pin` + `Stat_Pin_*` only back-to-back in the same UnityEvent.
- **`Stat_Get` returns `IMStat`**, not `Stat`: `Stat s = stats.Stat_Get(id)` no longer compiles; use `var`/`IMStat`. Only `stats.stats` (the authored `List<Stat>`) is the concrete type.
- **A Stat with Min = Max = 0 has no range:** never clamped, never Empty/Full (used for `[Attack]`).
- **Directional Damage** reads `animal.GetComponent<IMDamage>()`: the `MDamageable` must sit on the `MAnimal` GameObject.
- **`dontHitOwner`** skips everything under `UserGo`; `MAnimal` sets itself as `UserGo` of every child damager at startup.
- Disabling the `Stats` component makes `StatModifier.ModifyStat` do nothing.
- Persistent UnityEvent calls only run in Play Mode: testing Stat events at edit time proves nothing.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Trigger touches enemy, nothing happens | Hit Layer misses the victim's layer; trigger Index 0; no `AttackTriggerBehaviour` | Fix mask; Index ≥ 1; add the behaviour with the same index |
| AI swings pass through the player | AI still uses the player's mask | Default + Item + Animal, constant, on triggers and item manager |
| Warning `has no Stat with that ID` (older versions: `NullReferenceException` in `MDamageable.ReceiveDamage`) | Victim `Stats` lacks the Target Stat | Add the Stat or change the damager's Target |
| Hit animation plays, health unchanged | Immune Time, Stat immune/disabled, element M=0 | Check the Stat Options and Elements |
| Health drops, no hit animation | Empty Damage Reaction, no Damage Mode on MAnimal, `Can Receive Damage` failing | Add the Mode Reaction/Mode |
| Character dies on spawn | Health Value 0 (a new Stat row starts at 0) | Set Value = Max or Reset On Enable = Reset To Max |
| Heals do nothing after death | Disable On Empty | `Restart()` / `Stat_Enable` |
| Enemy damage moves the player HUD | AI prefab invokes `UI Health Stat` | Strip it or use MustMatch owner filter |
| Immortal after respawn | Respawned without a respawner (your own code), or the `MDamageable` was disabled in the Inspector | Call `Restart()` on every `IRestart`, or re-enable it in `OnRespawned` / On Stat Full |
| No respawn | No `Player` tag on the player; Ragdoll Death with Destroy Animal | Read the `[Respawner]` warnings |
| Two hits per swing | Two triggers share the Index (each one hits once; the trigger's `TriggerProxy` already counts a character once per activation, whatever its collider count) | Give each trigger its own Index; `Prevent Duplicate Damage` makes one Attack Trigger hit each character once per activation (Hit Boxes count as their Root) |
| `One of the Stats has an Empty ID` (Stats below that row do not work) | A Stat row with no StatID; initialization stops at it | Assign or delete the row |
| Enemies of the same pack hurt each other | Their attacks hit anything in the Hit Layer | **Don't hit Allies** + a shared Malbers Tag (workflow 3) |
| Floating damage numbers are blank | Number prefab uses a legacy UI `Text` | Use a TextMeshPro text |

## Verification

- **Stats:** click the debug icon next to `[Health Properties]` in the Stats inspector. Console lines look like `[Player Health] - [Initialized]`, `[Active: False]`, `[Regenerating: Yes]`, `[Is Inmune: True]`, `[Linked to Parent [Steve]]`. In Play Mode the inspector shows `Pin Stat:`.
- **Damager:** tick its **Debug** toggle: `[Sword] → [Do Damage to [Enemy]]`, `[Damage Ignored by [Enemy]]`, `[Setting Profile 2]`, `[Apply Force to [Crate]]`. `Attack trigger <name> need a Collider` means `Trigger` is empty.
- **Trigger gizmos:** `Tools ▸ Malbers Animations ▸ Debug Gizmos [On]` adds `MALBERS_DEBUG`, then triggers draw while their inspector is expanded.
- **MDamageable:** in Play Mode the inspector shows *Current Profile*; `LastDamage` holds the final value, element, critical and reaction.
- **Respawn:** `[Respawner] There's no Player assigned and no GameObject with the Tag [Player] was found in the scene...`, `[CheckPoint] <name> was disabled since there's no active Respawner on the scene`.
