# SuperItemManager, SuperItem, Equip Points, Holsters, Offsets, Pouch

Namespace `MalbersAnimations.Items` (IDs such as `SuperItemID`, `ItemActionID`, `EquipPointID`, `HolsterID`, `ProjectileID` live in `MalbersAnimations`).

## SuperItemManager (character) — `Add Component ▸ Malbers/Interaction/Super Item Manager`

`[DefaultExecutionOrder(1500)]`. Must sit on the same GameObject as the character's **Animator** (the `AttackTriggerBehaviour` state behaviours find `IMDamagerSet` components with `animator.GetComponents`), next to `MAnimal`.

Inspector tabs: top row **General · Equip Points · Holsters · Inputs**, bottom row **References · Events · Reactions · Debug**.

| Tab | What is on it |
|---|---|
| General | **Equip Behaviour** (Auto Equip, Use Fast Weapons, Self Store Holster, Instant Drop, Fast Equip Back, Auto Holster Time), Cross Item Priority, **Lock** (Lock Mode, On Locked), **Global Action Conditions**, **Target Interaction** (Override Item Layer, Trigger Interaction, Tags), **Animator Parameters** |
| Equip Points | Drop Point, Item Offsets asset (+ `Duplicate`) and its *Equip Point Offsets* table, No Items In State/Stance/Mode, the Equip Points list; the selected row shows `On Store`, On Equip / On Unequip reactions and the inline inspector of its Item |
| Holsters | The same Item Offsets asset with its *Holster Offsets* table, the Holsters list; the selected row shows Input, Auto Equip, Capacity, Slots, the four holster reactions and its Item |
| Inputs | Action Inputs (`ActionsInput`) and **Holster Inputs** (every holster's `Input`, also editable on the Holsters tab) |
| References | Animal, Animator (+ `Add Missing Animator Parameters (N)` button when the controller lacks them), Aim, Pouch, Combo Manager, Interactor, IK Manager, **Default Item** |
| Events / Reactions | Manager-wide item and Action-input notifications (see below) |
| Debug | `Debug Log`; in Play Mode **Test Actions** (one row per Action Input: `Play` = tap, `Hold` / `Release`; enabled when an equipped Item answers that ID) and the live Manager state (`Lock`/`Unlock`, Equip Points and Holsters with `Drop` / `Drop All`, held / hidden / focused items) |

Above the tabs the inspector shows a **validation report**: errors ("These will break the Manager at runtime": missing Animal/Animator, Equip Point with no ID/Point, Holster with no Slots, duplicated IDs, an Item sitting on the wrong Equip Point/Holster, Default Item outside the character…) and warnings (missing Aim/Pouch/Combo/IK/Interactor, no Item Offsets asset, input names not found on the input source, missing or wrong-typed Animator parameters, Capacity above the Slot count), a `Show Warnings (N)` toggle and a `Refresh` button.

Adding the component (`Reset`) pre-fills a working layout: child Transforms `Equip Point R-Hand` / `Equip Point L-Hand` under the humanoid hand bones as the **Right Hand** / **Left Hand** Equip Points (with the UI-icon and `SI Item Equipped/Unequipped` MEvent reactions), a `Drop Point` child, **Left Holster** / **Right Holster** rows (no Slots yet — add them), and the demo Action Inputs (Attack → Action1, Aim → Action2, Block → Action2, Parry → Action1, Reload, Interact, Attack Heavy → Heavy Attack, Attack Light → Light Attack).

| Field (inspector) | Default | Purpose |
|---|---|---|
| `Animal`, `Aim`, `Pouch`, `ComboManager` (required), `IKManager`, `Interactor` (read-only property, auto-found) | – | References |
| `NoItemsInState` / `NoItemsInMode` / `NoItemsInStance` (IDListCheck) | – | Entering one puts every held item away **instantly** and draws them back when it ends (opening chests, climbing…) |
| `FastEquipBack` | false | How items come back after a No Items block / Unlock: ON instant, OFF with the Equip animation |
| `InstantDrop` ("Instant Drop") | false | OFF: `Item_Drop` on an item in hand plays the item's `DropMode` first and the item leaves the hand after its `equipDuration`. ON: instant. Holstered items always drop instantly |
| `useFastWeapons` ("Use Fast Weapons") | false | Fast Weapons router. An item that is mid-Action keeps only its own presses (the button of its playing Action and Action IDs it also has); other presses can still fast draw |
| `AutoStore` ("Auto Holster Time") | 3 s | Idle seconds before an equipped item is stored with its normal Store animation. ≤ 0 disables |
| `autoEquip` (global Auto Equip) | false | ON: every picked item goes to the hands. OFF: the item's own `m_autoEquip` decides |
| `crossItemPriority` | **true** | Compare Action priority across equipped items (same Action ID only) |
| `ActionConditions` ("Global Action Conditions") | – | Global activation gate for every Item Action (e.g. *Mode NOT Playing: Dodge*) |
| `lockMode` (Holster / Hide), `OnLocked` | Holster | See Lock |
| `EquipPoints` (List<SEquipPoint>) | – | Hands etc. |
| `ItemOffsets` (SuperItemOffsets) | – | **The only source** of per-item placement for this character |
| `holsters` (List<SItemHolster>) | – | Holsters |
| `dropPoint` | – | Where dropped items appear |
| `DefaultItem` (*References* tab) | – | Fallback item (e.g. `Unarmed (SI)` child of `Human Base (Super Item)`) equipped whenever no Equip Point holds an item. Must be a child of the character under active parents (it is equipped in place, never instantiated and never placed on an Equip Point, so it does not count in `EquippedCount`; a disabled parent logs `Default Item [X] cannot be equipped: it is inactive in the hierarchy`); give it `equipDuration` 0. Hidden while the hands are blocked (No Items / Locked) |
| `m_ItemLeftHandType` / `m_ItemRightHandType` / `m_Mirror` | "Left Item Type" / "Right Item Type" / "Mirror" | Animator parameter names (int item type per hand; mirror bool). Missing parameters are ignored |
| `selfStoreHolster` | false | Pressing a holster input whose item is already in hand stores it; OFF logs `[Holster: X] is empty (its Item is in hand) and [Self Store Holster] is OFF → holster input ignored` |
| `m_OverrideItemLayer`, `triggerInteraction`, `ItemTagInteraction` | 0 / Ignore | Hit layer written into every item's Trigger Proxies on equip (and into unarmed attack triggers on Awake). AI characters should use Default + Item + Animal layers |
| `ActionsInput` (List<IDString<ItemActionID>>) — *Inputs* tab | – | Action ID → input name |
| `debug` ("Debug Log", *Debug* tab) | false | Console log of Equip/Holster/Drop/Auto Store decisions (editor only, lines start with `[<name>] - [SIM] →`). The Debug tab also shows the live state in Play Mode |

### Manager-wide events and reactions (*Events* / *Reactions* tabs)

One place to listen to every item of the character instead of wiring the same reaction on every Equip Point, Holster or item. They fire **after** the per Equip Point / Holster / item ones.

| What happened | UnityEvent (`SuperItemEvent`, sends the item) | Reaction2 (dynamic target = that item) |
|---|---|---|
| Item equipped on any Equip Point | `OnItemEquipped` | `ItemEquippedReaction` |
| Item unequipped (a real unequip only) | `OnItemUnequipped` | `ItemUnequippedReaction` |
| Item stored in any Holster | `OnItemHolster` | `ItemHolsterReaction` |
| Item left a Holster (drawn, evicted, dropped) | `OnItemUnholster` | `ItemUnholsterReaction` |
| Item dropped to the world | `OnItemDropped` | `ItemDroppedReaction` |
| Picked item landed in the hands or a Holster | `OnItemPicked` | `ItemPickedReaction` |

Action input notifications (dynamic target = the Manager): events `OnActionPressed` / `OnActionReleased` (`ItemActionIDEvent`, send the `ItemActionID`), reactions `AnyActionPressedReaction` / `AnyActionReleasedReaction`, and `ActionReactions` (`SIActionInputReaction`: `ID`, `OnPressed`, `OnReleased` — the Reactions tab draws one Pressed/Released pair per Action Input row). They fire for every Action Input row whose input changes (whether or not an item answers it) and for `Action_Press` / `Action_Release`. Real input presses are queued and fired on `LateUpdate`, after the items handled them, so a reaction gated by `[Manager] Action Is Playing` sees the Action that the press started. A press is ignored while Locked; a release always goes through.

### Public API (selected, all verified)

| Member | Notes |
|---|---|
| `bool Item_Pick(SuperItem)` / `Item_Pick(SuperItem, bool equip)` | Plays the item's `PickMode`, waits `PickDuration`, then equips or holsters. Refused while Locked, owned by another Manager, or already being picked by someone else |
| `Pick_and_Equip(SuperItem)`, `Pick_and_Holster(SuperItem)` | |
| `Item_Equip(SuperItem, bool Fast = false)`, `Item_Equip(GameObject)` | Draw (plays `EquipMode` with Ability = holster anim ID × (+1 left / −1 right) unless Fast or `equipDuration` 0) |
| `Item_Equip_From_Holster(SuperItem)` / `(HolsterID)` | Holster version draws every item stored in it; empty + Self Store → stores the held item |
| `Item_Draw_From_Holster(HolsterID)` | Draw only (never stores back) — for mobile buttons firing on every touch |
| `Item_Unequip(SuperItem)` | **Store**: plays the store animation, then puts the item away as its Equip Point's `OnStore` says (Holster → `UnequipMode` animation; Drop → the item's `DropMode`; Hide) |
| `Item_Holster(SuperItem / GameObject)`, `Item_HolsterAll()`, `Item_HolsterAll(IDList<SuperItemID>, bool include)`, `Item_HolsterAllBut(SuperItem)` | Instant store to the holster (drops the item with `Holster [X] NOT Found! <<Dropping Item>>. Please add [X] to your Super Item Manager` when there is no matching holster) |
| `Item_UnHolster(SuperItem)` | Takes it out of the holster back to the world (physics/interaction restored, ownership released) |
| `Item_Drop(SuperItem / EquipPointID / HolsterID)`, `Item_DropAll_Equipped()`, `Item_DropAll_Holstered()` | Drop. An item **in hand** plays its `DropMode` first unless `InstantDrop` is ON (or it is mid draw/store); holstered items drop instantly |
| `Item_Release(SuperItem)` | Instant drop, no animation (cancels a pending store) |
| `Item_Instance(SuperItem)` | A **prefab** reference is instantiated automatically by Equip/Holster, so equip points can point at prefab assets |
| `bool Action_Press(ItemActionID, SuperItemID)`, `Action_Release(...)`, `Action_Tap(ItemActionID, SuperItemID, float holdTime = 0)` | Same path as a real input (`ActivateOnInput`). Press falls back to Fast Weapons when nothing equipped answers. Also fire the Manager's Action Pressed / Released events and reactions |
| `Action_Press(ItemActionID)`, `Action_Release(ItemActionID)`, `Action_Tap(ItemActionID)` | 1-argument versions for UnityEvents / MEventListeners (optional parameters cannot be bound) |
| `Action_Interrupt(ItemActionID = null)` | Force-stop (null = everything) |
| `bool TryGet_Action(ItemActionID, out SuperItem, out ItemAction, SuperItemID = null)` | Picks the best equipped answer (playing > can start > first) |
| Queries | `IsItemEquipped(SuperItemID)`, `Get_ItemEquipped`, `IsItemHolstered`, `Get_ItemHolstered`, `OwnsItem`, `IsAnyItemHolstered()`, `IsHolsterOccupied(HolsterID)`, `EquippedCount`, `HolsteredCount`, `Count_Equipped/Holstered/Owned(SuperItemID)`, `HasFreeEquipPoint()`, `HasFreeHolster()`, `IsItemEquippedAny(List<SuperItemID>)`, `IsItemEquippedWithTag(List<Tag>, bool all = false)`, `AnyItemInHolster(HolsterID)`, `AnyItemInEquipPoint(EquipPointID)`, `IsActionPlaying(SuperItemID, ItemActionID)`, `IsActionPlaying(SuperItemID, IDListCheck<ItemActionID>)` (Include/Exclude list, empty = any), `IsAnyActionPlaying()`, `IsEquipping`, `FocusedItems`, `DefaultItemActive`, `HandsBlocked`, `NoItemsBlocked`, `Locked`, `HandsInUse` (`ItemHands` flags), `IsHandInUse(WeaponSide)`. The two `IsActionPlaying` overloads make a literal `null` second argument ambiguous (compile error): pass a typed variable, cast `(ItemActionID)null`, or call `IsAnyActionPlaying()` |
| Equivalents | `EquipPointID MapEquipPoint(EquipPointID)` (the point itself, else its first available Equivalent, else null), `ItemActionID ResolveActionID(SuperItem, ItemActionID)`, `bool CanUseEquipPoint(SuperItem, EquipPointID)` — see *Equivalents* below |
| Lock | `Lock()`, `Lock(bool)`, `Lock_Holster()`, `Lock_Hide()`, `Lock(LockItemsMode)`, `Unlock()` — while Locked every Action/Equip/Holster/Drop/Pick is refused (logged `… ignored → the Manager is [Locked]`) |
| Misc | `Items_ReleaseHold()`, `RefreshDefaultItem()`, `Set_AutoActivation_External()`, `Items_Colliders(bool)` / `Items_Colliders_Enable()` / `Items_Colliders_Disable()`, `ForEachOwnedItem(Action<SuperItem>)` (equipped, mid-draw, holstered, hidden, held and the Default Item, each once), `ActivateDamager(int ID, int profile)`, `UseFastWeapons`, `AutoEquip`, `CrossItemPriority`, `D_EquipPoints` / `D_Holsters` (runtime lookups by ID) |

