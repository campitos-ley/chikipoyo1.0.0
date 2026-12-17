# MAnimal Public API

`namespace MalbersAnimations.Controller` — `public partial class MAnimal : MonoBehaviour` (`[DefaultExecutionOrder(-10)]`, `[DisallowMultipleComponent]`). The runtime assembly `MalbersAnimations` is auto-referenced, so scripts in `Assembly-CSharp` can call everything below. Most methods are `public virtual`.

Interfaces it implements (useful to stay decoupled): `ICharacterMove` (`Move`, `RotateAtDirection`, `StopMoving`, `SetInputAxis`), `ICharacterAction` (`PlayAction(int set, int index)`, `ForceAction(int set, int index)`, `IsPlayingAction`), `ILockCharacter` (`Lock(bool)`), `ISleepController` (`Sleep`, `Grounded`), `IGravity`, `IMDamagerSet`, `IAnimatorListener`, `IRandomizer`, `IMAnimator`, `IObjectCore`, `IAnimatorStateCycle`, `IDeltaRootMotion`.

Every `IDs` asset (`StateID`, `ModeID`, `StanceID`, `MAction`...) has `implicit operator int`, so `int` overloads accept them.

## States

| Signature | Notes |
|---|---|
| `void State_Activate(StateID ID)` / `State_Activate(int ID)` | Activates if `CanBeActivated`; deferred until the current state is no longer pending if a state was just activated. Does **not** evaluate the state's Enter Conditions or `TryActivate()` |
| `void State_Activate(int ID, int StateStatus)` | Same, and passes an enter status (`StateEnterStatus`) |
| `bool State_TryActivate(int ID)` | **Query only**: `CanBeActivated && EnterConditions && TryActivate() && TryOverride`. Does not activate |
| `void State_Try(StateID ID)` | Calls `State_TryActivate` and discards the result (no activation) |
| `void State_Force(StateID ID)` / `State_Force(int ID)` / `State_Force(int ID, int enterStatus)` | `State.ForceActivate`: runs the normal activation sequence but skips the enabled/conditions, Queue and "another state was just activated" gates. The previous state becomes `LastState` and gets its exit calls; the forced state is **Pending** until its animation starts, and `OnStateChange` fires then (same as a normal activation). No-op if already active and the state cannot transition to itself |
| `void State_Activate_by_Input(StateID id, bool input)` / `(int, bool)` | Simulates the state's input button (respects `LockInput`, sleep, Enter Conditions) |
| `void State_InputTrue(StateID)` / `State_InputFalse(StateID)` | Sets the state's `InputValue` only |
| `void State_Pin(StateID)` / `State_Pin(int)` then `State_Pin_ByInput(bool)` / `State_Pin_ByInputToggle()` / `State_Pin_ExitStatus(int)` | Two-step form for UnityEvents (pick the state, then send the input) |
| `void State_AllowExit()` | `ActiveState.AllowExit()` (only works when the state `CanExit`) |
| `void State_Allow_Exit(StateID)` / `(int nextState)` / `(int nextState, int exitStatus)` | Allow exit then activate `nextState` (`-1` = none) |
| `void State_Enable(StateID)` / `State_Disable(StateID)` / int overloads | Enable/disable a state at runtime |
| `void State_SetPersistent(StateID, bool)` · `State_Persistent(bool)` · `ActiveState_Persistent(bool)` | Persistent = no other state may activate |
| `void State_Reset(StateID)` / `(int)` | Calls `ResetState()` on that state |
| `void State_Replace(State NewState)` | Swap a state (same ID) at runtime; clones it when `CloneStates`. Does nothing when the animal has no state with that ID |
| `void State_SetFloat(float)` / `(float value, float smooth)` | Writes `StateFloat` |
| `void State_SetEnterStatus(int)` / `State_SetStatus(int)` / `State_SetExitStatus(int)` | Writes `StateEnterStatus` / `StateExitStatus` |
| `void LastState_Reset()` | Sends `-1` to `LastState` |
| `State State_Get(int)` / `State_Get(StateID)` / `T State_Get<T>() where T : State` | Returns the **runtime clone** |
| `bool State_TryGet(int ID, out State state)` | |
| `bool HasState(StateID)` / `HasState(int)` / `HasState(string name)` / `HasState<T>()` | |
| `void State_EnterEvent_AddListener(StateID, UnityAction)` / `RemoveListener` · `State_ExitEvent_AddListener` / `RemoveListener` | Add creates the row in Events ▸ State ▸ On Enter Exit States when the MAnimal has none; Remove does nothing without a row |

