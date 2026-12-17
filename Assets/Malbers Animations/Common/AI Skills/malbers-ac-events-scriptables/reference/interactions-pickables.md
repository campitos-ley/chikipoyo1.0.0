# Interactions, Pick Up / Drop and Trigger Proxy

Source: `Assets/Malbers Animations/Common/Scripts/Interactions/` (`MInteractor`, `MInteract` in `MalbersAnimations.Utilities`; `MPickUp`, `Pickable` in `MalbersAnimations.Controller`), `Utilities/Triggers/` (`MalbersAnimations.Utilities`), interfaces in `Core/Interfaces/IInteractable.cs`.
Demo prefabs: characters `Animal Controller/Human/Human Base.prefab`, `Human Base (Super Item).prefab`, `Human Player (Super Item).prefab` (carry both MInteractor and MPickUp); interactables `Common/Prefabs/Interactables/` (`Pick Up Item`, `Ball (Throwable)`, `Target`, `Tree Wood`), `Common/Prefabs/Coins/Coin.prefab`, `Animal Controller/Human/Crate.prefab`, `Animal Controller/1 - Demos/-- 01 Main Demos --/0 - Sandbox Utilities/Interactable.prefab`.

## How detection works

```
character child collider (trigger)  ──TriggerProxy──►  OnTrigger_Enter / OnTrigger_Exit (Collider)
                                                          │
                     MInteractor (IInteractable found on collider)   MPickUp (ICollectable found on collider)
```

Both `MInteractor.OnEnable` and `MPickUp.Awake` call `TriggerProxy.CheckTriggerProxy(area, Layer, triggerInteraction, root)`: it adds a `TriggerProxy` if missing, merges the Layer mask into it, forces the area collider to `isTrigger = true` and moves its GameObject to layer 2 (Ignore Raycast). The component's `Tags` are merged into the proxy's tag filter.

## IInteractor / IInteractable

| IInteractable | IInteractor |
|---|---|
| `Restart()`, `Interact(IInteractor)`, `Interact(int, GameObject)`, `Interact()` | `int ID`, `bool Active`, `GameObject UserGo` |
| `bool SingleInteraction`, `Active`, `Auto`, `Focused`, `int Index`, `GameObject UserGo` | `Interact()`, `Interact(IInteractable)` |
| `Focus(IInteractor)`, `UnFocus(IInteractor)` | `Focus(IInteractable)`, `UnFocus(IInteractable)`, `Restart()` |

Implement `IInteractable` on your own component to be focusable by `MInteractor` (e.g. Super Item implements it).

## MInteractor (`Add Component ▸ Malbers ▸ Interaction ▸ Interactor`)

| Field | Default | Notes |
|---|---|---|
| `Layer` (LayerReference, private serialized) | Everything | Colliders outside it are ignored |
| `TriggerInteraction` | Ignore | |
| `MTags Tags` | empty | Include filter: only Interactables whose collider (or a parent / child of it) carries one of these tags are focused. Empty = any Interactable. Merged into the proxy's tag filter too |
| `IntReference m_ID` | 0 | Interactor ID; matched by `MInteract.m_InteractorID` |
| `Collider InteractionArea` | | Trigger collider on a child. Empty = the collider on the Interactor's own GameObject; with none it warns `Interactor needs a Collider set as Trigger to find Interactables...` and finds nothing |
| `BoolReference SingleFocus` | true | See below |
| `OnFocused`, `OnUnfocused`, `OnInteractWithGO` (GameObjectEvent), `OnInteractWith` (IntEvent) | | Carry the Interactable's GameObject / Index |
| `System.Action<IInteractable> OnFocusing`, `OnUnFocusing`, `OnInteract` | | Code hooks |
| `List<MInteractorReaction> reactions` | | `Description`, `Is` (ComparerNumber), `Index`, `reaction` (Reaction2) on interact |
| `List<MInteractorReactionFocused> focusReactions` | | `OnFocused` / `OnUnFocused` Reaction2 |
| `debug` | | |