### Stance and Strafe
Computed from ALL equipped items: Strafe = OR of every item's `strafe`; Stance = the item that just changed (if it declares one), else the first equipped item with a Stance, else `Stance_Reset_To_Default()` (only when the Manager applied one). The pre-equip Strafe value is restored when the last item leaves.

## SuperItem (item) — `Add Component ▸ Malbers/Interaction/Super Item`

Tabs **General · Sets & Actions** and **Reactions · Events**. Implements `IInteractor` and `IInteractable` (it is picked through the character's `MInteractor`).

| Field | Default | Purpose |
|---|---|---|
| `ItemType` (SuperItemID, required) | – | The item's identity. Keys the offsets table, the Animator "Item Type" value, dual-wield rules, AI/Condition lookups (`SuperItem.ID` returns it) |
| `EquipPoint` (EquipPointID, required), `SecondaryEquipPoint` | – | Where it goes in hand (secondary = off hand when dual wielding) |
| `holster` (HolsterID, required), `SecondaryHolster` | – | Default holster (also the default Equip/Unequip animation index) |
| `CanBeEquippedWith` (IDListCheck<SuperItemID>) | empty | **Empty = unique**: equipping it holsters everything else. Add IDs (Include) to allow pairs (Sword + Shield) |
| `Stance`, `strafe`, `mirror` | – | Applied while equipped |
| `m_autoEquip` ("Auto Equip") | true | Picked → hands (true) or holster (false) |
| `autoPick` | false | Picked as soon as focused |
| `EquipMode` / `UnequipMode` (ModeID), `equipDuration` | Demo: Weapon Draw (99) / Weapon Store (98), 0.3 s | Draw/store animation and how long before the item is really in hand |
| `PickMode` / `DropMode` (`IDPair<ModeID,int>`), `PickDuration` | 0.3 s | |
| `m_target`, `UpdateTargetFromAimer`, `TargetFromInteractor` + `InteractableID` + `ClearTargetOnUnfocus` | – | `Target` used by Target conditions, Align and Projectile |
| `RuntimeIK` | true | Per-item runtime copy of the Set IK profiles. Turn OFF only while tuning offsets in Play Mode (warning `The IK Set Profile [X] is used un-copied by …` when shared) |
| `rb`, `DestroyRbOnPick`, `DisableCollidersOnEquip` (true), `DisableCollidersOnHolster` (true), `m_colliders`, `m_Triggers` (auto-found, read-only) | – | Physics. Keep colliders ON for a shield that must physically block |
| `m_hitLayer`, `UserOverrideLayer` | -1 / true | |
| `actionSets` | – | Sets & Actions |
| `EquipReaction`, `UnequipReaction`, `FocusedByReaction`, `UnFocusedByReaction`, `HolsteredReaction`, `UnHolsteredReaction`, `FocusTags` | – | Reactions (dynamic target = user). `FocusTags` limits focus events to e.g. `Player` |
| `OnEquip`, `OnUnequip`, `OnFocused`, `OnUnfocused`, `OnHolstered`, `OnUnHolstered`, `OnPickedBy`, `OnDroppedBy`, `OnAddedToManager`, `OnRemoveFromManager` (GameObjectEvent) | – | Events. `OnPickedBy` sends the character that picked it from the world (after it landed in the hands or a holster); `OnDroppedBy` sends the character that dropped it (fired before the ownership ends) |
| `m_UI` (Sprite), `description` → `UIIcon`, `Description` | – | UI data |
| `debug` | false | `[SI: name] → [...]` logs (editor only) |

Optional **Stats** component on the item root (found on Awake): holds Chamber, Charge, Attack, Durability… `item.Stat_Get(StatID)` returns `IMStat` or null.

Runtime API: `User` (SuperItemManager), `UserGo`, `IsEquipped`, `IsEquipping`, `IsInHolster`, `IsInManager`, `IsFree`, `Target`, `MainAction`, `SlaveAction`, `ActiveActionSet`, `DefaultActionSet`, `BlockedActions` (`Block(id, owner)`, `Unblock(id, owner)`, `UnblockAll(owner)`, `IsBlocked(id)`, `Clear()`), `IsActionPlaying(ItemActionID)` (null ID = any) and `IsActionPlaying(IDListCheck<ItemActionID>)` (a literal `null` argument is ambiguous — cast it), `IsActionSetActive(string)`, `ActionSet_Active(string|int)`, `ActionSet_Default(...)`, `ActionSet_RestoreToDefault()`, `ActionSet_Interrupt(string source = null, bool force = false)`, `Set_AutoActivation_External()`, `Physics_Disable()`, `Physics_Restore()`, `InternalColliders(bool)`, `Colliders_Restore()`, static `SuperItem.AllItems`. Inspector buttons **Equip in Char / Holster in Char / Remove** try the item on a character at edit time; in Play Mode **Update Runtime Offset** (enabled while the item is equipped or holstered and its user has an Item Offsets asset) saves the item's current local pose into that asset. The validation boxes at the top can be hidden with **Show Warnings**.

## Equip Points (`SEquipPoint`)

`ID` (EquipPointID; its **Side** Right/Left/None decides the Animator hand parameter), `Item` (starting item, may be a prefab), `Point` (hand bone Transform), `OnStore` (`SIStoreMode` — where a Stored item goes: **Holster** (no holster → dropped), **Drop** (plays the item's `DropMode` instead of the Holster animation; empty → instant drop. `Item_Drop` on an item in hand plays the same `DropMode` unless the Manager's `InstantDrop` is ON; holstered items and internal `Item_Release` calls always drop instantly), or **Hide** (deactivated in place, still owned; draw back with Item Equip). A legacy `StoreOnHolster` bool on old prefabs migrates by itself: ON → Holster, OFF → Drop. Only the Store path (`Item_Unequip`, Auto Holster) uses it; Drop/Holster/No Items never do), `OnEquip` / `OnUnequip` (Reaction2, dynamic target = the item). `ValidItem(item)` accepts the item's primary/secondary Equip Point **or an Equivalent** of them. IDs are `EquipPointID` assets (`Assets ▸ Create ▸ Malbers Animations ▸ Super Item ▸ Equip Point ID`; set its `Side`). Demo IDs: Right Hand 1, Left Hand 2, Head 3, Left Forearm 4.

Scene editing (edit mode only): the Equip Points and Holsters list headers carry two toggles, only one can be on. **Edit Equip Point / Edit Holster Slot** (Transform icon) puts the Move/Rotate/Scale handles on the selected point or Slot Transform itself; rig bones are never edited (the Scene shows `[X] is a Rig Bone. Add a child Transform as the … to edit it`), so use a child Transform as the point. **Edit Offset in Item** puts the handles on the selected row's Item and writes its entry in the Item Offsets asset. Row buttons: ▲ ▼ move the Item to the previous/next row (swapping), ⇄ sends it to its matching row on the other list (Equip Point ⇄ Holster).

## Holsters (`SItemHolster`)

`ID` (HolsterID), `Item` (starting item), `Input` (holster input name, e.g. Holster1/2/3), `m_autoEquip`, `m_Capacity` ("Capacity", default **2**; ≤0 = no limit, only the Slots limit; a Capacity above the Slot count is capped by the Slots and flagged by the validator; storing on a full holster drops the OLDEST item), `Slots` (List<TransformReference>; the Slot selected in the list is the one the Scene handles edit; a holster with no Slots cannot store anything), `OnHolsterItemChanged`, `OnHolsterEmpty` (dynamic target Manager; fire only on a real change of what the holster shows), `OnHolster`, `OnUnholster` (dynamic target item), `OnItemHolsterEnter/Exit` (SuperItemEvent). A holster with no `Input` can only be drawn by code, reactions or AI. Demo IDs: Back Holster 1/2, Front, Left, Right Holster (`Common/Scriptable Assets/IDs/Holsters/`).

## SuperItemOffsets — per-character placement (single source of truth)

`Assets ▸ Create ▸ Malbers Animations ▸ Super Item ▸ Item Offsets`. Shipped: `Common/Scriptable Assets/Super Item Offsets [Default]`, `[Mixamo]`, `[Synty]`, `[Synty Sidekicks]`.

| List | Key | Values |
|---|---|---|
| `Offsets` (`SItemOffset`) | `ID` = IDPair<SuperItemID, EquipPointID> | `Offset` (TransformOffset pos/rot/scale), `ItemTypeOverride` (Animator item type sent instead of the item's own — e.g. a Torch using Melee arm poses) |
| `HolsterOffsets` (`SItemHolsterOffset`) | `ID` = IDPair<SuperItemID, HolsterID> | `Offset`, `HolsterAnim` (HolsterID used as the Equip/Unequip ability; empty = the item's holster), `HolsterSlots` (slot priority list; empty = slot 0) |

| `EquipPointEquivalents` (`SEquipPointEquivalent`) | `EquipPoint` ("Item Equip Point") | `Equivalent` ("Can be used in") |
| `ActionEquivalents` (`SActionEquivalent`) | `Action` ("Input Action") | `Equivalent` ("Plays") |

Keys are the item's **ItemType**, so every Sword-type item shares one row per character. No asset/no entry → identity offset (pos 0, rot 0, scale 1), slot 0. The Manager editor keeps it in sync automatically (assigning an item to a point/holster row upserts an entry; the **Edit Offset in Item** Scene handles edit the asset). The asset field on the Manager has a **Duplicate** button (saves a copy and assigns it, so a new character can be tuned without changing the offsets other characters share); in Play Mode **Update Runtime Offset** writes the current local pose of every equipped and holstered item back to the asset (only the entries that changed). There are no offset fields on `SuperItem` — never look for them there.

### Equivalents — one item prefab on characters with other Equip Points or inputs

Both lists live on the character's Item Offsets asset; list order is the priority. Shipped example: `Animal Controller/Wolf Lite/States/Wolf_SuperItemOffset`.

- **Equip Point Equivalents**: an item authored for an Equip Point the character does not have goes to the first Equivalent the character has (Wolf: Left Hand → Head, Right Hand → Head, so swords are carried in the mouth). The item's own Equip Point always wins when the character has it. Applied to equip, secondary (dual wield) points, `Item_Drop(EquipPointID)`, `AnyItemInEquipPoint` and the editor's wrong-Equip-Point check. API: `SuperItemOffsets.IsEquivalent(EquipPointID, EquipPointID)`, `IsEquivalent(SuperItem, EquipPointID)`, `GetEquivalent(EquipPointID, Dictionary<EquipPointID, SEquipPoint>)`.
- **Action Equivalents**: a press of `Action` plays `Equivalent` on an item whose **Active Action Set has no Action with that ID** (Wolf: its only input row is Attack; Attack → Attack Light plays the Sword's Attack Light). The item's own Action always wins. Resolved per item for input connection, `Action_Press/Release`, `TryGet_Action`, `IsActionPlaying`, Fast Weapons and the Actions UI prompts. API: `SuperItemOffsets.ResolveAction(ItemActionID, ItemActionSet)`, `IsActionEquivalent(action, equivalent)`.

Offsets for the equivalent placement are still ordinary entries keyed by Item Type + the Equip Point actually used (e.g. Melee + Head).

## PouchManager (ammo) — `Add Component ▸ Malbers/Pouch Manager`

`ammo` (List<Ammo>: `ID` ProjectileID, `projectile` MProjectile prefab, `total`, `Infinite`, pool sizes `m_ProjectileInitialPoolSize` 10 / `m_ProjectileMaxPoolSize` 50, `StartPoolSize`, `OnAmmoChanged`, `OnAmmoAddedOrRemoved`), `InfiniteAmmo` (whole pouch), `invokeTotalOnEnable`. API: `HasAmmo(ProjectileID[, int, ComparerNumber])`, `Ammo_Add(id[, n])`, `Ammo_Reduce(id, n)`, `Ammo_Total(id)`, `Ammo_SetInfinite(id, bool)`, `Infinite_All(bool)`, `IsInfinite(id)`, `GetProjectile(id)` (Ammo), `InvokeAmmoChanged(id)`. Pickups in the demo: `Super Items/Collectables/Add Arrows +10 (SI)`, `Add Pistol Bullets +10 (SI)`, `Add Riffle Bullets +10 (SI)`. Projectile IDs: `Common/Scripts/Super Item/Projectile IDs/` (Arrow, Arrow Fire, Bullet Pistol, Bullet Rifle, Fireball, Grenade, Rock, Throwing Axe, Throwing Knife).

## Legacy Weapon Manager → Super Item

`MWeaponManager` (`Malbers/Weapons/Weapon Manager`) with `MMelee` / `MShootable` / `MBow` weapons, `WeaponID`, `WeaponTask` / `WeaponDecision` is the old hard-coded system. Demo scenes ship in both flavours ("(SUPER ITEM)" suffix). Use one manager per character — both answer the Animator's attack-trigger messages.

| Legacy | Super Item |
|---|---|
| `MWeaponManager` | `SuperItemManager` |
| `MMelee` / `MShootable` / `MBow` | `SuperItem` + processors |
| `WeaponID` | `SuperItemID` |
| Weapon ammo / chamber | `PouchManager` + `Chamber` Stat on the item |
| `WeaponTask` Store / Draw | `SIEquipTask` |
| `WeaponDecision` | `SIHasItemDecision` |

Shared by both systems: `HolsterID`, `MProjectile` and its movement/rotation/impact behaviours, `Aim`, `ComboManager`, `AttackTriggerBehaviour`, `MDamageable`.
