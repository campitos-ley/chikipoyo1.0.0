---
name: malbers-ac-events-scriptables
description: Use when wiring Malbers Animal Controller glue systems in Unity - MEvent assets and MEventListener (Owner Filter, SetSender, per-player UI), Scriptable Variables (FloatVar, IntVar, BoolVar, StringVar, TransformVar, GameObjectVar) and References (FloatReference, UseConstant, ConstantValue, Variable, Use Reference), Var Listeners, RuntimeGameObjects sets, TransformHook, ResetScriptableVars, IDs (IDs, StateID, ModeID, MAction, Tag, IDList, IDListCheck, IDPair), Reaction2 / MReactions2 / MReactions2Var and custom Reactions, Conditions2 / MConditions2 / ConditionCore and custom conditions, MInteractor / MInteract (Single Focus), MPickUp / Pickable, TriggerProxy (Interval Query), Zone2 reaction zones (Zone to Zone2 Migrator), MLocalVars, MessagesBehavior / Reaction2Behaviour. Also for symptoms: "AI fires the player's UI events", "reaction does nothing", "UnityEvent method not in dropdown", "ArgumentException Object cannot be converted", "value stays after Play Mode", "focus does not move to the next item".
---

# AC Events, Scriptables, Reactions, Conditions and Interactions

## Overview

Animal Controller (AC) components talk to each other and to the UI through five decoupling layers. They all live in `Assets/Malbers Animations/Common/Scripts/` (assembly `MalbersAnimations`, auto-referenced):

| Layer | What it is | Asset / component |
|---|---|---|
| **MEvents** | Global event channel stored as an asset. Anyone invokes it; every enabled `MEventListener` entry responds | `MEvent` (`Assets ▸ Create ▸ Malbers Animations ▸ Event`), `MEventListener` |
| **Scriptable Vars** | Global values stored as assets; `XReference` fields let any inspector value be Local, Global (asset) or read from a member | `FloatVar`, `IntVar`, ... / `FloatReference`, `IntReference`, ... |
| **IDs** | ScriptableObjects that carry an `int` (`IDs.ID`). States, Modes, Stances, Actions, Stats, Tags... are all IDs | `IDs` subclasses, `IDList<T>`, `IDListCheck<T>` |
| **Reactions2** | Serialized list of "do something to a component" actions, picked from a `+` type menu. The universal "then" block | `Reaction2` struct, `Reaction` subclasses, `MReactions2`, `MReactions2Var` |
| **Conditions2** | Serialized list of checks with per-row NOT / AND / OR. The universal "if" block | `Conditions2` struct, `ConditionCore` subclasses, `MConditions2` |

Interactions (`MInteractor` + `MInteract`, `MPickUp` + `Pickable`) are built on top of these: a `TriggerProxy` finds objects, Conditions2 filter them, UnityEvents/Reactions2/MEvents report focus and interaction.

**Core principle: everything global is shared.** An MEvent, a Scriptable Var and an ID asset are the same object for every character in the scene and they survive Play Mode. Anything per-character must be scoped (Owner Filter, Local value, Local Vars) or it leaks between the player and AIs.

## When to Use

- "Show the player's stamina / equipped weapon on the HUD" (MEvent + listener, or Var + listener)
- "The AI drawing a bow switches my camera / HUD" (Owner Filter)
- "Make a door open when the player presses E near it" (Interactor + Interactable + Reactions2)
- "Pick up / drop a crate" (MPickUp + Pickable)
- "Do X only if the animal is in the Swim state and has > 20 stamina" (Conditions2)
- Writing a custom Reaction, Condition or ID type
- A UnityEvent method is missing from the dropdown, throws at runtime, or never fires in an edit-time test