Runtime: `FocusedInteractables` (HashSet), `Inside` (candidates in the area), `ItemInFocus`, `Proxy`, `UserGo` (object core root).
Methods: `Interact()` (all focused, reverse order), `Interact(IInteractable)`, `Interact(GameObject)`, `Interact(Component)`, `Focus(IInteractable)`, `FocusNext()`, `UnFocus(IInteractable)`, `RemoveFocusedItem(IInteractable)` (drop from focus and candidates, then focus next), `Restart()`.

Reaction row filter: `Index <= 0` runs for every Interactable, otherwise `Index.MCompare(interactable.Index, Is)`.

### Single Focus rules

- ON: the newest Interactable to enter takes focus; the previous one gets `OnUnfocused` but stays in `Inside`. When the focused one leaves, is disabled, or `RemoveFocusedItem` is called, `FocusNext()` focuses the closest active candidate (distance to the area's bounds centre).
- OFF: every Interactable inside is focused; `Interact()` hits all of them.
- An object with several colliders stays focused until its last collider leaves (`TriggerProxy.StillInside`).
- An Interactable with `Auto` on is interacted with the moment it is focused.
- Disabling the Interactor unfocuses everything (fires `OnUnfocused`).

## MInteract (`Add Component ▸ Malbers ▸ Interaction ▸ Interactable`)

| Field | Default | Notes |
|---|---|---|
| `IntReference m_ID` | 0 | Own Index (sent in events, used by reaction filters) |
| `IntReference m_InteractorID` | -1 | `<= 0`: any Interactor may interact; otherwise only the Interactor whose `m_ID` equals it |
| `MTags FocusTags` | empty | Only Interactors carrying one of these tags (self or parent) fire OnFocused/OnUnfocused and focus reactions. Empty = everyone |
| `Conditions2 FocusConditions` | empty | Same gate as conditions; dynamic target = Interactor GameObject |
| `m_Auto` (Auto) | false | Interact automatically when focused; also used by AI reaching the object |
| `m_singleInteraction` (Single Interaction) | false | After one interaction: fires the paired unfocus, sets `Active = false` |
| `m_Destroy` | false | Destroy after a single interaction (after Delay) |
| `FloatReference m_Delay` | 0 | Delay before the interact events |
| `FloatReference m_CoolDown` | 0 | Between interactions; `OnCoolDown(bool)` fires true/false |
| `OnInteractWithGO`, `OnInteractWithID`, `OnFocused`, `OnUnfocused` | | GameObject events carry the Interactor's GameObject |
| `reactions`, `focusedReactions` | | Same row types as the Interactor |
| `Description`, `debug` | | |

`Active` = `enabled && !InCooldown`. Focus/unfocus always fire as a pair per Interactor, even if the filters change in between. `Restart()` re-enables it and fires `OnUnfocused(null)`. `DestroyMe(float)`.

## MPickUp (`Add Component ▸ Malbers ▸ Interaction ▸ Pick Up - Drop`)

| Field | Default | Notes |
|---|---|---|
| `Collider PickUpArea` (required) | | Trigger that finds items. Missing → warnings `Please set a Pick up Area` and `Pick Up Area is not set. Please add a [Trigger] Collider. Disabling component.` |
| `m_HidePickArea` | true | Disable the area while holding an item |
| `Transform Holder`, `PosOffset`, `RotOffset` | | Parent point of the held item |
| `List<ExtraHolder> extraHolders` | | `transform`, `position`, `rotation`; chosen by `Pickable.holder` index |
| `Conditions2 PickUpCondition`, `DropCondition` | | Evaluated on the item's transform |
| `canPick`, `canDrop` | true | `CanPick` / `CanDrop` properties |
| `m_AllowTakeAway` | false | Allow taking an item held by another picker (it is force-dropped first) |
| `MTags Tags`, `Layer`, `triggerInteraction` | | Filters |
| `Reaction CollectableReaction` | | Runs on collectable items |
| `IgnoreItemPickDelay`, `IgnoreItemDropDelay` | false | Skip the Pickable delays |
| `CanPickUp` (BoolEvent), `OnItemPicked`, `OnItemDrop`, `OnFocusedItem` (GameObjectEvent), `OnPicking`, `OnDropping` (IntEvent = item ID) | | |
| `debug`, `DebugRadius`, `DebugColor` | | |

Properties: `Item`, `FocusedItem`, `Has_Item`, `Owner` (the `ICharacterAction` GameObject, e.g. the MAnimal), `Root`.
Methods: `TryPickUpDrop()` (does nothing while the character plays an action), `TryPickUp()`, `TryDrop()`, `PickUpItem()`, `DropItem()`, `FocusItem(GameObject|Component)`, `Parent(Transform, Vector3, Vector3)`. It is an `IAnimatorListener`, so `MessagesBehavior` messages `PickUpItem` / `DropItem` on Animator states call those methods (the shipped controllers do this for `By Animation` items).

Pick flow: `TryPickUp` → checks enabled, focused item, `CanPick`, `PickUpCondition`, `Pickable.CanBePickedIf`, ownership → `PrePicked` → after `PickDelay` (or by animation) `PickUpItem` → parent to holder, `Item.Pick()`, `OnItemPicked`, `OnPicking(ID)`. Collectables are released immediately and the area is toggled to find the next one.

## Pickable (`Add Component ▸ Malbers ▸ Interaction ▸ Pickable`)

| Field | Default | Notes |
|---|---|---|
| `PickDelay`, `DropDelay`, `coolDown` | 0 | |
| `m_Collectable` | false | Picker is freed at once (inventory / weapons consume it) |
| `m_ByAnimation` | false | Picking/dropping is finished by Animator messages |
| `m_DestroyOnPick` | false | |
| `m_Amount` | 1 | Free-use amount |
| `Conditions2 CanBePickedIf` | | Evaluated with the MPickUp as target; also blocks focus |
| `m_AutoPick` | false | Pick as soon as it is focused |
| `m_ID` | 0 | Item ID (events, conditions) |
| `UseDropRotation`/`DropRotation`, `UsePickRotation`/`PickRotation` | | |
| `int holder` | -1 | -1 default holder, ≥ 0 index into `extraHolders` |
| `DestroyRbOnPick` | false | Remove the Rigidbody while held, restore on drop |
| `Collider[] m_colliders` (required) | | |
| `kinematicOnPick` | true | |
| `disableColliders` | true | |
| Events: `OnFocused` (bool), `OnFocusedBy`, `OnUnfocusedBy`, `OnPicked`, `OnPickedFailed`, `OnPrePicked`, `OnDropped`, `OnPreDropped` | | GameObject = picker |
| Reactions: `FocusedByReaction`, `UnFocusedByReaction`, `PickedReaction`, `PrePickedReaction`, `DroppedReaction`, `PreDroppedReaction` | | |

Properties: `Picker`, `IsPicked`, `Focused`, `InCoolDown`, `Active` (= enabled), `Initialized`. Methods: `Pick()`, `Drop()`, `ForceDrop()`, `SetParent(Transform)`, `Physics_Disable()`, `Physics_Restore()`, `SetEnable(bool)`.

`Pick()` is safe before the item's `Awake` (an item spawned and picked in the same frame): it stores the default physics first. `Drop()` unparents and restores the scale **before** restoring the physics, then fires `OnDropped` / `DroppedReaction`.

## TriggerProxy (`Add Component ▸ Malbers ▸ Utilities ▸ Colliders ▸ Trigger Proxy`)

Quick create: `GameObject ▸ Malbers Animations ▸ Create Trigger Proxy` (BoxCollider + `TriggerProxy` + `GizmoVisualizer`, parented to the selection). Inspector tabs: `General` / `Events` / `Reactions`.

| Field (label) | Default | Notes |
|---|---|---|
| `Collider ownCollider` (Trigger, required) | | Enabled with the component, disabled with it |
| `hitLayer` (Layer) | Everything | |
| `triggerInteraction` | Ignore | Ignore other triggers |
| `detection` (Detection) | Physics Trigger | `Physics Trigger`: a normal trigger, exact, every physics step. `Interval Query`: see below |
| `queryInterval` (Query Interval) | 0.2 (min 0.02) | Interval Query only: seconds between area checks |
| `queryTagSets` (Query Tags Lists) | true | Interval Query only: with Tags set and a Sphere collider, the Tags runtime lists are read first and the physics check is skipped while no tagged character is in reach |
| `useOnTriggerStay` | false | Per-frame stay sweep |
| `sweepInterval` | 0.25 | Seconds between purges of colliders disabled/destroyed while inside (Unity sends no Exit for those). 0 = off. Hidden with Use On Trigger Stay or Interval Query, which purge on their own |
| `OneTimeUse` | false | Disable after the first valid object. That disable releases everything silently (no Exit events) |
| `ignoreStatic` | false | |
| `MTags tags` | | Only colliders with a tag in parent or children pass |
| `Conditions2 Conditions` | | Extra filter on entering colliders |
| `IntReference ID` | -1 | |
| Events: `OnTrigger_Enter/Exit/Stay` (Collider), `OnGameObjectEnter/Exit/Stay` (root GameObject), `OnEmpty` | | |
| Reactions: `TriggerEnterReaction`, `TriggerExitReaction`, `TriggerStayReaction`, `GameObjectEnterReaction`, `GameObjectExitReaction`, `GameObjectStayReaction` | | |

Rules: colliders from its own hierarchy, from the `Owner`, or whose object core is its parent (e.g. your mount) are ignored. Collider events fire once per collider, GameObject events once per root. Disabling the proxy fires the full Exit set (collider Exit, GameObject Exit, `OnEmpty`) for everything still inside, except after One Time Use.
API: `Colliders` (read-only set), `StillInside<T>(T target, Collider ignore, Func<Collider,T> resolve)`, `RefreshColliders()`, `ResetTrigger()`, `Activate(bool)`, `SetLayer(...)`, `static CheckTriggerProxy(...)`, `Active`, `Detection` (get/set), `RestartDetection()`, `UsesQueries`, `static QueryShapeSupported(Collider)`, `Action<TriggerProxy> OnActivated` (raised on enable), `EnterTriggerInteraction` / `ExitTriggerInteraction` (code hooks with root GameObject, collider and proxy).

**`ResetTrigger()` forgets everything inside** without Exit events, and Unity will not re-send Enter for colliders still overlapping (Interval Query behaves the same: what was inside is not entered again until it leaves and comes back). If the area stays enabled and listeners must keep seeing the remaining objects, call `RefreshColliders()` instead.

### Interval Query detection

For large sensor areas (Lock On, enemy search, interaction areas) with many characters around. The proxy turns its collider **off** and checks the same volume every `Query Interval` seconds; all proxies share one scheduler object (`[Malbers Trigger Proxy Queries]`, kept across scenes) that spreads the checks over different frames.

- Enter / Exit can arrive up to one interval late. Do not use it for hit detection (attack triggers, projectiles).
- Sphere, Box and Capsule colliders only. Any other shape keeps the physics trigger; the inspector shows `Shape not supported: uses the Physics Trigger`.
- Other scripts on the same GameObject stop receiving Unity's `OnTriggerEnter` / `Exit` / `Stay` messages (the collider is off). Listen to the proxy's events instead.
- Filters stay the same: Layer, the Layer Collision Matrix of the proxy's layer, Tags, Conditions, Ignore Static, and the physics rule that one side needs a Rigidbody (without a Rigidbody on the proxy's side, colliders without one are not detected).
- Switch at runtime with `proxy.Detection = TriggerProxyDetection.IntervalQuery;` (releases everything inside with Exit events, then detects again). The inspector does the same in Play Mode.
- Batch set-up: `Tools ▸ Malbers Animations ▸ Performance Optimizer` has a `Proxy Sensors → Interval Query` option for sensor proxies of radius 3 or more.

## Simple trigger helpers

| Component | Menu | Fields |
|---|---|---|
| `TriggerEnter` | Malbers/Utilities/Colliders/Trigger Enter | `Layer`, `UseOnce`, `DisableAfterUse` (true), `m_Destroy`, `DestroyAfter`, `Conditions`, `Tags`, `EnterColliderReaction`, `EnterObjectReaction`, `onTriggerEnter`, `onCoreObject`, `OnRigidBodyEnter` |
| `TriggerExit` | Malbers/Utilities/Colliders/Trigger Exit | `Layer`, `onTriggerExit` |