State properties: `State ActiveState` (get; setter internal), `StateID ActiveStateID`, `State LastState`, `State QueueState`, `bool JustActivateState`, `int StateEnterStatus`, `int StateExitStatus`, `float State_Float`, `int ActiveState_Profile`, `float StateTime`, `bool InTransition`, `int AnimStateTag`, `StateID OverrideStartState` (field), `bool CloneStates` (field), `List<State> states` (field).

## Modes

| Signature | Notes |
|---|---|
| `bool Mode_TryActivate(int ModeID, int AbilityIndex = -99)` | Respects all Mode/Ability rules. `-99` = random ability of the mode, `0` = nothing |
| `bool Mode_TryActivate(int ModeID, int AbilityIndex, AbilityStatus status, float time = 0)` | Overrides the ability status (`PlayOnce`, `Charged`, `ActiveByTime`, `Toggle`, `Forever`) |
| `void Mode_Activate(ModeID)` / `(ModeID, int AbilityIndex)` / `(int ModeID, int AbilityIndex)` / `(int ModeID, int AbilityIndex, AbilityStatus status)` | Same as TryActivate without a return. Logs a warning when the mode is missing |
| `void Mode_Activate(int ModeID)` | Combined id: `4002` = mode 4, ability 2. A value under 1000 is a bare mode id and plays a random ability (`4` = mode 4, ability `-99`) |
| `bool Mode_ForceActivate(ModeID, int AbilityIndex)` / `(int ModeID, int AbilityIndex)` · `void Mode_ForceActivate(ModeID)` · `void Mode_ForceActivate(int combined)` | Ends the playing mode and plays this one, skipping cooldown/"still playing" checks — but still returns false when the mode is disabled, or when a **higher Priority** mode is playing and this Mode has `Force Ignore Priority` off. `Mode_ForceActivate(ModeID)` and a combined value under 1000 play a random ability (`-99`), like `Mode_Activate(ModeID)` |
| `bool Mode_ForceActivate(int ModeID, int AbilityIndex, AbilityStatus status, float time = 0)` / `(..., float time = 0, float power = 0)` | `power` goes to `ModePower` |
| `void Mode_Activate_By_Input(ModeID, bool)` | Simulates the mode's input. The animal must have that Mode (check `HasMode` first; there is no null check) |
| `void Mode_Stop()` / `Mode_Stop(bool ResetModeStatus)` | Stops the playing mode |
| `void Mode_Interrupt()` | Sets `ModeStatus = -2` (only while a mode is playing) |
| `void Mode_Interrupt_Forced()` | Sets `ModeStatus = 0`, clears `Mode` |
| `void Mode_Enable(ModeID)` / `(int)` / `(string names)` · `Mode_Disable(...)` · `Mode_Enable_All()` / `Mode_Disable_All()` | |
| `void Mode_Enable_Temporal(ModeID)` / `Mode_Disable_Temporal(ModeID)` (+ int) | Counted enable/disable for external systems; pair them |
| `bool Mode_Ability_Enable(int ModeID, int AbilityID, bool enable)` · `Mode_Ability_Enable(int combined)` / `Mode_Ability_Disable(int combined)` · `(string abilityName)` | |
| `void Mode_ActiveAbilityIndex(int Mode, int ActiveAbility)` | Changes the ability a mode plays by default (the animal must have that Mode; no null check) |
| `void Mode_SetPower(float)` | `ModePower` parameter |
| `void Mode_Pin(ModeID)` then `Mode_Pin_Input(bool)` / `Mode_Pin_Activate()` / `Mode_Pin_AbilityActivate(int)` / `Mode_Pin_Ability(int)` / `Mode_Pin_Status(int)` / `Mode_Pin_Time(float)` / `Mode_Pin_Enable(bool)` / `Mode_Pin_Enable_Invert(bool)` / `Mode_Pin_Ability_Enable(int AbilityIndex)` / `Mode_Pin_Ability_Disable(int AbilityIndex)` | Two-step form for UnityEvents |
| `Mode Mode_Get(ModeID)` / `Mode_Get(int)` · `bool HasMode(ModeID)` / `HasMode(int)` | |
| `Ability Mode_AbilitybyName(string)` / `Mode_AbilitybyIndexCombined(int)` | |
| `void SetModeStatus(int)` · `void SetModeTrigger()` · `void SetModeLayer(int)` · `void TryModeOn()` | Low level Animator writes |

