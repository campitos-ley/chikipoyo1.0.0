# MEvent / MEventListener reference

Source: `Assets/Malbers Animations/Common/Scripts/Events/MEvent.cs`, `MEventListener.cs`. Namespace `MalbersAnimations.Events`.

## MEvent (ScriptableObject)

`Assets ▸ Create ▸ Malbers Animations ▸ Event` (default file name `New Event Asset`).

| Member | Notes |
|---|---|
| `string Description` | Editor-only text area |
| `bool debug` | Logs every Invoke / SetSender; enables the Play Mode test buttons in the inspector |
| `List<MEventItemListener> eventListeners` (readonly) | Filled at runtime by listeners |
| `Object LastSender` | Current sticky sender |
| `Transform SenderTransform` | Sender resolved to a Transform (GameObject/Component converted) |
| `SetSender(Transform)` `SetSender(GameObject)` `SetSender(Component)` `SetSender(Object)` | Set the sticky sender. Dynamic-bindable on UnityEvents |
| `ClearSender()` | Clear it |
| `RegisterListener(MEventItemListener)` / `UnregisterListener(...)` | Called by `MEventListener.OnEnable/OnDisable` |

### Invoke overloads (all `virtual`)

| Overload | Listener response that fires |
|---|---|
| `Invoke()` | Void → `Response` |
| `Invoke(bool)` / `Invoke(BoolVar)` | Bool → `ResponseBool` (+ `On True` / `On False` with Use Advanced Bool) |
| `Invoke(int)` / `Invoke(IntVar)` / `Invoke(IDs)` | Int → `ResponseInt` (+ Advanced Integer list). `IDs` sends `ID.ID` |
| `Invoke(float)` / `Invoke(FloatVar)` | Float → `ResponseFloat` (value × `multiplier`) |
| `Invoke(string)` / `Invoke(StringVar)` | String → `ResponseString` |
| `Invoke(Vector3)` / `Invoke(Vector3Var)` | V3 → `ResponseVector3` |
| `Invoke(Vector2)` / `Invoke(Vector2Var)` | V2 → `ResponseVector2` |
| `Invoke(GameObject)` / `Invoke(GameObjectVar)` | GameObject → `ResponseGO` + `ResponseGOasT`; null → `ResponseNull` |
| `Invoke(Transform)` / `Invoke(TransformVar)` | Transform → `ResponseTransform`; null also → `ResponseNull` |
| `Invoke(Component)` | Component → `ResponseComponent`; null → `ResponseNull` |
| `Invoke(Sprite)` / `Invoke(SpriteVar)` | Sprite → `ResponseSprite`; null → `ResponseNull` |
| `InvokeToInt(float)`, `InvokeToFloat(int)`, `InvokeAsGameObject(Component)`, `InvokeAsTransform(GameObject/Component)`, `InvokeAsString(Object)` (name without "(Clone)"), `InvokeAsBool(Object)` (not null), `InvokeAsBool(int)` (> 0), `InvokeAsFloat(bool)`, `InvokeAsInt(bool)` | Converters for UnityEvent wiring |
| `Pause()`, `Pause(string)`, `LogDeb(...)` | Editor debugging helpers |

Dispatch: the current sender is snapshotted, then listeners are iterated from last to first; each gets `CurrentSender` assigned before its `OnEventInvoked(...)`.

Inspector buttons: **Find Invokers** (always; scans for UnityEvents that call this asset), **Find Listeners** (Play Mode), debug icon, and with `debug` on in Play Mode an **Invoke Void** button plus typed value fields with **Invoke**.

## MEventListener (MonoBehaviour)

`Add Component ▸ Malbers ▸ Events ▸ Event Listener`.

