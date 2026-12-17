# Conditions2 reference and catalogue

Source: `Assets/Malbers Animations/Common/Scripts/Conditions2/`. Namespace `MalbersAnimations.Conditions` (`C2_LocalVar` is in `MalbersAnimations`).

## Types

| Type | Kind | Purpose |
|---|---|---|
| `ConditionCore` | abstract Serializable class | One check. `[SerializeReference]` polymorphic, `ICloneable` |
| `Conditions2` | struct `{ [SerializeReference] ConditionCore[] conditions; bool active; }` | The list used everywhere (`PickUpCondition`, `FocusConditions`, reaction `condition`, `TriggerProxy.Conditions`...). `Count`, `Valid` (`active` and non-empty), `Evaluate(Object target)`, `EvaluateValue(object)`, `EvaluateValue(Object, object)`, `Add(ConditionCore)`, `Add(Conditions2)`, `Remove(int index)`, `Remove(string description)`, `RemoveFirst()`, `RemoveLast()`, `static FindConditions2ByName(MonoBehaviour, string, out Conditions2)` |
| `MConditions2` | MonoBehaviour, `Add Component ▸ Malbers ▸ Interactions ▸ Conditions2` | if/else component (below) |
| `MConditionsMultiple` | MonoBehaviour, `Add Component ▸ Malbers ▸ Interactions ▸ Conditions Multiple` | Ordered list of `ConditionWithResponse` (`conditions`, `Then`, `Else`); `EvaluateAll()`, `EvaluateCurrentCondition()`, `EvaluateConditionAtIndex(int)`, `MoveToNextCondition()`, `RestartSequence()`, `ResetAllConditions()`, `Evaluate_OnTrue(bool)`, `Evaluate_OnFalse(bool)`, `Evaluate_OnInt(int)` |

### Per-row fields (row icons)

| Field | Icon | Behaviour |
|---|---|---|
| `active` (default true) | toggle | Off = row ignored (neither seeds the result nor applies its connector) |
| `invert` | NOT icon ("Invert Condition. The result will be the opposite") | Negates this row |
| `OrAnd` | `AND` / `OR` button | Connector between the accumulated result and this row (ignored on the first active row) |
| `LocalTarget` | Dynamic / Local Target icon | Local: use the row's own `Target` field; dynamic calls are ignored |
| `desc` | Edit icon | Description |
| `debug` | debug icon | Logs `Condition: [NOT][name] Result: X Object: Y` |

### Evaluation rules

- Empty list or `active == false` → `true`.
- Left-to-right fold, no precedence: `A AND B OR C` = `(A && B) || C`.
- Null row → `[Null] Condition [i] not Allowed. Please Check your conditions.` and skipped.
- Row throws → `Condition [i] [name] threw while evaluating. Please Check your conditions.` + the exception; skipped.
- `Evaluate(Object)` calls `SetTarget(target)` on each row; `SetTarget` resolves the typed target only when the object changed or `HasTarget` is false.
- `EvaluateValue(target, value)` passes a raw value to `_SetValue(object)` (payload conditions) and also sets the target, so target rows and payload rows can be mixed.

## MConditions2 component

| Field | Default | Notes |
|---|---|---|
| `EvaluateOnEnable`, `EvaluateOnDisable` | false | |
| `Repeat`, `repeatTime` | false, 0.1 | `InvokeRepeating` while enabled |
| `GameObjectReference target` | - | Dynamic target for `Evaluate()` |
| `Conditions2 conditions` | | |
| `UnityEvent Then`, `Else` | | Events tab |
| `Reaction2 ThenReactions`, `ElseReactions` | | Reactions tab; target = `target` or own GameObject |
| `debug` | false | `[name] → Conditions Result → [True]` |

Methods: `Evaluate()`, `Evaluate(Object)`, `Evaluate(int)`, `Evaluate(float)`, `Evaluate(bool)`, `Evaluate(string)` (payload), `Evaluate(object)` (code only), `TryEvaluate(Object)` → bool, `TryEvaluateValue(object)` → bool, `InvokeThen()`, `InvokeElse()`, `Target_Set(GameObject|Component)`, `Target_Clear()`, `Pause_Editor()`. Rows' `OnEnable()/OnDisable()` hooks are called by the component.

## Catalogue (menu path → class → typed target)

"Target" is what the dynamic target is resolved to (via `MTools.VerifyComponent`, which searches the object and its hierarchy).

### Animal