Do **not** use for: the older `Zone` component with its Mode/State/Stance/Force presets - see `malbers-ac-core` (`Zone2` is covered here); damage, Stats and Stat UI internals - `malbers-ac-damage-stats`; Super Item reactions/conditions - `malbers-ac-super-item`; AI tasks/decisions (incl. Local Var task/decision) - `malbers-ac-ai`; IK Reaction - `malbers-ac-ik-aim`.

## Workflows

### 1. Global event: one sender, many listeners

1. `Assets ▸ Create ▸ Malbers Animations ▸ Event`. Reuse shipped ones first: `Assets/Malbers Animations/Common/Assets/Events/` (`Animal Controller`, `Weapons`, `Camera`, `Super Item`, `Extras`...) and `Common/Assets/UI Update/` (`UI Health Stat`, `UI Stamina Stat`...).
2. **Raise it**: on any UnityEvent pick the asset and a method `Invoke()` / `Invoke(float)` / `Invoke(int)` / `Invoke(bool)` / `Invoke(string)` / `Invoke(GameObject)` / `Invoke(Transform)` / `Invoke(Component)` / `Invoke(Sprite)` / `Invoke(Vector3)` / `Invoke(Vector2)` / `Invoke(IDs)` (sends the int). From a Reaction2 list use the `[MEvent]` reaction. From code: `myEvent.Invoke(value)`.
3. **Listen**: `Add Component ▸ Malbers ▸ Events ▸ Event Listener`. Add an entry, drag the event, toggle the response types (`Void`, `Bool`, `Float`, `Int`, `String`, `V3`, `V2`, `GameObject`, `Transform`, `Component`, `Sprite`, `Sender`) and wire each `Response`.
   - The Invoke overload and the toggled response type must match: `Invoke(float)` only reaches entries with **Float** on. `Invoke(IDs)` arrives as **Int**.
   - `Bool` has `Use Advanced Bool` (`On True` / `On False`), `Int` has `Use Integer Comparer`, Float has `multiplier`.
4. Listeners register in `OnEnable` and unregister in `OnDisable`; a disabled listener GameObject hears nothing.

### 2. Scope an event to one owner (local multiplayer, per-player HUD, AI leaks)

MEvents are global: an AI copied from the player prefab raises the same "Weapon Equipped", "Stamina", "Aim State" events and drives the player's UI/camera.

1. **Sender side**: call `SetSender(...)` on the event right before `Invoke(...)` on the same UnityEvent (it is Dynamic-bindable for Transform / GameObject / Component). In a Reaction2 list, the `[MEvent]` reaction has a **Set Sender** toggle that sends the reactor. The sender is **sticky per asset** until the next `SetSender` / `ClearSender()`; `[MEvent]` with Set Sender off calls `ClearSender()` for you.
2. **Listener side**: on `MEventListener` set **Owner Filter** to `MustMatch` and **Owner** to the owner (scene Transform or a `TransformVar`, e.g. `Common/Scriptable Assets/Hooks/Player.asset`, which the `Player Core` prefab writes through a `TransformHook`). Or call `SetOwner(Transform)` from a spawner.
3. **Match Hierarchy** ON (default): passes when the sender is the owner or any child of it. OFF: exact Transform.
4. Per entry, **Ignore Owner Filter** opts out; the **Sender** toggle exposes `Response Sender (Transform)`.
5. Fail-closed rules: `MustMatch` with no owner or no sender never responds; `MustNotMatch` then always responds.

Alternative for AI prefabs: strip every persistent call / `[MEvent]` reaction that invokes a player-only MEvent (stat UI, equipped-weapon icon, camera aim state) and delete empty UnityEvent rows. Keep `MEventListener`s on the AI. See `malbers-ac-ai` for the full player-to-AI conversion.

### 3. Global value with a Scriptable Var

