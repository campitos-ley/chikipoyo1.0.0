# Reactions2 reference and catalogue

Source: `Assets/Malbers Animations/Common/Scripts/Core/Reaction.cs`, `Reaction2.cs`, `MReactions2.cs`, `MReactions2Var.cs`, `Reactions/`, plus reactions that live next to their system. Namespace `MalbersAnimations.Reactions`.

## Types

| Type | Kind | Purpose |
|---|---|---|
| `Reaction` | abstract Serializable class | One action. `[SerializeReference]` polymorphic |
| `Reaction2` | struct `{ [SerializeReference] Reaction[] reactions }` | The list you put on components (`Then Reactions`, `EnterReaction`, ...). `Count`, `IsValid`, `ReactionType` (first row), `TryReact(Component|GameObject)`, `React(...)`, `Invoke(...)`. Every row runs top to bottom; the result is true only when all rows succeeded (see Execution rules) |
| `MReactions2` | MonoBehaviour, `Add Component ▸ Malbers ▸ Animal Controller ▸ Reactions 2` | `FindTarget`, `Target`, `ReactOnEnable`, `ReactOnDisable`, `reactions`. Methods: `React()`, `React(int index)`, `React(Component)`, `React(GameObject)`, `Pin(int)`, `React_Pin(Component|GameObject)`, `Target_Set(GameObject|Component)`, `Target_Clear()`, `GetTarget()` (the inspector search button). `FindTarget` ("GetTarget on Enable"): on `OnEnable`, when no `Target` is assigned, searches this GameObject then its parents for the first reaction's `ReactionType` (an assigned Target always wins). With no Target, `React()` only runs Local Target rows. Execution order 1000 |
| `MReactions2Var` | ScriptableObject, `Create ▸ Malbers Animations ▸ Reactions2 Var` | Reusable list: `React(Component|GameObject|Transform|GameObjectVar|TransformVar)` (warns `There's no component set to apply the reactions` on null) |
| `Reaction2Behaviour` | Animator `StateMachineBehaviour` | `reactionsOnAnimator` list of `Reaction2B`: `Time` (normalized 0-1; 0 = on enter), `reactions`, `ExecuteOnExit` (default true), `ExitInTransition` (default true), `IgnoreInTransition` (state names). Target = the Animator's GameObject |
| `Reaction2RangeBehaviour` | Animator behaviour | Reactions over a normalized time range (see the file) |
| `MReactions`, `MReactionsVar` (`[Obsolete] Reaction Var`), `ListReaction` | obsolete | Keep for old data only |

### Per-row fields on every `Reaction` (drawn as row icons)

| Field | Icon / label | Behaviour |
|---|---|---|
| `bool Active` (default true) | toggle | Off = skipped |
| `bool useLocal` + `Component localTarget` | Dynamic / Local Target icon | Local ignores the dynamic target |
| `float delay` | Delay icon | Seconds; runs through a hidden `Reaction Delay` GameObject |
| `bool useCondition` + `Conditions2 condition` | Use Condition | Evaluated on the reactor before running |
| `string desc` | Edit icon | Description |
| Help button | `?` | Opens the class `[HelpURL]` (greyed out when none) |

### Execution rules

1. `!Application.isPlaying` → returns false (never runs in Edit Mode).
2. `Active` false → skipped. Condition false → skipped.
3. Target resolution (`VerifyComponent`): the target itself if it is (or derives from) `ReactionType`, otherwise `GetComponent` → `GetComponentInParent` → `GetComponentInChildren`. `ReactionType == typeof(GameObject)` accepts anything. Not found → silently false.
4. Target on a prefab asset → logs `Component's GameObject is not in the scene. Ignoring the Reaction.`
5. `delay > 0` → deferred; otherwise `_TryReact(component)` runs immediately.
6. In a `Reaction2` list every row runs, even after a row returns false (target component not found, condition false, row `Active` off, or the reaction itself reports failure). The list returns true only when all rows succeeded.
7. Also in a `Reaction2` list: a null row logs `There's a null Reaction. Please check all your reactions.`; a Local Target row with no target logs `Reaction {i} is set to use Local Target but the Local Target is null. Skipping this reaction.`

## Catalogue (menu path in the `+` list → class → target component)

### General / debugging

