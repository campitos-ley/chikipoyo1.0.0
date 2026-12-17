# Scriptable Variables, References, Listeners and Runtime Sets

Source: `Assets/Malbers Animations/Common/Scripts/Scriptables/`. Namespace `MalbersAnimations.Scriptables` (listeners are in `MalbersAnimations`).
Shipped assets: `Common/Scriptable Assets/Variables/`, `Common/Scriptable Assets/Hooks/` (TransformVars: `Player`, `Player Head`, `Player Input`, `Camera Main`, `Camera Target`, `Locked Target`, `Mouse World Position`).

## Base classes

| Class | Kind | Key members |
|---|---|---|
| `ScriptableVar` (abstract) | ScriptableObject | `Description` (editor), `debug`, `CanSerialize`, `GetSerializedValue()`, `SetSerializedValue(string)` (used by PlayerPrefs saving) |
| `ReferenceVar` (abstract, Serializable) | field wrapper | `bool UseConstant = true`, `bool UseMember = false`, `MemberGetter Member` |

Every `XReference` adds `ConstantValue` and `Variable` and a `Value` property:
- read: `UseMember` → member value (ConstantValue is the fallback); else `UseConstant || Variable == null` → `ConstantValue`; else `Variable.Value`.
- write: ignored while `UseMember` (warns once: `[FloatReference] uses a Member Reference [...]. The value is read-only and the write was ignored.`); else writes the constant or the asset.

Inspector popup (left of every reference field): **Use Local** / **Use Global** / **Use Reference** (the third only for types that support members).

Implicit conversions: `float f = myFloatRef;`, `FloatReference r = 3f;`, `FloatReference r = someFloatVar;` (the latter sets `UseConstant = false`). Same pattern for other types.

Constructors worth knowing when authoring fields: `new FloatReference(1f)`, `new IntReference(0)`, `new BoolReference(true)`, `new LayerReference(-1)`, `new StringReference("x")`.

## Variable types

`Assets ▸ Create ▸ Malbers Animations ▸ ...`

| Asset class | Create menu | Reference class | `OnValueChanged` | Serializable to PlayerPrefs |
|---|---|---|---|---|
| `FloatVar` | Variables/Float | `FloatReference` | `Action<float>`, every write | yes |
| `IntVar` | Variables/Integer | `IntReference` | `Action<int>`, every write | yes |
| `BoolVar` | Variables/Bool | `BoolReference` | `Action<bool>`, every write (`UpdateValue()` re-fires) | yes |
| `StringVar` | Variables/String | `StringReference` | every write | yes |
| `Vector2Var` | Variables/Vector2 | `Vector2Reference` | every write | yes |
| `Vector3Var` | Variables/Vector3 | `Vector3Reference` | every write | yes |
| `ColorVar` | Variables/Color | `ColorReference` | | yes |
| `LayerVar` | Variables/Layer Mask | `LayerReference` | | yes |
| `TransformVar` | Variables/Transform | `TransformReference` | only on change (reference comparison) | no |
| `GameObjectVar` | Variables/Game Object | `GameObjectReference` | every write | no |
| `SpriteVar` | Variables/Sprite Var | `SpriteReference` | only on change | no |
| `MaterialVar` | Variables/Material | - | | no |
| `StringArrayVar` | Variables/String Array | - | | yes |
| `TransformOffsetVar` | Variables/Transform Offset Var | `TransformOffsetReference` | | yes |
| `FloatRangeVar` (FloatVar) | Variables/Float Range | - | `minValue`, `maxValue` | |
| `IntRangeVar` | Variables/Int Range | - | | |
| `FloatFormula` (FloatVar) | Variables/Float Formula | - | `values` list of `FloatOperation` | |
| `GameObjectList` | Variables/Game Object List | - | | |
| `AudioClipListVar` | Variables/AudioClip List | `AudioClipReference` | | |
| `MaterialListVar` | Collections/Material Set | - | | |

Useful var methods: `FloatVar.SetValue(float|FloatVar)`, `Add(float|FloatVar)`, `Randomize01()`, `Randomize(FloatRangeVar)`; `TransformVar.SetValue(Transform|GameObject|Component|TransformVar)`, `SetNull()`, `ApplyPositionTo(Transform)`, `SetParentOf(Transform)`, `SetChildOf(Transform)`, `ClearParent()`; `GameObjectVar.SetValue(GameObject|Component|GameObjectVar)`, `transform`.

## Listeners and comparers (MonoBehaviours)

