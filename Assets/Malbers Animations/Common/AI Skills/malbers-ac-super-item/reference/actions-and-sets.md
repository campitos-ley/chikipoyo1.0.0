# Action Sets, Item Actions and the activation pipeline

Source: `Common/Scripts/Super Item/Item Actions/ItemActionSet.cs`, `ItemAction.cs`, `ItemActionID.cs`.

There is **one** `ItemAction` class. Behaviour comes from its processors, not from subclasses: you cannot add a new "action type" — add processors (or write a custom processor). The unused `ItemActionType` enum (Regular/Secondary/Uninterrupted) is not read anywhere; "secondary" is expressed with the **Master Action** field.

## ItemActionSet (SuperItem ▸ *Sets & Actions* tab)

| Inspector | Field | Notes |
|---|---|---|
| Name | `name` (StringReference) | Used by `ActionSet_Active(string)`, the `[Item] Action Set` reaction, `SuperItemProcessorByAnimation.Set`, `C2_SI_ActiveActionSet` |
| (Active toggle) | `active` | The Set active at start; fallback = the Default Set |
| Def | `m_Default` | Set to return to; fallback = first Set (warning `has no Action Set marked as Default. Using '…'`) |
| Ign | `m_Ignore` | Skipped by every Auto Activation; the Default Set can never be ignored |
| Auto Activation | `AutoActivation` (`SetActivationType` flags: CheckState, CheckStance, CheckMode, Interactor, TargetChanged, OnEquip, OnUnequip, OnAction, External, Riding) | Events that re-evaluate the Set |
| Auto Activation On / Off | `AutoActivationOn`, `AutoActivationOff` (Conditions2, dynamic target = the Manager/user) | Top-down, **first Set whose On conditions pass wins**; if none, the ACTIVE Set whose Off conditions pass returns to Default. Reorder Sets to change priority |
| Set Conditions | `SetConditions` | Evaluated on the user for every Action start (logs `Failed Set Conditions: [Set]`) |
| Set Interruptions | `InterruptStates` / `InterruptModes` / `InterruptStances` (`IDListCheck`, Include ✓ / Exclude ✕, empty = never) | Entering one force-ends every playing Action of the Set; fires `OnInterruptReaction`. Use Exclude + the Set's own Mode to let only foreign Modes interrupt |
| IK | `IKProfile` (IKSetProfile), `IKTargets` (`IDPair<IKTag, TransformReference>` list, "Dynamic IK Targets") | Resolved per owner on Set Enter (rig Remap on the IK Manager + runtime copy when the item's `RuntimeIK` is on). See `malbers-ac-ik-aim` |
| Reactions | `OnEnterSetReaction`, `OnExitSetReaction`, `OnEquipReaction`, `OnUnequipReaction`, `OnInterruptReaction` | Dynamic target: the Manager |

## ItemAction fields (Action panel)

| Inspector | Field | Default | Meaning |
|---|---|---|---|
| Name | `name` (StringReference) | "New Action" | Display / name lookups |
| Active | `active` (BoolReference) | true | |
| ID | `ActionID` (ItemActionID asset) | – | **The input link.** The Manager's *Inputs* tab maps each ItemActionID to an input name |
| Master Action | `masterIndex` (int, 0 = none, N = Action N-1 of the same Set) | 0 | Makes this a **Secondary** Action: it can only start while its Master is the item's playing Main Action. Invalid/self index → warning and ignored |
| Priority | `priority` (int) | 0 | See rules below |
| Activation | `activation` (Pressed / Toggle) | Pressed | Toggle flips on press, ignores release |
| Duration | `duration` (FloatReference) | 0 | > 0: ends by time and ignores the release. 0: ends on release |
| Rate (CoolDown) | `rate` | 0 | Cooldown between activations (stamped only by a real start) |
| Update Rate (Repeat) | `updateRate` | 0 | Throttle for On Action Updated processors (0 = every frame; 0.1 on a Fire = 10 shots/s) |
| Interrupt Self | `interrupSelf` | true | Pressing again while playing restarts it |
| Restart On Conditions | `restartOnConditions` | false | Held input + conditions failed → restarts by itself when they pass again (aim-angle limits while mounted). Also restarts a Secondary with its Master |
| Primary Hand Only | `primaryHandOnly` | false | Dual wield: the off-hand copy never runs it |
| Fast Equip | `fastEquip` (IntReference) | 0 | Fast Weapons rank (0 = never). Higher wins; ties keep the item in hand |
| Valid On Fast Weapons | `validOnFastWeapons` | true | false = always yield the input to a holstered fast-equip candidate |
| Free Hands [Action] | `FreeHands` | none | Extra hand taken while playing (bow string) |
| Trigger | `Trigger` (TriggerProxy) | – | Needed by Damager/Interact/Surface processors. `+` button creates a child with a Trigger Proxy + Box Collider |
| Conditions (Owner / Target) | `ConditionsOnOwner`, `ConditionsOnTarget` | – | Activation (and mid-play) conditions. Target conditions fail when `item.Target` is null |
| Reactions | `OnActionPressed`, `OnActionReleased`, `OnActionStart`, `OnActionExit`, `OnActionFailedOnOwner`, `OnActionFailedOnTarget` | – | Failed reactions fire **only on an activation attempt** (empty click), never every frame |
| debug | `debug` | false | Per-Action console log |

Runtime state (read-only for tools/UI): `IsPlaying`, `InputValue`, `IsSecondary`, `MasterAction`, `OnHoldBySecondary`, `JustActivate`, `StartFrame`, `ActionTime`, `Released`, `WaitingForConditions`, `StopActionOnRelease` (processors such as Play Mode/Combo turn it off).

## Input mapping — how a key reaches an Action

1. `SuperItemManager` ▸ **Inputs** tab: `ActionsInput` = list of `IDString<ItemActionID>` rows (ID → input name in the character's `IInputSource`, e.g. `MInputLink`).
2. On **Equip** (and Set change) the item connects every Action of its Active Set whose `ActionID` has a row: `User.InputSource.ConnectInput(name, ...)`. Unequip / disable disconnects. An Action whose ID has **no row of its own** is connected to the row of an Input Action that maps to it through the character's **Action Equivalents** (Item Offsets asset; e.g. a Wolf with only an Attack row drives the Sword's Attack Light). The item's own row always wins. See [manager-and-item.md](manager-and-item.md).
3. Holstered items have no connection; only the Manager's Fast Weapons router and the holster inputs (`SItemHolster.Input`, e.g. `Holster1`, also listed under *Holster Inputs* on the Inputs tab) listen for them.
4. The Manager itself also listens to every Inputs row and raises its Action Pressed / Released events and reactions (*Events* / *Reactions* tabs), whether or not an item answered. They are fired on `LateUpdate`, after the items handled the press.

The inspector validator flags a row with no Action ID, a duplicated ID (only the first row is connected), an empty input name, and an input name that does not exist on the character's input source.

Demo mapping on `Human Base (Super Item)`:

| ItemActionID (ID) | Input row |
|---|---|
| Attack (1) | Action1 |
| Parry (3) | Action1 |
| Aim (2) | Action2 |
| Block (8) | Action2 |
| Reload (5) | Reload |
| Interact (6) | Interact |
| Attack Heavy (4) | Heavy Attack |
| Attack Light (7) | Light Attack |

In the demo Input asset `Action1`, `Light Attack` and `Heavy Attack` are all the left mouse button with interactions **Press**, **Up** and **LongPress**. One click therefore produces several separate events at different moments (down, up, hold) that reach different Action IDs. `IInputPhysicalID.PhysicalInputID(inputName)` (optional interface, `Core/Interfaces/IInputSource.cs`; `MInputLink` returns the InputAction GUID) tells code which rows share a physical control.

## Activation pipeline (`StartAction`) — in order

1. `JustActivate` (already started this frame) → ignore.
2. `Primary Hand Only` on an off-hand copy → ignore.
3. Fast Weapons yield (`YieldsToFastEquip`) → ignore silently.
4. Playing and not Interrupt Self → ignore.
5. Rate cooldown (`CheckRate`) → debug log `X cannot be activated yet. Time remaining: …`.
6. **PreRequisites**: item `isActiveAndEnabled`, Action + Set active, item equipped, Manager active, Action ID not in `item.BlockedActions`, **no playing Main Action on this item with a higher priority**, Secondary ⇒ its Master is the playing Main Action.
7. **Manager gate** (activation only): `SuperItemManager.ActionConditions`, then **Cross Item Priority** (another equipped item answers the SAME Action ID with a strictly higher priority Action that is playing or could start) → debug `[X] yields to [Item] → [Action] Priority: [a > b]`.
8. Conditions: Owner → Target → Set (fires Failed reactions on this attempt only).
9. Start: stamps time, a non-secondary Action force-exits the previous Main Action of the same item and becomes `MainAction`; a Secondary becomes `SlaveAction` and puts its Master **on hold**. Fires `OnActionStart`, then every processor's start.

While playing (`Update`, every frame): PreRequisites + conditions + duration are re-checked; a failure releases the Action, notifies `ActionFailed`, and (with Restart On Conditions) arms a restart. Manager `ActionConditions` are **not** re-checked while playing (an Aim held through a Dodge keeps aiming).

## Priority rules (what the code really does)

| Scope | Rule | Where |
|---|---|---|
| Inside one item | A playing Main Action with a **higher** priority blocks the others from starting (and ends them mid-play). Equal or lower priority → the new Action takes over (the old Main is force-exited) | `ItemAction.PreRequisites` |
| Across items, same Action ID | With **Cross Item Priority** ON (Manager, default ON) the strictly higher priority Action wins the press; equal priorities both start (dual wield swings both hands) | `SuperItemManager.TryGet_HigherPriorityAction` |
| Across items, different Action IDs | Priority is never compared. Use the **Block Actions** processor (or the `[Item] Action` reaction Block/Unblock) | `ItemProcessorBlockAction` |
| Global | `SuperItemManager.ActionConditions` vetoes any start | `CheckActionConditions` |

## Fast Weapons (Assassin's-Creed-style draw + attack)

Enable **Use Fast Weapons** on the Manager. Pressing an input with no equipped owner draws the holstered item with the highest `fastEquip` on that Action ID instantly (`Item_Equip(item, Fast: true)`, no Equip Mode) and starts that Action. Vetoes are logged: `[Fast Weapons] Fast Equip [Item] → Action ID [ID] SKIPPED: <reason>` (hands blocked, an item mid-Action owns this press or the same physical button, a draw/store in flight, Manager Action Conditions false, or an equipped Action with an equal/higher Fast Equip owns it). The Play Mode processor of a fast-equip Action must be **Forced** or the previous Mode finishes before the drawn weapon's Mode plays.

Candidate rules: only holstered items whose Active Set is active, with a non-secondary, active Action on that ID (or its Action Equivalent) whose `Fast Equip` > 0, that is not blocked and not inside its `Rate` cooldown. Only the press is routed; the release reaches the now-equipped item through its own input connection. `Action_Press(id, itemID)` follows the same route and keeps the Item ID filter, so asking for one item's Aim never draws another.