| Field | Inspector label | Default | Notes |
|---|---|---|---|
| `List<MEventItemListener> Events` | Events [n] | empty | One entry per event |
| `OwnerFilterMode FilterMode` | Owner Filter | `Ignore` | `Ignore`, `MustMatch`, `MustNotMatch` |
| `TransformReference OwnerFilter` | Owner | - | Scene Transform or `TransformVar` (shown when filter ≠ Ignore) |
| `bool MatchHierarchy` | Match Hierarchy | `true` | ON: sender is the owner or one of its children. OFF: same Transform |
| `Transform ResolvedOwner` (get) | - | - | Runtime override from `SetOwner`, else `OwnerFilter.Value` |
| `SetOwner(Transform)` | - | - | Runtime binding (spawners, split-screen) |
| `Pause()`, `Behaviour_EnableNextFrame(Behaviour)` | - | - | Helpers for UnityEvents |

Registration happens in `OnEnable` (each entry gets `Owner = transform`, `Listener = this`), removal in `OnDisable`.

## MEventItemListener (one entry)

| Field | Label / toggle | Notes |
|---|---|---|
| `MEvent Event` | event slot | |
| `bool active` | entry toggle | Disabled entries skip everything |
| `bool debug` | debug | Logs LISTENING / RESPONSE / SKIPPED reasons |
| `bool ignoreOwnerFilter` | Ignore Owner Filter | Shown only when the component filter ≠ Ignore |
| `useVoid` (default true), `useBool`, `useFloat`, `useInt`, `useString`, `useVector3`, `useVector2`, `useGO`, `useTransform`, `useComponent`, `useSprite`, `useSender` | Void, Bool, Float, Int, String, V3, V2, GameObject, Transform, Component, Sprite, Sender | Which responses run |
| `Response`, `ResponseNull`, `ResponseSender (TransformEvent)`, `ResponseFloat`, `ResponseInt`, `ResponseBool`, `ResponseBoolTrue`, `ResponseBoolFalse`, `ResponseString`, `ResponseGO`, `ResponseGOasT`, `ResponseTransform`, `ResponseComponent`, `ResponseSprite`, `ResponseVector3`, `ResponseVector2` | Response ... | UnityEvents |
| `AdvancedInteger` + `IntEventList (List<AdvancedIntegerEvent>)` | Use Integer Comparer | Per-row `comparer` (ComparerNumber) + `Value` + `Response` |
| `AdvancedFloat` + `FloatEventList` | | Same for floats |
| `AdvancedBool`, `InvertBool` | Use Advanced Bool, invert | |
| `FloatReference multiplier` | | Default 1 |
| `Object CurrentSender` (runtime) | | Sender of the invoke being handled |

Gate order for every response: entry `active` → Owner filter (`PassFilter`) → `ResponseSender` fires if `useSender` → the response type toggle.

### Owner filter truth table

| FilterMode | Owner set? | Sender set? | Responds when |
|---|---|---|---|
| Ignore | any | any | always |
| MustMatch | no | any | never |
| MustMatch | yes | no | never |
| MustMatch | yes | yes | sender is owner (or child with Match Hierarchy) |
| MustNotMatch | no or sender missing | - | always |
| MustNotMatch | yes | yes | sender is NOT owner / not under it |

## Raising with a sender from a Reaction2 list

`[MEvent]` reaction (`MEventReaction`): `m_Event`, `SetSender` (sends the reactor or Local Target; when off it calls `ClearSender()`), `Param` (`MEventParam`: Void, Bool, Int, Float, String, Vector2, Vector3, GameObject, Transform, Sprite, Component, ID, Member) with the matching `XReference` value field. `Component` with an empty slot sends the reactor. `Member` reads a field/property/method on the reactor and picks the overload from its type (Color/Material/AudioClip cannot be sent and log `[MEvent Reaction] ... cannot be invoked with [Type]`).

## Local multiplayer recipe

1. Each player root has its own `MEventListener`s in its own HUD canvas.
2. HUD listeners: Owner Filter `MustMatch`, Owner = that player's Transform (drag, or `SetOwner(playerTransform)` from the spawner).
3. Every raise of a per-player event goes through `SetSender(owner)` first (or `[MEvent]` with Set Sender).
4. Events that should reach everyone (pause menu, game over) stay `Ignore`, or the entry uses `Ignore Owner Filter`.