Base `VarListener`: `IntReference ID` (lets `Set * Var Listener` reactions and AI pick one of several), `bool Auto = true` (subscribe to the Var's `OnValueChanged`), `bool InvokeOnEnable = true`, `Description`, `debug`.

| Component | Add Component menu | Main fields |
|---|---|---|
| `FloatVarListener` | Malbers/Variables/Float Listener (Local Float) | `FloatReference value`, `FloatEvent Raise`; `SetValue(...)`, `Invoke(...)`, `_Add/_Substract/_Multiply/_Divide(...)`, `DistanceToTransform(Transform)` |
| `IntVarListener` | Malbers/Variables/Int Listener (Local Int) | same pattern for int |
| `BoolVarListener` | Malbers/Variables/Bool Listener (Local Bool) | bool |
| `StringVarListener` | Malbers/Variables/String Listener | string. Wiring shortcuts: its context menu `Connect To Text` binds `Raise` to the `text` of a TextMeshPro text (`TMP_Text`) on the same GameObject; the TextMeshPro component's context menu `Connect to String Listener` adds the listener and binds it |
| `Vector2VarListener`, `Vector3VarListener` | Malbers/Variables/Vector2 Listener, Vector3 Listener | |
| `TransformListener` | Malbers/Variables/Transform Listener | `TransformReference value`, `OnValueChanged`, `OnValueNull` |
| `IntComparer` (IntVarListener) | Malbers/Variables/Int Comparer | `List<AdvancedIntegerEvent> compare` (comparer + value + response) |
| `FloatComparer`, `StringComparer`, `SpriteComparer`, `TransformComparer`, `ObjectComparer` | Malbers/Variables/... Comparer | comparison lists that fire events per match |

Note: `MalbersAnimations.Scriptables.StringComparer` is a component and hides `System.StringComparer` in files that import `MalbersAnimations.Scriptables`; qualify the BCL one as `System.StringComparer`.

A listener with a Local value (`UseConstant`) works as a per-object variable that can be driven from UnityEvents and read by Conditions (`Values/Float Listener` etc.) and AI.

## Hooks and runtime sets

| Component / asset | Menu | Behaviour |
|---|---|---|
| `TransformHook` | Malbers/Runtime Vars/Transform Hook | `Reference` (defaults to own transform) written into `Hook` (TransformVar) on enable; cleared on disable only if the hook still points to it. `UpdateHook()`, `DisableHook()`, `SetByName(string)` |
| `GameObjectHook` | Malbers/Runtime Vars/GameObject Hook | Same for `GameObjectVar` |
| `RuntimeGameObjects` | Create ▸ Malbers Animations ▸ Collections ▸ Runtime GameObject Set | `items`, `Count`, `IsEmpty`, `OnSetEmpty`, `OnItemAdded`, `OnItemRemoved`, `Item_Add/Item_Remove(GameObject|Component)`, `Item_Get(int|string)`, `Item_GetFirst()`, `Item_GetRandom()`, `Item_GetClosest(GameObject)`, `GetItem(RuntimeSetTypeGameObject First/Random/Index/ByName/Closest, ...)`, `Clear()` |
| `AddRuntimeGameObjects` | Malbers/Runtime Vars/Add Runtime GameObjects | Adds its GameObject to `Collection` on enable, removes on disable |
| `GetRuntimeGameObjects`, `SetRuntimeGameObjects`, `InRuntimeGameObjectsSet` | Malbers/Runtime Vars/... | Query / assign / membership helpers |
| `AudioClipCollection` | Create ▸ Malbers Animations ▸ Collections ▸ Audio Clip Collection | |

Condition `Values/Runtime GameObject Set` (`C2_RuntimeGameObjectSet`) checks membership.

## Resetting and saving

| Tool | Menu | What |
|---|---|---|
| `ResetScriptableVars` | Malbers/Variables/Reset Scriptable Vars | `ResetOnEnable` (default on), `ResetOnDisable`, `vars` list of `ScriptableVarReseter` (Var + default per type). `ResetVars()` |
| `ResetScriptableVarsAsset` | Create ▸ Malbers Animations ▸ Collections ▸ Scriptable Variables Set | Same list as an asset; `Restart()` |
| `ScriptableVarToPlayerPref` | Malbers/Utilities/Managers/Scriptable Var to Player Pref (Save\|Load) | `userPreferences` (vars with `CanSerialize`), `defaultUserOptions`, `keyPrefix`, `LoadOnAwake`, `SaveOnExit`, `SaveOnPause`, `dontDestroyOnLoad`, `OnPreferencesLoaded`, `OnPreferencesSaved`. One instance survives scene loads (`Main`) |

### Play Mode persistence

- A Scriptable Var is an asset. Values written in Play Mode are still there when Play Mode ends, and can be saved to disk if the asset is saved. With Enter Play Mode Options (domain reload disabled) nothing resets them either.
- An editor-only hook runs when Edit Mode returns and nulls any `TransformVar` / `GameObjectVar` asset still holding a scene object or a destroyed object. All other var types keep their last runtime value.
- Put start values in `ResetScriptableVars` on a bootstrap object, or set them from code on enable.
- When writing a "set only if changed" setter for a Unity Object value, compare with `ReferenceEquals`, not `!=`: a destroyed object `== null`, so a null write would be skipped.

## Editor-script gotcha

Adding an element to a serialized list via `SerializedProperty.arraySize++` / `InsertArrayElementAtIndex` does not run C# initializers: the first element of an empty list comes back zeroed (`UseConstant == false` → red `None (Float Var)` slot), later elements are copies of the previous last element (including UnityEvent calls). After adding, set `UseConstant = true`, `ConstantValue`, `Variable = null` and clear `m_PersistentCalls.m_Calls` explicitly.
