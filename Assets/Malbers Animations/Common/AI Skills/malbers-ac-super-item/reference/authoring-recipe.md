# Authoring a new Super Item (clone a sibling demo item)

Building an item from an empty GameObject is possible, but cloning the closest demo item keeps dozens of wired details (Modes, Charge Stats, IK profiles, sounds, MEvents, Trigger Proxies) that are easy to miss.

## Pick the sibling to clone

Demo items: `Assets/Malbers Animations/Animal Controller/Super Item/Super Items/Items/`

| Prefab | Item Type (ID) | Action Sets → Actions (priority, `*` = secondary of the row above) | Clone for |
|---|---|---|---|
| `Axe (SI)` | Melee (100) | *Attack And Block*: Block (1), Parry\* (1), Attack (0), Execute (0), Charge Attack (0) · *Dual Weilding* · *Riding* · *Choop Wood* | One-handed melee with block/parry/combo |
| `Sword (SI)` | Melee (100, inherited) | prefab **variant of Axe (SI)** — same Sets | One-handed swords |
| `Dagger (SI)` | Dagger (104) | *Default*: Attack (1), Throw (0), Execute (2) · *Dual Weilding* | Light melee, dual wield |
| `Spear (SI)` | Spear (101) | *Default*: Attack (1) · *Riding* | Polearms, mounted melee |
| `Two_Hand Axe (SI)` | 2HandAxe (102) | *Default*: Attack (0) · *Riding* | Two-handed weapons |
| `Shield SI` | Shield (600) | *Default*: Block (1), Parry\* (1) | Off-hand defensive items |
| `Bow (SI)` | Bow (200) | *Bow Default*: Aim (2), Charge & Fire\* (2), Quick Fire (0), Special 1 (1), Special 2 (1) | Charged ranged weapons |
| `Pistol (SI)` / `Rifle (SI)` | Pistol (300) / Rifle (301) | *Default*: Aim (0), Fire\* (0), Reload (1) | Guns with chamber + reload |
| `Throw_Axe (SI)` | Melee (100) | *Default*: Attack (1), Throw (0), Execute (2) · *With Shield* · *Riding* | Melee that can also be thrown |
| `Rock (SI)`, `Fireball (SI)` | Throwable (400) | *Default*: Aim (2), Throw\* (2) | Aim-and-throw, spells |
| `Torch (SI)` | Torch (103) | melee-style | Non-weapon held props with light attacks |

Super Item IDs: `Animal Controller/Super Item/Super Item ID/` (Melee 100, Spear 101, 2HandAxe 102, Torch 103, Dagger 104, Dual Melee 105, Bow 200, Pistol 300, Rifle 301, Gun 320, Throwable 400, Shield 600, Staff 700, Spell 11, Unarmed 15). Item Action IDs: `Common/Scripts/Super Item/Item Actions/` (Attack 1, Aim 2, Parry 3, Attack Heavy 4, Reload 5, Interact 6, Attack Light 7, Block 8). Projectiles live in `Super Items/Projectiles/`.

Character prefabs already set up: `Animal Controller/Human/Human Base (Super Item)` (and its Player/AI/Steve/Mixamo/Synty variants), `Horse AnimSet Pro/4 - Prefabs/Rider/Rider Base (Super Item)`. Start scenes: `Animal Controller/1 - Demos/-- 01 Main Demos --/1 - PlayGround Human (1 - Holsters) (SUPER ITEM).unity`, `… (3 - Assasin Creed) (SUPER ITEM).unity` (Fast Weapons), `Animal Controller/Super Item/Demo Test (Super Item).unity`.

## Steps (inspector)