Mode properties: `Mode ActiveMode` (get; setter internal), `bool IsPlayingMode`, `bool IsPreparingMode`, `int ActiveModeID`, `int ModeAbility` (`ModeID*1000+ability`), `int ModeStatus`, `float ModePower`, `float ModeTime`, `int ModeLayer`, `Mode LastMode`, `Mode Pin_Mode`, `bool ForcingMode`, `bool ModeNotAllowMovement`, `IntReference StartWithMode` (field), `List<Mode> modes` (field).

## Stances

| Signature | Notes |
|---|---|
| `void Stance_Set(StanceID)` / `Stance_Set(int)` / `Stance_Activate(StanceID)` | Same as `animal.Stance = id` |
| `void Stance_Toggle(StanceID)` | Toggle between that stance and the default |
| `void Stance_Reset()` / `Stance_Reset_To_Default()` | Back to `DefaultStanceID` |
| `void Stance_SetDefault(StanceID)` · `Stance_RestoreDefault()` / `Stance_ResetDefaultValue()` / `Stance_RestoreDefaultValue()` | Change / restore the default stance |
| `void Stance_SetPersistent(StanceID)` · `Stance_Activate_Persistent(StanceID)` · `Stance_ResetPersistent(StanceID)` · `Stance_ResetPersistent()` · `Stance_Persistent(StanceID, bool)` · `Stance_PersistentOn(StanceID)` | Persistent stances survive state changes that would reset them |
| `void Stance_Enable(StanceID)` / `Stance_Disable(StanceID)` / `Stance_Enable(StanceID, bool)` · `Stance_Enable_Temporal` / `Stance_Disable_Temporal` | |
| `Stance Stance_Get(StanceID)` · `bool Stance_TryGet(StanceID, out Stance)` | |
| `void Stance_SetLast(int)` | Writes `LastStance` |
| `Stance_EnterEvent_AddListener(StanceID, UnityAction)` / `RemoveListener` · `Stance_ExitEvent_AddListener` / `RemoveListener` | |

Stance properties: `StanceID Stance` (get/set), `StanceID DefaultStanceID`, `Stance ActiveStance`, `Stance LastActiveStance`, `int LastStanceID`, `bool HasStances`, `List<Stance> Stances` (field).

## Speeds and sprint