1. `Assets ▸ Create ▸ Malbers Animations ▸ Variables ▸ Float` (or Integer, Bool, String, Vector2, Vector3, Transform, Game Object, Color, Layer Mask, Sprite Var, Material, ...).
2. On any `FloatReference` field click the small popup at its left: **Use Local** (`UseConstant = true`, uses `ConstantValue`), **Use Global** (`UseConstant = false`, reads/writes the `Variable` asset), **Use Reference** (`UseMember = true`, reads a field/property/method on another object; read-only, writes are ignored with a one-time warning).
3. React to changes: `Add Component ▸ Malbers ▸ Variables ▸ Float Listener (Local Float)` (also Int, Bool, String, Vector2, Vector3, Transform listeners). With **Auto** on it subscribes to the Var's `OnValueChanged` and raises `Raise`; **Invoke On Enable** pushes the current value on enable.
4. Scene objects into assets: `TransformHook` / `GameObjectHook` write a scene object into a `TransformVar` / `GameObjectVar` on enable (and clear it on disable). `AddRuntimeGameObjects` adds itself to a `RuntimeGameObjects` set (`Assets ▸ Create ▸ Malbers Animations ▸ Collections ▸ Runtime GameObject Set`).

Details and all types: [reference/scriptable-variables.md](reference/scriptable-variables.md).

### 4. "If / then" without code: Conditions2 + Reactions2