| Menu | Class | Target | What it does |
|---|---|---|---|
| `[Debug]` | `DebugReaction` | Component | Logs `log` with MessageType (Info/Warning/Error); optional `pauseEditor` |
| `[Event]` | `UnityEventReaction` | Component | `Invoke` (ComponentEvent) with the reactor. Fixes empty Object args, catches and names broken calls (`[Event] Reaction failed. Persistent calls: ...`) |
| `[MEvent]` | `MEventReaction` | Component (event is the real target) | Invoke an MEvent, optional Set Sender, typed `Param` |
| `[Member Get]` | `MemberGetReaction` | Component | Read a field/property/method (`MemberValueGetter`) and send it to typed events |
| `[Member Set]` | `MemberValuesSetReaction` | Component | Set one or more members (`MemberValuesSetter`) |
| `[Reaction Var]` | `ScriptableReaction` | from the var's first row | Run a `MReactions2Var` asset |
| `General/Reposition` | `RepositionReaction` | Transform | Snap to `Parent` / named `Child` (Position/Rotation/Scale) |
| `Malbers/Tags` | `TagReaction` | `Tags` | `action` Add / Remove a Malbers `Tag` |
| `Malbers/Variables/Local Variable` | `MLocalVarsReaction` | `MLocalVars` | Set a Local Var (only if the var already exists) |
| `Malbers/Scriptables/Set Bool Var Listener` / `Set Float Var Listener` / `Set Int Var Listener` | `SetBoolVarReaction` / `SetFloatVarReaction` / `SetIntVarReaction` | Bool/Float/IntVarListener | Set a listener's value; `ID = -1` → first listener found |

Not in the menu any more (classes kept only so old data still loads): `MemberSetReaction` (the single-member Member Set; use `[Member Set]`) and `Condition2Reactions` (does nothing now). `z_Multiple Reactions [Obsolete]` (`ListReaction`) is still listed but obsolete.

### Unity

| Menu | Class | Target | Options |
|---|---|---|---|
| `Unity/Animator SetParameter` | `AnimatorReaction` | Animator | `parameters` list |
| `Unity/Behaviour` | `BehaviourReaction` | Behaviour | `SetEnable` (value) / `Destroy` (time) |
| `Unity/Collider` | `ColliderReaction` | Collider | flags `Enable`, `IsTrigger`, `Material` |
| `Unity/GameObject` | `GameObjectReaction` | GameObject | `Enable`, `Disable`, `Instantiate` (`Value`) |
| `Unity/Dont Destroy On Load` | `DontDestroyOnLoadReaction` | GameObject | |
| `Unity/Unpersist Object` | `UnPersistObject` | GameObject | Back to the active scene |
| `Unity/Messages` | `MessageReaction` | Component | `messages` (MessageItem[]), `sendToChildren`, `UseSendMessage` |
| `Unity/Particle System` | `ParticleReaction` | ParticleSystem | `Color`, `Rate` |
| `Unity/Rigidbody/RigidBody Properties` | `RigidBodyReaction` | Rigidbody | `IsKinematic`, `UseGravity`, `Drag`, `AngularDrag`, `Constraints`, `Collisions` |
| `Unity/Rigidbody/RigidBody Add Force` | `RigidBodyForceReaction` | Rigidbody | `action`: AddForce, AddForceAtPosition, AddExplosion, AddTorque, AddRelativeForce, AddRelativeTorque, ResetLinearVelocity, ResetAngularVelocity, ResetAllVelocity; `mode` (ForceMode), `direction`, `force`, `radius`, `upModifier` |
| `Unity/Rigidbody/RigidBody [Add]` | `AddRigidBodyReaction` | Component | Adds a Rigidbody |
| `Unity/Sound [Audio]` | `SoundReaction` | AudioSource | `resource`, `volume`, `pitch` ranges, `spatialBlend`, `loop` |

### Animal (target `MAnimal`, base `MReaction`)

| Menu | Class | Options |
|---|---|---|
| `Malbers/Animal/State` | `StateReaction` | `type`: Activate, AllowExit, ForceActivate, Enable, Disable, SetExitStatus, ExitToState, Replace, SetPersistent; `ID`, `EnterStatus`, `ExitStatus` |
| `Malbers/Animal/State Enable-Disable` | `StateEnableReaction` | `states` (IDListCheck<StateID>) |
| `Malbers/Animal/Mode` | `ModeReaction` | `type`: Play, Interrupt, Stop, SetActiveIndex, Enable, Disable, CoolDown, ResetActiveIndex, ForceActivate, EnableAbility, DisableAbility, PlayActiveIndex; `ID`, `Ability` (-99 = random), `abilityStatus`, `AbilityTime`, `ModePower` |
| `Malbers/Animal/Mode Enable-Disable` | `ModeEnableReaction` | |
| `Malbers/Animal/Mode Power` | `ModeSetPowerReaction` | |
| `Malbers/Animal/Stance` | `StanceReaction` | `action`: Set, SetPersistent, Toggle, SetDefault, ResetToDefault, ResetPersistent, RestoreDefaultStanceValue; `ID` |
| `Malbers/Animal/Stance Enable-Disable` | `StanceEnableReaction` | |
| `Malbers/Animal/Speeds` | `SpeedReaction` | `type`: Activate, Increase, Decrease, LockCurrentSpeed, LockSpeed, TopSpeed, AnimationSpeed, GlobalAnimatorSpeed, SetRandomSpeed, Sprint, CanSprint; `SpeedSet` (name), `Index` |
| `Malbers/Animal/Movement` | `MovementReaction` | UseCameraInput, Sleep, LockInput, LockMovement, AlwaysForward, UseCameraUp, LockForward, LockHorizontal, LockUpDown, TurnMultiplier, AnimatorSpeed, TimeMultiplier, GlobalRootMotion, FreeMovement |
| `Malbers/Animal/Align to Ground` | `AlignToGroundReaction` | |
| `Malbers/Animal/Gravity` | `GravityReaction` | Enable, Reset, GroundChangesGravity, AlignToGravityDirection |
| `Malbers/Animal/Strafe` | `StrafeReaction` | `Strafe` (BoolReference) |
| `Malbers/Animal/Teleport` | `TeleportReaction` | `Destination`, `UseRotation` |
| `Malbers/Animal/Add Force to Animal` | `ForceReaction` | `Mode` (Local, World, TargetPush, TargetPull), `Direction`, `time`, `force`, `Acceleration`, `ExitDrag`, `ResetGravity` |
| `Malbers/Animal/Zone Force` | `ZoneForceReaction` | Continuous force while inside a zone (wind, spring pad). `action` Enter: `Direction` (Transform whose Up is used; empty = world up), `Force` (10), `EnterAcceleration` (2), `LimitForce` (8), `ForceGrounded`, `ForceAirControl` (true). `action` Exit: `ExitDrag` (4). Put Enter on a zone's Activation Reaction and Exit on its Exit Reaction (see [zone2.md](zone2.md)) |