| Signature | Notes |
|---|---|
| `void SpeedUp()` / `SpeedDown()` | ±1 on the current set, clamped to `TopIndex` |
| `void Speed_CurrentIndex_Set(int)` / `(IntVar)` | Index is **1-based** (1 = first speed) |
| `void SpeedSet_Set_Active(string SpeedSetName, int activeIndex)` / `(string SpeedSetName, string activeSpeed)` | Sets the index of a named set (and applies it if it is the current set). `int` overload: an unknown set name changes the **current** set's index instead. `string` overload: both names are case-insensitive, only the MAnimal `speedSets` list is searched (not State-owned sets); unknown set logs `There's no Speed Set called : <name>`, unknown speed name does nothing |
| `void Speed_Lock(bool)` / `Speed_Lock(string SpeedSetName, bool lockSpeed)` / `(string, bool, int LockIndex)` · `SpeedSet_Lock(string)` / `SpeedSet_Unlock(string)` | Locked sets use `LockIndex` (1-based, clamped to the set; `0` keeps the index set in the inspector) |
| `void Speed_SetTopIndex(int)` / `(string SpeedSetName, int topIndex)` | Max reachable with SpeedUp |
| `void Speed_Update_Current()` | Re-applies the current index |
| `MSpeedSet SpeedSet_Get(string name)` · `MSpeed Speed_GetModifier(string name, int index)` | Also searches sets owned by States. `index` is 1-based; returns `MSpeed.Default` when the set or index does not exist |
| `void SetCustomSpeed(MSpeed customSpeed, bool keepInertiaSpeed = false)` | Temporary speed (used by Fall/Jump) |
| `void ResetSpeedSet()` | Uses the internal default set |
| `void SetSprint(bool)` / `Sprint_Set(bool)` / `SprintUpdate()` | Sprint input |

Properties: `MSpeed CurrentSpeedModifier`, `int CurrentSpeedIndex` (setters internal), `MSpeedSet CurrentSpeedSet`, `bool CurrentSpeedSetIsLocked`, `bool CustomSpeed`, `bool Sprint` (get/set), `bool UseSprint` / `CanSprint`, `List<MSpeedSet> speedSets` (field), `MSpeed SprintSpeed`.

## Movement and input

| Signature | Notes |
|---|---|
| `void SetInputAxis(Vector3 inputAxis)` / `(Vector2)` / `SetInputAxisXY(Vector2)` / `SetInputAxisYZ(Vector2)` | Raw input (x = horizontal, y = up/down, z = forward). Camera-relative when `UseCameraInput` |
| `void SetUpDownAxis(float)` | Extra up/down (mobile fly/swim buttons) |
| `void Move(Vector3 direction)` / `Move(Vector2)` | World direction (AI style) |
| `void MoveWorld(Vector3)` / `MoveWorld(Vector2)` | World-axis input without camera |
| `void MoveFromDirection(Vector3)` · `void SetMovementAxis(Vector3)` | Low level |
| `void RotateAtDirection(Vector3 direction)` | Turn in place towards a direction |
| `void StopMoving()` / `Stop()` · `void Reset_Movement()` | Clear input / clear every movement value |
| `void Strafe_Toggle()` · `bool Strafe { get; set; }` · `bool CanStrafe { get; set; }` | |
| `void Always_Forward(bool)` · `bool AlwaysForward { get; set; }` | Infinite runner |
| `void UseCameraBasedInput()` · `void ResetCameraInput()` · `bool UseCameraInput { get; set; }` · `bool UseCameraUp { get; set; }` | |
| `void Lock(bool)` | `LockInput` + `LockMovement` |
| `bool LockInput`, `bool LockMovement`, `bool LockForwardMovement`, `bool LockHorizontalMovement`, `bool LockUpDownMovement` | get/set |
| `bool Sleep { get; set; }` | Internal "disable"; implies both locks |
| `void SetTimeline(bool isOnTimeline)` · `bool InTimeline { get; set; }` · `bool kinematicTimeline` (field) | Cutscene mode: `Sleep` + `InTimeline` + `Mode_Stop()`. The Rigidbody becomes kinematic only when `Kinematic Timeline` (Advanced ▸ Extras, default on) is set. Leaving restores the Rigidbody's original kinematic value, resets gravity, re-checks the States and clears every State/Mode/Stance input value |
| `void AddInertia(ref Vector3 Inertia, float speed = 1f)` | Adds decaying inertia to `AdditivePosition` |
| `void ResetInertiaSpeed()` / `ResetInertiaSpeed(Vector3)` | |
| `void SetAnimatorSpeed(float)` · `FloatReference AnimatorSpeed` · `float TimeMultiplier { get; set; }` | Global / local slow-mo |
| `void ResetExtraMovement()` | Clears `ExtraAdditiveLinearVelocity` and `ExtraDeltaRotation`. MAnimal calls it after every `OnAnimatorMove`, so those two are per-cycle values: write them again each cycle |
| `float DeltaTime { get; }` | Delta of the current Animator update (fixed or frame) |

Read-only-ish movement data: `Vector3 MovementAxis`, `MovementAxisRaw`, `RawInputAxis`, `MovementAxisSmoothed` (fields), `float VerticalSmooth`, `HorizontalSmooth`, `UpDownSmooth`, `float DeltaAngle`, `bool MovementDetected`, `Vector3 Move_Direction` (field), `Vector3 AdditivePosition { get; set; }`, `Quaternion AdditiveRotation { get; set; }`, `Vector3 DeltaPos`, `Vector3 Inertia`, `Vector3 TargetSpeed`, `Vector3 InertiaPositionSpeed`, `float HorizontalSpeed`, `Vector3 HorizontalVelocity`, `Vector3 DesiredRBVelocity`, `Vector3 Position { get; set; }`, `Quaternion Rotation { get; set; }`, `Vector3 Up/Right/Forward`, `Vector3 Center`, `float Height`, `float ScaleFactor`, `bool FreeMovement`, `bool RootMotion { get; set; }`, `bool RootMotionRotation { get; set; }`, `bool UseAdditivePos { get; set; }`, `bool UseAdditiveRot`, `bool UseCustomRotation { get; set; }`, `bool DisablePosition { get; set; }`, `bool DisableRotation { get; set; }`, `float AdditiveRotationMultiplier { get; set; }`, `Vector3 ExtraAdditiveLinearVelocity { get; set; }`, `Quaternion ExtraDeltaRotation { get; set; }`.

## Gravity, ground, forces, teleport

| Signature | Notes |
|---|---|
| `void Teleport(Vector3)` · `Teleport(Transform)` · `TeleportRot(Transform)` | Fires `OnPreTeleport`/`OnTeleport`; ignored for 5 frames after a teleport; the Transform overloads are ignored while `Sleep`. Leaves any platform, calls `Physics.SyncTransforms()` when Auto Sync Transforms is off, and when the animal is in the air clears the fall: the Fall state's counted distance (no fall damage carried to the new place), and with `UseGravity` the stored gravity and vertical momentum |
| `void Force_Add(Vector3 Direction, float Force, float Acceleration, bool ResetGravity, bool ForceAirControl = true, float LimitForce = 0)` | External push (wind, jump pads) |
| `void Force_Remove(float Acceleration = 0)` | 0 = instant |
| `void Gravity_DirectionFromGround(bool)` / `GroundChangesGravity(bool)` | Gravity follows the ground normal (walk on walls) |
| `void Gravity_ResetDirection()` · `Gravity_ResetPower()` · `ResetGravityValues()` · `AlignToGravity()` | |
| `Vector3 Gravity { get; set; }` · `float GravityPower { get; set; }` · `Vector3 UpVector` · `bool UseGravity { get; set; }` · `float GravityMultiplier` · `float ClampGravitySpeed` | |
| `bool CheckIfGrounded()` / `CheckIfGrounded_Height()` | Force a ground test |
| `bool Grounded { get; set; }` · `bool DeepSlope` · `float TerrainSlope` · `float SlopeNormalized` · `Vector3 SlopeNormal` · `Vector3 SurfaceNormal` · `bool MainRay` / `FrontRay` | |
| `void AlignRotation(bool align, float time, float smoothness)` / `(Vector3 alignNormal, float time, float Smoothness)` / `(Vector3 from, Vector3 to, float time, float Smoothness)` / `(Vector3 from, Vector3 to)` · `void AlignPosition()` | The 2-argument form snaps instantly (no smoothing) |
| `void UpInertia_Store()` / `UpInertia_Apply()` / `UpInertia_Clear()` | Used by jump/fall |
| `void SetPlatform(Transform)` · `Reset_Platform()` · `PlatformMovement()` | Moving platforms |
| `void UsePivotChest(bool)` · `DisablePivotChest()` · `ResetPivotChest()` · `SetPivots()` · `CalculateCenter(bool updateHeight = false)` | Pivots |
| `bool GlobalOrientToGround { get; set; }` · `bool UseOrientToGround { get; set; }` | |

## Animator helpers

| Signature | Notes |
|---|---|
| `void TryAnimParameter(int Hash, float/int/bool value)` · `TryAnimParameter(int Hash)` | Skips when `Hash == 0` (optional parameter missing) |
| `void SetAnimParameter(int hash, int/float/bool)` · `SetAnimParameter(int hash)` · `ResetAnimTrigger(int)` | Direct, no checks |
| `System.Action<int,bool> SetBoolParameter`, `SetFloatParameter`, `SetIntParameter`, `System.Action<int> SetTriggerParameter` | Delegates the controller writes through; an external system can add listeners to mirror parameters (network sync) |
| `void SetRandom(int value, int priority)` · `ResetRandomPriority(int)` · `int RandomID` · `bool Randomizer` | `Random` parameter |
| `void EnterTag(string tag)` | Animation event hook |
| `bool OnAnimatorBehaviourMessage(string message, object value)` | Messages from `StateMachineBehaviour`s; forwarded to states and to same-named methods |
| `AnimatorStateInfo AnimState` | Current (or next, while transitioning) base-layer state |

## Components, colliders, damage, misc

| Signature | Notes |
|---|---|
| `void ResetInputSource()` · `UpdateInputSource(bool connect)` · `IInputSource InputSource` (field) | Reconnect State/Mode/Stance inputs after swapping the input component. `ResetInputSource()` = `UpdateInputSource(true)`; connecting always disconnects first, so calling it twice never duplicates the listeners. `false` only disconnects |
| `void EnableColliders(bool)` · `MainCollider_Enable(bool)` · `Reset_MainCollider()` · `Restore_MainCollider()` | |
| `void FindMainCollider()` · `void FindInternalColliders()` | Editor helpers (context menu on the fields); internal colliders are **not** collected at runtime |
| `void ActivateDamager(int ID, int prof)` · `UpdateDamagerSet()` · `List<IMDamager> Attack_Triggers` | `-1` all on, `0` all off, `N` only the damagers with that Index. Enabling is ignored while `Sleep`/disabled; disabling always works. `Attack_Triggers` is cached (built once on the first reset): call `UpdateDamagerSet()` after adding or removing damagers at runtime |
| `void FindCamera()` · `void Reset_RigidBody()` | Called by `ResetController()`: re-find the main camera for camera-based input / re-apply the Rigidbody setup |
| `void DisableAnimal()` | Disables MAnimal and its input source |
| `void DisableSelf(float time)` | |
| `void ResetController()` | Full reset (called on enable / wake / respawn). Runs the On Exit event of the state it replaces |
| `void Zone_Activate()` · `IZone Zone` · `bool InZone` | Manually activate the zone the animal is in |
| `static List<MAnimal> Animals` | All enabled animals |
| `System.Action<MAnimal> PreInput`, `PreStateMovement`, `PostStateMovement` | Per-frame hooks (see pipeline) |
| `System.Action<int> OnState`, `OnStance`, `StateCycle` · `System.Action<int,int> ModeStart`, `ModeEnd` | C# (non-UnityEvent) mirrors of the events |

## Internal / not for customer code

`ActiveState`/`ActiveMode`/`CurrentSpeedIndex`/`CurrentSpeedModifier`/`CurrentSpeedSet` setters, `Teleport_Internal`, `Force_Reset`, `Gravity_ResetValues`, `ResetUPVector`, `InputAxisUpdate`, `AlignPosition(float)`, `SetModeParameters`, the `hash_*` fields and `states_Dict`/`modes_Dict`/`stances_Dict` are `internal` — usable only from scripts inside the `MalbersAnimations` asmdef (under `Assets/Malbers Animations/Common/Scripts/`).