| Menu | Class | Target | Options |
|---|---|---|---|
| `Animal/General` | `C2_AnimalGeneral` | MAnimal | Grounded, RootMotion, FreeMovement, AlwaysForward, Sleep, AdditivePosition, AdditiveRotation, InZone, InGroundChanger, Strafing, CanStrafe, MovementDetected, InTimeline |
| `Animal/States` | `C2_AnimalState` | MAnimal | ActiveState, Enabled, HasState, LastState, SleepFromMode, SleepFromState, SleepFromStance, Pending, IsPersistent |
| `Animal/Modes` | `C2_AnimalMode` | MAnimal | PlayingAnyMode, PlayingMode, PlayingAbility, PlayingAbilities, PlayingAbilityByIndex, HasMode, HasAbility, HasAbilityIndex, Enabled, ActiveAbilityIndex, DefaultAbilityIndex |
| `Animal/Stances` | `C2_AnimalStance` | MAnimal | CurrentStance, DefaultStance, LastStance, HasStance |
| `Animal/Speeds` | `C2_AnimalSpeed` | MAnimal | VerticalSpeed, CurrentSpeedSet, CurrentSpeedModifier, ActiveIndex, IsSprinting, CanSprint |
| `Animal/Strafe` | `C2_AnimalStrafe` | MAnimal | Strafing, CanStrafe |
| `Animal/In Zone` | `C2_AnimalInZone` | MAnimal | `ZoneID` (default -1): true while the animal is inside a `Zone` / `Zone2` with that Zone ID. A negative `ZoneID` is always true, even outside any zone; for "inside any zone" use `Animal/General` → InZone. See [zone2.md](zone2.md) |
| `Animal/Move Direction Angle` | `C2_AnimalDirectionAngle` | MAnimal | |
| `Animal/Animal AI` | `C2_AnimalAI` | MAnimalAIControl | enabled, HasTarget, HasNextTarget, Arrived, Waiting, InOffMesh, CurrentTarget, NextTarget |
| `Riding/Rider is Riding` | `C2_Rider` | Component (MRider) | IsRiding, IsMounting, IsDismounting, AnimalInMountTrigger |

### General

| Menu | Class | Target / fields |
|---|---|---|
| `General/Stats` | `C_Stats2` | Stats; `stat` (StatID), `Condition` (HasStat, Enabled, Full, Empty, Regenerating, Degenerating, Inmune, Value, ValueNormalized, MaxValue, MinValue), `Compare`, `Value` |
| `General/Malbers Tag` | `C2_MalbersTag` | GameObjectReference; HasAnyTag, HasAnyTagInParent, HasAllTags, HasTagInChildren; `tags` |
| `General/Check Distance` | `C2_Distance` | `Target`, `Target2`, `Condition` (default Less), `Distance` (5) |
| `General/Check Angle` | `C2_Angle` | `Target`/`Direction`, `Target2`/`Direction2`, `Compare`, `Angle`, `useSignedAngle`, `Axis` |
| `General/Check Angle from Origin` | `C2_AngleFromOrigin` | |
| `General/Aim Angle` | `C2_AimAngle` | Aim; `axis` (Horizontal = left-right from the character forward, Vertical = up-down from the horizon), `Limit` (default -90 to 90): range the aim angle must be inside, `AngleOffset` (FloatReference, 0): rotates the range, e.g. -90 with Limit -60 to 60 = left side only. Invert for "outside". Draws the arc in the Scene view (`GizmoRadius`) |
| `General/Input Source` | `C2_InputSource` | IInputSource on the target; true while `inputName` is pressed |
| `General/Member Compare (get)` | `C2_MemberCompare` | Any Object; compares a field/property/method value |
| `General/Try Chance (0:1)` | `C2_Weight` | No target; true when `Random.Range(0,1) <= Weight` |
| `General/Local MVariable` | `C2_LocalVar` | MLocalVars; `varName`, `type`, compare value |
| `Interactor/Item Focused` | `C2_FocusedInteractor` | MInteractor; `InteractableID` (-1 = any) |
| `PickDrop/Pickeable Focused` | `C2_FocusedPickable` | MPickUp; `ID` (-1 = any) |
| `PickDrop/Has Item Picked` | `C2_PickDropHasItem` | MPickUp; true when an item is held and its Pickable `ID` equals this `ID`. `ID = -1` (default) = any held item |

### Unity