Details on what each state/mode action means: `malbers-ac-modes` and `creating-animal-states`.

### Other systems (see their skills)

| Menu | Class | Target | Skill |
|---|---|---|---|
| `Malbers/Stats/Stat Modify`, `Malbers/Stats/Stat (Enable-Disable)` | `StatReaction`, `StatEnableReaction` | Stats | `malbers-ac-damage-stats` |
| `Malbers/Damage/Damageable Set Profile` | `MDamageableReaction` | MDamageable | `malbers-ac-damage-stats` |
| `Malbers/Damage/Play Combo` | `ComboReaction` | ComboManager | `malbers-ac-modes` |
| `Malbers/IK` | `IKReaction` | IIKSource | `malbers-ac-ik-aim` |
| `Tools/Aim`, `Tools/Align Look At`, `Tools/Align to Aim Direction` | `AimReaction`, `AlignReaction`, `AlignToAimDirection` | Aim / Component | `malbers-ac-ik-aim` |
| `Tools/Projectile Thrower` | `MProjectileThrowerReaction` | MProjectileThrower | `malbers-ac-damage-stats` |
| `Tools/Weapon Trail` | `WeaponTrailReaction` | MWeaponTrail | |
| `Malbers/Animator Sound [Audio]` | `AnimatorEventSoundReaction` | AnimatorEventSounds | |
| `Malbers/Super Item/[Manager] ...` (Global, Equip - Unequip, Pick Item, Drop Item, Item Action, Item Action Set), `[Item] ...` (Action, Action Set, Equip - Unequip, Target, Toggle), `[Pouch] Ammo` | Super Item reactions | SuperItemManager / SuperItem / PouchManager | `malbers-ac-super-item` |
| `Malbers/Weapon Manager/...` (Weapon Manager Global Actions, Weapon Equip-Unequip, Weapon Holster-UnHolster (Draw-Store), Weapon Drop) | `WeaponReaction*` | MWeaponManager | legacy Weapon Manager |
| `Malbers/Inventory/...` | Inventory integration reactions | only with the Inventory integration installed | |

## Writing a custom Reaction

Template: [../templates/CustomReaction.cs.txt](../templates/CustomReaction.cs.txt).

Requirements checked by the `+` type popup: `public` (or nested public), not abstract, not generic, not a `UnityEngine.Object`, `[System.Serializable]` on the class itself (the attribute is not inherited), derives from `Reaction`. The popup collects types from every assembly (`UnityEditor.TypeCache`), so the class can live in Assembly-CSharp or in your own asmdef that references `MalbersAnimations`. `[AddTypeMenu("Path/Name", order)]` (namespace `MalbersAnimations`) sets the menu path; without it the full type name is used. `[HelpURL]` enables the row Help button.

| Override | Required | Notes |
|---|---|---|
| `Type ReactionType { get; }` | yes | Component type to resolve on the target. `typeof(Component)` = any; `typeof(GameObject)` = no lookup |
| `bool _TryReact(Component reactor)` (protected) | yes | `reactor` is already resolved to `ReactionType`; cast it. Return true when it did something |
| `string DynamicName` | no | Row title |
| `void DrawGizmos(Component origin)` | no | Scene gizmos |

Fields use Unity serialization rules; prefer `FloatReference` / `BoolReference` etc. so users can bind them to Scriptable Vars. Hide fields conditionally with `[Hide(nameof(field), enumValues...)]` (shows the field only when the condition matches).
