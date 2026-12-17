# AI Brain, Conditions, Reactions, UI and MEvents for Super Items

## AI Brain tasks and decisions (`Common/Scripts/Super Item/AI Brain/`)

Create with `Assets ▸ Create ▸ Malbers Animations ▸ Pluggable AI ▸ Tasks ▸ Super Item ▸ …` or `… ▸ Decision ▸ Super Item ▸ …`. They drive the character's `SuperItemManager` through the same code path as a player's input (`Action_Press/Release`, `Item_Equip…`), so an NPC behaves exactly like the player. General brain usage: see the `malbers-ac-ai` skill.

### Tasks

| Asset menu | Class | Fields | Behaviour |
|---|---|---|---|
| Tasks/Super Item/Item Action | `SIActionTask` | `actionID`, `itemID` (empty = any equipped item), `Play` (PlayOnce / **PlayForever** / Interrupt), `HoldTime` (0 tap, >0 hold seconds, **<0 hold until the AI State exits** — Aim, Block), `near`, `ActivateDistance`, `CoolDown`, `IgnoreFirstCoolDown` true, `Repeat` (accepted presses per burst — a combo), `RepeatRate`, `ModeAngle` 360, `AimAtTarget`, `ClearTargetOnExit` true, `StopOnExit` true | PlayOnce calls TaskDone when the Action finished. **PlayForever never calls TaskDone.** A press buffered by the Combo Manager counts as accepted. `AimAtTarget` sets `Aim.UseCamera = false` and `Aim.SetTarget(brain.Target)` (the target root) |
| Tasks/Super Item/Equip - Holster | `SIEquipTask` | `Do` (Equip / Holster / HolsterAll / Drop), `SelectBy` (ItemID / HolsterID), `items`, `holster`, `Fast`, `WaitForAnimation` true | Draw/store/drop; waits for the animation before TaskDone |
| Tasks/Super Item/Pick Item | `SIPickItemTask` | `items` (IDListCheck; empty = any), `PickMultiple`, `KeepSearching`, `SearchRadius` 10, `MoveToItem` true, `PickDistance` 0, `PickAs` (ItemDefault / Equip / Holster), `Instant`, `ReturnToTarget` true | Walks to the closest free item (uses `SuperItem.AllItems`, no physics query) and picks it |

### Decisions

| Asset menu | Class | Fields |
|---|---|---|
| Decision/Super Item/Has Item | `SIHasItemDecision` | `CheckOn` (Self/Target), `Where` (Equipped / Holstered / Owned / Unarmed — the Default Item does not count as armed), `items`, `checkIf` (HasAny / HasAll) |
| Decision/Super Item/Is Action Playing | `SIActionPlayingDecision` | `CheckOn`, `actions` (IDListCheck, empty = any), `items` — e.g. "is the player attacking?" with CheckOn = Target |
| Decision/Super Item/Find Super Item | `SIFindItemDecision` | `items`, `Range` 15, `LookAngle` 360, `CheckLineOfSight`, `ObstacleLayer`, `ChooseRandomly`, `AssignTarget`, `MoveToTarget` true |
| Decision/Super Item/Target In Range | `SIInRangeDecision` | `MinDistance` 0, `MaxDistance` 2 (0 = no limit) |
| Decision/Super Item/Check Item Stat | `SIItemStatDecision` | `Check` (ItemStat / PouchAmmo), `itemID`, `stat`, `Option` (Compare / IsEmpty / IsFull), `ammo`, `comparer`, `value` — reload when the chamber is empty |
| Decision/Super Item/Manager State | `SIManagerStateDecision` | `CheckOn` (default Target); true while the Manager is Equipping (an Equip/Unequip animation is in flight) |

Demo brains: `Animal Controller/Super Item/AI States/(SI) 01 Patrol` … `(SI) 07 Bow Attack`, and the AI demo scenes in `Animal Controller/1 - Demos/-- 02 AI Demos (Super Item) --/`.

### Ranged-AI recipe (bow / gun)
1. `SIEquipTask` Do = Equip, SelectBy = ItemID, items = [Bow].
2. `SIActionTask` Aim, `Play` = PlayForever, `HoldTime` = −1 (held for the whole AI State).
3. `SIActionTask` Attack, `HoldTime` 1 (charge), `CoolDown` 2.5, **`WaitForPreviousTask` = false** — the held Aim task never finishes, so a task waiting for it never starts.
4. Aim at the head: use a `SetLookAtTask` with a bone name and leave `AimAtTarget` OFF (it would replace that target with the root at the feet). For a static archer set `MoveToTarget` = false on the look decision, and disable Fly/Glide on AI variants so they never take off toward an unreachable target.