1. **Duplicate** the sibling prefab (Ctrl+D in the Project window), rename it, swap the mesh child. Keep the root `SuperItem`, `Rigidbody`, colliders, `Stats` and Trigger Proxy children.
2. **IDs**: if it is a new family, create a Super Item ID (`Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ Super Item ID`) and a Projectile ID if it shoots (`… ▸ ID ▸ Projectile`). Item Action IDs: `… ▸ Super Item ▸ Item Actions ID`; a new one also needs a row in every character's Manager **Inputs** tab (or an **Action Equivalent** on that character's Item Offsets asset mapping one of its existing input Actions to it). Equip Point IDs: `… ▸ Super Item ▸ Equip Point ID` (set its `Side`).
3. **General tab**: `Item Type`, `Equip Point`, `Holster`, `Can Be Equipped With` (empty = unique), `Equip/Unequip Mode`, `Equip Duration`, `Stance`, `Strafe`.
4. **Offsets**: select the character, put the item on the Equip Point / Holster row in the Manager (or use the item's **Equip in Char** button), turn on the **Edit Offset in Item** toggle on the list header and move it with the Scene handles (edit mode). The entry is written into the character's `SuperItemOffsets` asset for this Item Type (per character rig). In Play Mode, pose the held item by hand and press **Update Runtime Offset** (Manager Equip Points/Holsters tab, or the item inspector) to save it. For a new rig press **Duplicate** next to the asset field first so the shared asset is not changed. A character without the item's Equip Point (a quadruped) needs an **Equip Point Equivalent** on its offsets asset (e.g. Right Hand → Head), then an offset entry for that point.
5. **Animator arm pose**: the equipped item's type ID (or the offset row's `Item Type Override`) is written to `Left Item Type` / `Right Item Type`. The Super Item Animator controller (`Animal Controller/Super Item/AC Human v6.controller`) reacts to the shipped item-type IDs; a new ID needs its own arm-pose states or an `Item Type Override` pointing at an existing ID.
6. **Sets & Actions**: rename Actions, retarget `ID`, `Priority`, `Master Action`, processors (Mode + Ability indexes, Projectile ID, Charge Stat…), **conditions** and **reactions** (see traps).
7. **Damage**: melee → Trigger Proxy on the Action + `Damager/Do Damage (Attack Stat)`; ranged → `Projectile/Fire` (+ Pouch ammo row on the character, or Prefab mode). Put an `[Attack]` Stat on the item's `Stats` (see SKILL.md, Damage).
8. **Ammo**: add a Pouch `ammo` row for the new Projectile ID on every character that will use it (or tick `Infinite`).
9. Save, play the Holsters SUPER ITEM scene, place the prefab as a world pickup, pick → equip → use → holster → drop.

## Editing items from an editor script (agents with Unity access)

Never hand-edit prefab YAML. Use `PrefabUtility.LoadPrefabContents(path)` → `SerializedObject` → `ApplyModifiedProperties` → `PrefabUtility.SaveAsPrefabAsset` → `UnloadPrefabContents`. Property paths: `actionSets.Array.data[s].actions.Array.data[a].processors.Array.data[p]`.

| Trap | What happens | Correct way |
|---|---|---|
| **ReferenceVar fields** (`IntReference`, `FloatReference`, `BoolReference`, `StringReference`, `TransformReference`…) — e.g. `AbilityIndex`, `Duration`, `Charge`, action `name`, `active`, `rate`, `fastEquip`, `ProjectileParent`, `m_UI` | Setting `.intValue`/`.floatValue` on the field itself is silently ignored | Write `X.FindPropertyRelative("ConstantValue")` and make sure `UseConstant` is true (or assign `Variable` for an asset) |
| **New managed reference** (processor, condition) | – | `prop.managedReferenceValue = Activator.CreateInstance(type)` then set fields with `FindPropertyRelative`. `execute` is the int flag (1 start, 2 updated, 4 released, 8 trigger enter, 32 animation, 256 action end) |
| **`arraySize++`** | Unity copies the previous element into the new slot (only zero-initialised when the array was empty) | Reset every copied field, `UseConstant` flags and UnityEvent call lists; give new processors a fresh `managedReferenceValue` |
| **Copied conditions** | A cloned Action keeps `ConditionsOnOwner` such as `C2_Pouch_HasAmmo` pointing at the sibling's Projectile ID → the new weapon refuses to fire when the sibling's ammo is empty | Retarget every condition ID (and reaction targets) |
| Prefab assets on equip points | Allowed — `Item_Instance` instantiates them | – |

## Behaviour traps when retargeting

- **Throw/Fire while an Aim is held**: the playing Aim is the item's Main Action; any Action of the same item with a LOWER priority cannot start, and this veto logs nothing even with the Action `debug` on. Give the throw Action priority ≥ the Aim's (this applies to a Secondary of the Aim too — the demo Rock/Fireball use Aim 2 / Throw\* 2), and set its Play Mode processor **Forced** so its ability interrupts the aim ability.
- **Teardown on the shared button-up**: with Press/Up/LongPress rows on one button, a processor flagged **On Action Released** on a Press-driven Action runs on the same release that starts the Up-driven Action (e.g. the Parry's release unblocking the Sword's attack while Block is still held). Put teardown (Unblock, restore profile) on **On Action End**, and keep Block/Unblock pairs on the Master Action.
- **Block Actions IDs** match by asset: blocking `Attack` does not block `Attack Light`. Use Exclude mode to block "everything but".
- **Priority does not cross items for different IDs** — two items answering different IDs on one button both start unless a Block Actions processor or the Manager `Action Conditions` stop them.
- **UnityEvent persistent calls (General/Unity Event, OnEquip…) are Runtime Only**: they never fire at edit time, so edit-mode tests look broken. Test in Play Mode.
- **A held Action re-arms after an unrelated Mode End** (one frame later, only if nothing else took over). An ability forced from outside (hit reaction, Mode Behaviour exit handoff) therefore wins; if you see `Failed to play. Its already preparing another Mode [Skip] [0.00]`, the `[0.00]` means two Modes were prepared in the same frame — look for a Forced Mode fired from inside another Mode's start/end.