| Menu | Class | Options |
|---|---|---|
| `Unity/GameObject` | `C2_GameObject` | ActiveInHierarchy, ActiveSelf, Null, Equal, isPrefab, isName, Layer, isStatic, isTag |
| `Unity/GameObject has Component` | `C2_HasComponentGameObject` | |
| `Unity/Transform` | `C2_Transform` | Null, Equal, Child, Parent, GrandChild, GrandParent, SameHierarchy, Name |
| `Unity/Transform Values` | `C2_TransformValues` | Position, Rotation, Scale |
| `Unity/Behavior` | `C2_Behaviour` | Enabled, ActiveAndEnabled |
| `Unity/Collider` | `C2_Collider` | Enabled, Equal, isTrigger, PhysicMaterial, isBox, isCapsule, isSphere, isMeshCollider |
| `Unity/Layers` | `C2_Layers` | `Layer` |
| `Unity/Animator Parameter` | `C2_AnimatorParameter` | Animator |

### Values

| Menu | Class | Notes |
|---|---|---|
| `Values/Boolean`, `Values/Integer`, `Values/Float`, `Values/String`, `Values/Vector2`, `Values/Vector3` | `C2_Bool`, `C2_Integer`, `C2_Float`, `C2_String`, `C2_Vector2`, `C2_Vector3` | Compare `Value1` with `Value2` (References: Local / Scriptable Var / member) |
| `Values/Bool Listener`, `Int Listener`, `Float Listener`, `String Listener` | `C2_BoolVarListener`, ... | Compare a Var Listener component's value on the target |
| `Values/Payload Int`, `Payload Float`, `Payload Bool`, `Payload String` | `C2_PayloadInt`, ... | Compare the value passed to `MConditions2.Evaluate(value)`; without a value they return false and (debug) log `received no value. Call MConditions2.Evaluate(value) instead of Evaluate().` |
| `Values/Runtime GameObject Set` | `C2_RuntimeGameObjectSet` | `Target` = the `RuntimeGameObjects` asset (always assign it in the row; the dynamic target is not used). `Condition`: Empty, Size (count equals `Size`), HasItem (`item`) |

### Other systems

| Menu | Entries | Details |
|---|---|---|
| `Super Item/[Manager] ...` (target `SuperItemManager`) | Has Item Equipped, Has Item Equipped By Tag, Has Super Item in Holster, Owns Super Item, Holster Occupied, Item Equipped or Holstered, Has Free Slot, Is Locked, Item In Use [Any Action], Action Is Playing, Active Action Set Is, Is Dual Wielding | `malbers-ac-super-item` |
| `Super Item/[Super Item] ...` (target `SuperItem`) | Has Target, Has User, Has Tag, Is On Side, Is Action Playing, Is Set Active, Is Equipped, Is Holstered, Is Dual Wielding | `malbers-ac-super-item` |
| `Super Item/Pouch/Has Ammo` | | `malbers-ac-super-item` |
| `Weapon/Is Equipped`, `Weapon Manager/...` | Has Weapon Equipped, Has Weapon Equipped [Tag], Current Weapon Aiming, Current Weapon Action | Legacy Weapon Manager |

`ComparerNumber` values: Equal, Greater, Less, NotEqual, GreaterEqual, LessEqual. Extension: `float.MCompare(float, ComparerNumber)`, `int.MCompare(int, ComparerNumber)`.

## Writing a custom Condition

Template: [../templates/CustomCondition.cs.txt](../templates/CustomCondition.cs.txt).

| Member | Required | Notes |
|---|---|---|
| `protected abstract bool _Evaluate()` | yes | Pure check; `invert` and debug are applied by the base |
| `protected abstract void _SetTarget(UnityEngine.Object target)` | yes | Resolve your typed target, usually `VerifyComponent(target, ref Target)` |
| `public virtual bool HasTarget` | recommended | Return `Target != null` so a lost cached target is re-resolved |
| `public virtual string DynamicName` | no | Row title |
| `protected virtual void _SetValue(object value)` | no | Receive a payload from `EvaluateValue` |
| `OnEnable()`, `OnDisable()`, `TargetHasChanged()`, `DrawGizmos(Component)`, `DrawGizmosSelected(Component)` | no | Hooks |

Class requirements are the same as reactions: `public`, `[System.Serializable]` on the class itself (the attribute is not inherited from the base class), non-abstract, non-generic, `[AddTypeMenu("Path")]` for the menu entry. The `+` menu lists matching types from every assembly, so the class can live in your own asmdef as long as it references `MalbersAnimations`. Put a typed `Target` field behind `[Hide(nameof(LocalTarget))]` so it only shows when Local Target is on.