1. `Add Component ▸ Malbers ▸ Interactions ▸ Conditions2` (`MConditions2`). Set **target** (GameObjectReference; empty = dynamic target passed to `Evaluate(Object)`).
2. `+` a condition from the type menu (`Animal/States`, `General/Stats`, `Unity/GameObject`, `Values/Float`...). Row buttons: invert (NOT), **AND/OR** connector, Dynamic vs **Local Target**, description, debug, active.
3. Fill **Then / Else** (UnityEvents) or **Then Reactions / Else Reactions** (Reaction2; dynamic target = the component's target, or its own GameObject when empty).
4. Trigger it: `Evaluate()`, `Evaluate(Object)`, `Evaluate(int/float/bool/string)` (payload for `Values/Payload *` conditions), `EvaluateOnEnable`, or `Repeat` + `repeatTime`.
5. Stand-alone reactions: `Add Component ▸ Malbers ▸ Animal Controller ▸ Reactions 2` (`MReactions2`) and call `React()` / `React(Component)` / `React(GameObject)` / `React(int index)`. Reusable lists: `Assets ▸ Create ▸ Malbers Animations ▸ Reactions2 Var` (`MReactions2Var`), run with the `[Reaction Var]` reaction or `MReactions2Var.React(...)`. The assets shipped in `Common/Scriptable Assets/Reactions/` (`Damaged`, `Knock Back`, `Stunned`...) are the older, obsolete `Reaction Var` type; they still work where a field expects them, but create new ones as Reactions2 Var.

Catalogues: [reference/reactions-catalogue.md](reference/reactions-catalogue.md), [reference/conditions-catalogue.md](reference/conditions-catalogue.md).

### 5. Press a button near an object (Interactor / Interactable)

1. Character: `Add Component ▸ Malbers ▸ Interaction ▸ Interactor` (`MInteractor`). Assign **Interaction Area** (a child collider; it is forced to `isTrigger` and moved to the Ignore Raycast layer, and a `TriggerProxy` is added if missing). Set **Layer** to the interactables' layers.
2. Object: `Add Component ▸ Malbers ▸ Interaction ▸ Interactable` (`MInteract`) on something with a collider inside that layer.
3. Wire an input to `MInteractor.Interact()` (the Human Base prefabs already carry both components; inspect how they are wired). Or set the Interactable to **Auto** (`m_Auto`) to interact on focus.
4. Respond on the Interactable: `OnInteractWithGO`, `OnInteractWithID`, `OnFocused`, `OnUnfocused`, or the `reactions` / `focusedReactions` lists (Reaction2, filtered by `Index` + comparer; `Index <= 0` = every Interactable).
5. Keep enemies from showing the prompt: fill **Focus Tags** (e.g. `Player`) or **Focus Conditions** on `MInteract`.
6. **Single Focus** (default ON on the Interactor): newest to enter takes focus, previous gets `OnUnfocused`; when the focused one leaves or is removed, the closest still inside is focused. OFF: all inside are focused and `Interact()` hits all of them.

Pick up / drop with `MPickUp` + `Pickable`: [reference/interactions-pickables.md](reference/interactions-pickables.md).

### 6. Custom Reaction / Condition / ID

- Reaction: copy [templates/CustomReaction.cs.txt](templates/CustomReaction.cs.txt). Needs `[System.Serializable]` on the class itself (a base class's attribute does not count), `public`, non-abstract, non-generic, derive from `MalbersAnimations.Reactions.Reaction`, override `ReactionType` and `_TryReact(Component)`. `[AddTypeMenu("Folder/Name")]` sets the menu path. The `+` menus list types from every assembly: it may live anywhere that sees `MalbersAnimations` (Assembly-CSharp does, the asmdef is auto-referenced; a custom asmdef must reference it).
- Condition: copy [templates/CustomCondition.cs.txt](templates/CustomCondition.cs.txt). Derive from `MalbersAnimations.Conditions.ConditionCore`, override `_Evaluate()` and `_SetTarget(Object)`, and `HasTarget` when you cache a typed target.
- ID: copy [templates/CustomID.cs.txt](templates/CustomID.cs.txt). Derive from `MalbersAnimations.IDs`, add `[CreateAssetMenu]`, call `FindID<T>()` from an editor-only `Reset()`.

### 7. Reaction zone (Zone2)

`GameObject ▸ Malbers Animations ▸ Create New Zone` makes a trigger with a `Zone2`: it runs Reaction2 lists on the `MAnimal` inside it - **Enter**, **Activation** (automatic, or on the Input Mode's input / `MAnimal.Zone_Activate()`), **Exit** and **Failed Reaction** (Limit reached, or an Activation row failed). It has no zone types: a Mode / State / Stance / Force zone is the matching `Malbers/Animal/...` reaction in Activation. Inspector, rules, recipes and the `Zone` to `Zone2` migrator: [reference/zone2.md](reference/zone2.md).

## Cheat Sheet

| Need | Use |
|---|---|
| Fire-and-forget notification to UI/camera | MEvent + MEventListener |
| A value the UI reads any time (score, target) | Scriptable Var + Var Listener |
| Per-character value, no asset | `XReference` on Local, or `MLocalVars` (`Malbers ▸ Runtime Vars ▸ Local Variables [BlackBoard]`) |
| Find "the player" | `Player` Tag asset (`Tag.gameObjects`) or the `Hooks/Player` TransformVar |
| All enemies alive | `RuntimeGameObjects` set + `AddRuntimeGameObjects` on each |
| Do something on an animation state / at a normalized time | `Reaction2Behaviour` (Animator state behaviour, `Time` 0-1) |
| Call a method on the character from an animation | `MessagesBehavior` (message = method name on an `IAnimatorListener`) |
| Trigger volume -> events | `TriggerEnter`, `TriggerExit`, `TriggerProxy` (`Malbers ▸ Utilities ▸ Colliders`) |
| Large sensor area with many characters around | `TriggerProxy` **Detection** = `Interval Query` ([details](reference/interactions-pickables.md)) |
| Log from a reaction list | `[Debug]` reaction |
| Browse every ID | `Tools ▸ Malbers Animations ▸ Show All IDs` |
| Find who raises an event | MEvent inspector `Find Invokers` (edit mode) / `Find Listeners` (Play Mode) |

More components: [reference/utility-components.md](reference/utility-components.md). MEvent API: [reference/mevents.md](reference/mevents.md). IDs: [reference/ids.md](reference/ids.md). UnityEvent pitfalls: [reference/unityevent-gotchas.md](reference/unityevent-gotchas.md).

## Rules the Code Enforces

- **Reactions never run in Edit Mode.** `Reaction.TryReact` returns `false` when `!Application.isPlaying`. Test reactions in Play Mode only.
- **A reaction resolves its own target.** The dynamic target passed in is searched with `GetComponent`, then `GetComponentInParent`, then `GetComponentInChildren` for `ReactionType`. If nothing is found the reaction silently returns false. `Local Target` overrides the dynamic one (a null local target is skipped with a warning). Reactions on a prefab asset (not in a scene) are ignored.
- **Per-reaction gate**: each reaction row can **Use Condition** (a Conditions2 evaluated on the reactor) and a **Delay** in seconds.
- **Every row of a Reaction2 list runs**, even when an earlier row fails (missing target component, false condition, switched off). The list reports true only when all rows succeeded, so check each row, not just the return value, when debugging.
- **Conditions2 with no rows (or its `active` off) returns `true`.** Rows combine strictly left-to-right: each row's AND/OR joins it to the accumulated result; no precedence. Disabled rows are skipped entirely. Null rows log an error and are skipped; a throwing row logs and is skipped.
- **Dynamic vs Local target**: with `LocalTarget` on, `SetTarget` is ignored and the inspector `Target` is used.
- **MEvent listeners are called in reverse registration order**, and only entries whose response type toggle matches the Invoke overload.
- **The MEvent sender is sticky** until the next `SetSender` / `ClearSender`. Setting it once and invoking twice is fine; forgetting to clear it makes later invokes look like they came from the last sender.
- **`FloatVar`/`IntVar`/`BoolVar`/`StringVar`/`Vector*Var`/`GameObjectVar` setters fire `OnValueChanged` on every write, even with the same value.** `TransformVar` and `SpriteVar` fire only on change.
- **Scriptable Var assets keep runtime values after Play Mode** (they are assets; with Enter Play Mode Options / no domain reload nothing resets them). An editor-only hook clears scene/destroyed references from `TransformVar` and `GameObjectVar` assets when Edit Mode returns; every other type keeps its last value. Use `ResetScriptableVars` (`Malbers ▸ Variables ▸ Reset Scriptable Vars`) or set start values explicitly.
- **IDs compare by `int`** in `IDList.HasID`, `IDListCheck.Check`, the implicit `int` operator and MEvent `Invoke(IDs)`. Two assets with the same `ID` value are the same ID. Do not renumber shipped IDs: the Animator uses those ints.
- **`IDListCheck` empty list**: `Check(id)` returns `false` (use `Check(id, true)` for "empty means everything").
- **`MInteract` Index**: `m_InteractorID <= 0` lets every Interactor interact; otherwise only the Interactor whose `m_ID` matches.
- **`MLocalVars` builds its dictionary in `Start`.** Reading vars earlier fails. Names are case sensitive (`does not contain the var <X>. Vars are Case sensitive!!`).
- **MReactions (no 2) and the `[Obsolete] Reaction Var` asset are obsolete.** Use `MReactions2`, `Reaction2`, `MReactions2Var`. `z_Multiple Reactions [Obsolete]` (`ListReaction`) too.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Player HUD/camera reacts when an AI equips, aims or sprints | Global MEvent, listener `Owner Filter = Ignore` | Set Sender on the raise + `MustMatch` Owner = `Player` TransformVar; or strip MEvent calls from the AI prefab |
| Listener entry never responds | Wrong response type toggled; listener disabled; `MustMatch` with empty Owner | Match the Invoke overload; turn on the entry `debug` and read the SKIPPED reason |
| Method taking `object` missing from the UnityEvent dropdown | UnityEvents only bind `bool/int/float/string/enum/UnityEngine.Object` params | Expose typed overloads (as `MConditions2.Evaluate(int/float/bool/string)` does) |
| `ArgumentException: Object of type 'UnityEngine.Object' cannot be converted to type 'UnityEngine.Sprite'` in Play Mode | Persistent call with an Object argument left `None` | Use the `[Event]` reaction (already fixes it) or call `MalbersAnimations.UnityEventTools.FixNullObjectArguments(evt)` once before invoking |
| Edit-mode script invokes a UnityEvent, nothing happens | Persistent calls default to Runtime Only; Reactions refuse to run outside Play Mode | Test in Play Mode |
| Reaction does nothing, no error | Target lacks the `ReactionType` component in self/parents/children; `Active` off; condition false | Use Local Target or a correct dynamic target; add a `[Debug]` reaction |
| Rows below a failed reaction still run | Every row runs; a failed row only makes the list result false | Gate rows with **Use Condition**, or run the list from `MConditions2` Then / Else Reactions |
| Value left from last Play session appears at start | Scriptable Var assets are not reset | `ResetScriptableVars` or initialise on enable |
| Lock-on/aim UI lights up on Play | Old scene reference stored in a TransformVar | Handled for Transform/GameObject vars on Play exit; for custom vars clear them yourself |
| Condition always true | Empty list or list `active` off | Add rows / enable the list |
| Condition always false after inspector edits in Play Mode | Custom condition caches a typed Target without overriding `HasTarget` | Override `HasTarget => Target != null` |
| Payload condition logs `received no value` | `MConditions2.Evaluate()` called instead of `Evaluate(value)` | Call a typed overload |
| Focus never moves to the next item | `Single Focus` off, or code calling `TriggerProxy.ResetTrigger()` while the area stays on | Keep Single Focus; call `RefreshColliders()` instead of `ResetTrigger()` |
| New list element in a custom editor has red `None (Float Var)` slot / copies previous row's calls | `arraySize++` zero-inits the first element and duplicates the last one | Reset `UseConstant`, `ConstantValue`, `Variable` and clear UnityEvent call arrays after adding |
| `CS0104 'StringComparer' is an ambiguous reference` | `using MalbersAnimations.Scriptables;` brings a `StringComparer` component | Write `System.StringComparer.Ordinal` |

## Verification

- **MEvent**: toggle `debug` on the asset. Invokes log `<EventName> - Invoke(value) Type(type) Sender[X]`. With debug on, the asset inspector shows **Invoke Void** / typed **Invoke** buttons in Play Mode. `Find Invokers` lists every UnityEvent that invokes it.
- **MEventListener entry**: per-entry `debug` logs `[Owner] → [Event] : LISTENING`, then `RESPONSE Sender:[X]` or `SKIPPED by Owner Filter [MustMatch] ... Owner:[..] Sender:[..]`, `SKIPPED Entry is Disabled`, `SKIPPED [Float] Response is Disabled`.
- **Conditions2**: per-row debug prints `Condition: [name] Result: True Object: X`. `MConditions2.debug` prints `[name] → Conditions Result → [True]` and `Conditions are disabled → the result defaults to [True]`.
- **Reactions**: add a `[Debug]` reaction (optionally Pause Editor). `MReactions2` shows a Play button in Play Mode. Empty list logs `Reaction is Empty. Please use any reaction`.
- **Scriptable Vars**: `debug` on the asset logs every write (`Name -> [ 1.000 ]`).
- **Interactor / Interactable**: `debug` logs `Interactor: [Steve] -> [Interact with [Door] [ID: 0]]`, `Focus next ...`; `Interactable: [Door] -> [Focused by [Steve] [ID: 0]]`.
- **MPickUp**: `debug` logs `[Root] - [Focused Item - X]`, `Try Pick Up`, `Item Picked - X`, `Item Dropped - X`.
- With Unity Editor access (e.g. an MCP for Unity server), inspect live listeners, var values and reaction lists instead of guessing. Edit prefabs through `SerializedObject` / `PrefabUtility`, never by hand-editing YAML (Reaction2/Conditions2 use `[SerializeReference]`).
