# UnityEvent pitfalls in AC projects

AC wires almost everything through UnityEvents (MEvent listeners, Interactables, Pickables, Stats, Zones...). These Unity behaviours explain most "wiring is broken" reports.

## The function dropdown is a search popup

With the package installed, the function dropdown of every UnityEvent in the Inspector opens a searchable popup instead of Unity's nested menu (`Common/Scripts/Editor/Utilities/UnityEventFunctionSearch.cs`). It lists exactly the same functions as the stock menu, grouped per component and parameter type (Dynamic, No Parameters, bool, int, float, string, object types).

- Type to search; tokens split by space, `/`, `>` or `.` must all match "component function" (`gameobject/setactive`, `anim settrigger`).
- Enter / Right opens a component, Left / Backspace goes back, Tab / Shift+Tab changes component, Escape clears the search and then closes.
- **Alt + click** opens the original Unity menu. That is also what shows when the popup cannot be built on a given Unity version.
- A method missing from the popup is missing from the stock menu too: see section 2.

## 1. Persistent calls are Runtime Only by default

A call added in the Inspector has call state **Runtime Only**. Invoking the event from edit-mode code (an editor script, an MCP `execute_code`, a test in Edit Mode) runs nothing, with no error or log. It looks exactly like broken wiring.

- Reactions refuse to run in Edit Mode on their own (`Reaction.TryReact` returns false when not playing).
- Verify wiring in Play Mode, or read it without invoking: `evt.GetPersistentEventCount()`, `GetPersistentTarget(i)`, `GetPersistentMethodName(i)`.
- If you must invoke at edit time, do it on a throwaway scene instance whose call state you switch to Editor And Runtime, never on the prefab asset.

## 2. Methods with `object` (or struct/custom class) parameters cannot be bound

The UnityEvent dropdown only lists methods with zero parameters or one parameter of type `bool`, `int`, `float`, `string`, an enum, or a `UnityEngine.Object` subtype (static binding), plus methods matching the event's own generic arguments (dynamic binding). A `void Evaluate(object value)` never appears.

Pattern used across the package: expose concrete overloads that forward to one implementation, for example `MConditions2.Evaluate(int)`, `Evaluate(float)`, `Evaluate(bool)`, `Evaluate(string)` → `TryEvaluateValue(object)`; `MLocalVars.Pin_SetValue(int/float/bool/...)`; `MEvent.Invoke(...)` overloads and the `InvokeAs*` converters. Do the same in your own components.

For events that must carry several values prefer one struct argument on a custom `UnityEvent<T>` subclass (the package does this with `RayCastHitEvent`, `TrajectoryEvent`).

## 3. An Object argument left `None` throws in Play Mode

A persistent call whose Object argument is left empty (for example `MEvent.Invoke(Sprite)` with `None` to clear a UI icon) deserializes the empty slot as a "fake null". When Unity builds the call list at the first `Invoke` in Play Mode it throws:

`ArgumentException: Object of type 'UnityEngine.Object' cannot be converted to type 'UnityEngine.Sprite'`

The exception happens before any listener runs, so it escapes into whatever raised the event (an equip sequence, a pick-up...) and leaves it half done.

Fixes:
- In a Reaction2 list use the `[Event]` reaction (`UnityEventReaction`): it calls `MalbersAnimations.UnityEventTools.FixNullObjectArguments(Invoke)` once and catches failures with `[Event] Reaction failed. Persistent calls: [Target.Method] ...`.
- In your own component, call `MalbersAnimations.UnityEventTools.FixNullObjectArguments(myEvent)` once before the first `Invoke` of any inspector-authored event whose Object argument may be empty. Always fully qualify it: `UnityEditor.Events.UnityEventTools` has the same class name.
- Or use a dedicated "clear" method (`TransformVar.SetNull()`, `MEvent.ClearSender()`, a `ResponseNull` response) instead of passing `None`.

## 4. Adding list elements from editor code copies the previous element

`SerializedProperty.arraySize++` / `InsertArrayElementAtIndex` does not run field initializers. The first element of an empty list is zeroed (references come back with `UseConstant = false`, showing a red `None (Float Var)` slot and reading the unset variable); every later element duplicates the previous last one, including all its UnityEvent persistent calls and toggles (e.g. a new `MEventListener` entry that fires the previous entry's calls too). After adding, reset `UseConstant`, `ConstantValue`, `Variable`, every bool flag, and `ClearArray()` each `m_PersistentCalls.m_Calls`.

## 5. MEvents are global

Any prefab that raises MEvents raises them for everybody. AI copies of player prefabs must either raise with a sender (and HUD listeners use `Owner Filter = MustMatch`) or have their player-only MEvent calls removed. See `mevents.md`.

## 6. Sticky sender

`MEvent.SetSender` persists until replaced or cleared. If one caller sets a sender and another invokes the same event without one, the second invoke is attributed to the first caller. Use `[MEvent]` with Set Sender off (it clears) or call `ClearSender()` before owner-less invokes.