AI-held item instances should have `Auto Equip` off (the brain owns equipping) and the character's hit layers set to Default + Item + Animal (Manager `Override Item Layer`).

## Conditions (Conditions2 — `Super Item/…`)

On the **item** (`C2_SuperItem`, target = a SuperItem): `[Super Item] Has Target`, `Has User`, `Has Tag`, `Is On Side`, `Is Action Playing`, `Is Set Active`, `Is Equipped`, `Is Holstered`, `Is Dual Wielding`.
On the **Manager** (`C2_SuperItemManager`, target = the character's Manager): `[Manager] Has Item Equipped`, `Has Item Equipped By Tag`, `Has Super Item in Holster`, `Owns Super Item`, `Holster Occupied`, `Item Equipped or Holstered` (count), `Has Free Slot`, `Is Locked`, `Item In Use [Any Action]`, `Action Is Playing`, `Active Action Set Is`, `Is Dual Wielding` (per-hand ID lists).
On the **Pouch**: `Super Item/Pouch/Has Ammo` (`C2_Pouch_HasAmmo`: `ID` ProjectileID, `compare`, `Amount`). Typical use: an item Action's **Conditions On Owner** so the shot is refused (and `OnActionFailedOnOwner` plays the empty click).

Notes:
- `[Super Item] Is Action Playing` (`C2_SI_Item_ActionPlaying`) and `[Manager] Action Is Playing` (`C2_SI_ActionPlaying`, plus an optional `item` SuperItemID; empty = any equipped item including the Default Item) take an **`actions` list** (`IDListCheck<ItemActionID>`): Include = true while one of them plays, Exclude = true while an Action that is NOT in the list plays, empty = any playing Action. A single Action authored on older assets migrates into the list by itself. The Manager version resolves Action Equivalents per item.
- There is **no "Is Aiming" condition** and no `SuperItemManager.IsAiming`: use `[Manager] Action Is Playing` with `actions` = [Aim].
- `[Manager] Item In Use [Any Action]` also counts the Default Item (unarmed punches).

## Reactions (Reaction2 — `Malbers/Super Item/…`)

| Menu | Class | Commands |
|---|---|---|
| [Manager] Equip - Unequip | `SIManagerEquipReaction` | Equip, EquipFromHolster, Unequip, UnequipFromEquipPoint, UnequipAll, UnequipAllBut, StoreInHolster, UnHolster |
| [Manager] Drop Item | `SIManagerDropReaction` | ByItemID, FromEquipPoint, FromHolster, AllEquipped, Everything |
| [Manager] Item Action | `SIManagerActionReaction` | Press, Release, Tap, Interrupt, InterruptAll |
| [Manager] Item Action Set | `SIManagerActionSetReaction` | SetActiveByName, SetActiveByIndex, SetDefaultByName, RestoreToDefault, InterruptSet |
| [Manager] Pick Item | `SIManagerPickReaction` | Auto, ForceEquip, ForceHolster, Focused |
| [Manager] Global | `SIManagerGlobalReaction` | ReleaseHold, RefreshDefaultItem, CheckActionSets, FastWeapons, AutoStore, Enable, Lock, LockHolster, LockHide, AutoEquip, ItemColliders |
| [Item] Action Set | `SuperItemReaction` | SetActionSetByName, SetActionSetByIndex, RestoreToDefault, SetDefaultActionSet |
| [Item] Action | `SIItemActionReaction` | Press, Release, Tap, Interrupt, InterruptAll, Block, Unblock, ClearBlocked |
| [Item] Equip - Unequip | `SIItemEquipReaction` | Equip, Unequip, StoreInHolster, UnHolster, Drop |
| [Item] Target | `SIItemTargetReaction` | SetTarget, SetTargetToUser, ClearTarget |
| [Item] Toggle | `SIItemToggleReaction` | AutoEquip, Interactable, Physics, Colliders, GameObject |
| [Pouch] Ammo | `PouchManagerReaction` | AddAmount, RemoveAmount, Clear, Infinite, InfiniteAll, SetAmount, ClearAll, RefreshUI |

Example — no attacks while dodging: put *Mode NOT Playing: Dodge* in the Manager's `Action Conditions`.

Animation-timed processors: add the `SuperItemProcessorByAnimation` state behaviour (`Malbers/Super Item/Super Item Processor By Animation Behaviour`) to an Animator state: `ItemsID`, `Set` ("Default"), `Action` ("Action1" — the Action **name**), `NormalizedTime`. It runs the processors flagged **On Animation** of that equipped item's playing Action. Rules: it fires only when the item's Active Set name equals `Set` and its playing Main (or Secondary) Action is named `Action`; the item must already be equipped when the state is entered; a value above 0 fires once per state entry, when the state's normalized time reaches it and the layer is not in transition. `NormalizedTime` 0 fires on state enter, but the behaviour keeps the entries of earlier state entries, so at 0 the call repeats for each of them — use a small value such as 0.01 for "at the start". Its inspector has a **Preview Item** field that turns `Set` and `Action` into dropdowns of that item's names.

Manager-wide alternative to per-point wiring: the Manager's **Events** / **Reactions** tabs (`OnItemEquipped`, `ItemEquippedReaction`, `OnActionPressed`, per-Action `ActionReactions`…) — see [manager-and-item.md](manager-and-item.md).

## MEvents raised by the demo content

| MEvent asset (`Common/Assets/Events/…`) | Raised by | Used by |
|---|---|---|
| `Super Item/SI Item Equipped`, `SI Item Unequipped` | `MEventReaction` on `Human Base (Super Item)` Equip Point OnEquip/OnUnequip (Component = the item, Sender = the item) | `Super Item Actions UI` |
| `Camera/Set Camera AimState` | Bow / gun items while aiming | Cinemachine aim cameras |
| `Weapons/Weapon Reticle` | Aim items (Bow) | reticle UI |
| `Weapons/Weapon Equip`, `WM Equiped Weapon`, `WM Equiped Weapon OffHand`, `Weapon Projectiles`, `Weapon Holster Left/Right/Back` | demo item and character prefabs | listened to by `Super Item UI` (equip point & holster icons, Arrows UI, Bullets UI) |

A freshly added `SuperItemManager` wires these by itself: its Right/Left Hand Equip Points get OnEquip / OnUnequip reactions that send the item's `UIIcon` (or the `Empty Sprite` on unequip) to `WM Equiped Weapon` / `WM Equiped Weapon OffHand` and raise `SI Item Equipped` / `SI Item Unequipped` (Set Sender on, Component parameter); its Left/Right Holsters send the icon to `Weapon Holster Left` / `Weapon Holster Right`. Strip them on AI characters (see below).

### Scoping MEvents to one character (AI and local multiplayer)
MEvent assets are global. An enemy holding a Bow raises the same `Set Camera AimState` as the player unless the listeners filter by owner:
1. On the raiser: `MEventReaction` → tick **Set Sender** (sends the reactor/owner), or call `MEvent.SetSender(...)` before `Invoke`.
2. On the listener (`MEventListener`): `FilterMode = MustMatch` and `OwnerFilter` = the player (a `TransformVar` such as the player hook), `MatchHierarchy` on. `Ignore` (default) fires for every sender; `MustMatch` with an unbound owner never fires.
3. For AI-only prefabs you can instead strip the MEvent reactions/UnityEvent calls that target global UI/camera events from the AI item instances (the `Steve AI (Super Item)` variant overrides the Equip Point reaction arrays to size 0).
Full details: `malbers-ac-events-scriptables` skill.

## Super Item Actions UI (key-prompt list)

Prefab `Animal Controller/Super Item/Super Items/UI/Super Item Actions UI.prefab` — drop it under a Canvas. Root has `SuperItemActionsUI` (`Add Component ▸ Malbers/UI/Super Item Actions UI`) + `MEventListener` (SI Item Equipped → `SetItem(Component)`, SI Item Unequipped → `ItemUnequipped(Component)`), a disabled child row template (`SuperItemActionRowUI`).

`SuperItemActionsUI` fields: `rowTemplate` (required), `container`, `icons` (`InputPromptIcons` asset: `Assets ▸ Create ▸ Malbers Animations ▸ Super Item ▸ Input Prompt Icons`, control path → Sprite), `showBlocked` true, `secondaryWhileMaster` true, `showDefaultItem` true, `device` (StringReference that changes with the input device → rebuild), `interactionLabels` (LongPress → "Hold", DoubleTap → "x2", Toggle → "Toggle"), events `OnHasActions` (bool), `OnActionCount` (int). API: `SetItem`, `SetManager(SuperItemManager|GameObject|Component)`, `Clear()`, `Refresh()`. It rebuilds automatically on Set swaps, blocks and playing state. An Action is listed only when the Manager has an active Inputs row for its ID (its own row, or the row of an Input Action mapped to it by the character's Action Equivalents). Key text comes from the input source through the optional `IInputPrompt` interface (implemented by `MInputLink`); the row pushes text through String/Bool/Sprite events, so it works with TextMeshPro without the core assembly referencing it.

`Super Item UI.prefab` = equip-point/holster icons plus arrow/bullet counters, all driven by MEventListeners.
