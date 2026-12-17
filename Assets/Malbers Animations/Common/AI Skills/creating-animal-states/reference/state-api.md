# State API Cheat Sheet

Everything below is declared on `MalbersAnimations.Controller.State` (file `Assets/Malbers Animations/Common/Scripts/Animal Controller/States/State.cs`) unless prefixed `animal.` (an `MAnimal` member). `internal` members are usable only from scripts inside the `MalbersAnimations` assembly (`Common/Scripts/MalbersAnimations.asmdef`); `protected` ones only from subclasses.

## Identity

```csharp
namespace MalbersAnimations.Controller
{
    [AddTypeMenu("Custom/Dash")]                      // optional: path in MAnimal ▸ States ▸ +  (class name otherwise)
    public class Dash : State
    {
        public override string StateIDName => "Dash"; // the only abstract member; == StateID asset name == Animator tag
        public override string StateName => "Dash";   // optional virtual, display name
    }
}
```

## Overridable hooks (all `public virtual` unless noted)

| Signature | Notes |
|---|---|
| `void AwakeState()` | Called from MAnimal Awake after cloning. Call `base.AwakeState()` — it hashes the tags, collects Speed Sets, finds `IAnimatorListener`s |
| `void InitializeState()` | Every MAnimal `OnEnable` (and after `State_Replace`). Cache other states / components |
| `void OnAnimalEnabled()` / `void OnAnimalDisabled()` | MAnimal enabled / disabled |
| `bool TryActivate()` | Default `InputValue && CanBeActivated` |
| `bool TryOverride { get; set; }` | Extra external veto; set to true at Awake |
| `void Activate()` / `void Activate(int StateStatus)` | Call base. The int overload writes `StateEnterStatus` first (`-1` keeps the stored value) |
| `void ForceActivate()` / `void ForceActivate(int enterStatus)` | Used by `State_Force`; call base. Runs the same sequence as `Activate()` (previous state becomes `LastState`, exit/enter events, Speed Set, the state is Pending until its animation starts) but skips every activation check, the Queue and the "another state activated this frame" gate |
| `void EnterCoreAnimation()` | First frame of the animation tagged with the ID name |
| `void EnterTagAnimation()` | First entry of a `Tag Modifiers` animation (once per activation) |
| `void InputAxisUpdate()` | Default `animal.InputAxisUpdate()`; override to remap input |
| `Vector3 Speed_Direction()` | Direction the Speed Set pushes. Default `animal.Forward * |animal.VerticalSmooth|` |
| `void OnStatePreMove(float deltatime)` | Before target speed / rotator / additive speed |
| `void OnStateMove(float deltatime)` | Main per-frame update |
| `void TryExitState(float DeltaTime)` | Only while `CanExit && !IsPersistent` |
| `void AutoExitConditions()` | Default: `AllowExit()` when `ExitConditions` evaluate true |
| `void AllowStateExit()` | Hook run inside a successful `AllowExit()` |
| `void StatebyInput()` / `void StateExitByInput()` | Input paths. Climb overrides `StatebyInput` to raycast first |
| `void ExtraInputs(IInputSource InputSource, bool connect)` | Connect additional buttons (commented example inside `State.cs`) |
| `void ResetState()` | Base clears the runtime flags; override only with `base.ResetState()` |
| `void ResetStateValues()` | Your own fields |
| `void RestoreAnimalOnExit()` | Undo `animal.*` changes |
| `void PostExitState()` | Runs on the old state after the new one is active |
| `void NewActiveState(StateID newState)` | Every state hears every activation |
| `void SpeedModifierChanged(MSpeed speed, int SpeedIndex)` | |
| `void OnModeStart(Mode mode)` / `void OnModeEnd(Mode mode)` | Only while this is the active state |
| `void OnPlatformChanged(Transform newPlatform)` | Slide activates from here |
| `void OnAnimalEnterZone(IZone zone)` / `void OnAnimalExitZone(IZone zone)` | |
| `bool InputValue { get; set; }` / `bool ExitInputValue { get; set; }` | Glide overrides the `InputValue` setter to exit on release |
| `float GravityMultiplier { get; }` | Default 1 |
| `bool KeepForwardMovement { get; set; }` | Keep pushing forward without input (Slide, Glide, JumpBasic) |
| `void SetSpeedSets(MAnimal animal)` | Editor, once when added through `+`: add a default Speed Set |
| `void StateGizmos(MAnimal animal)` | Gizmos |
| `bool HasHandles { get; }` / `void StateHandles(MAnimal animal)` | Editor only (wrap the overrides in `#if UNITY_EDITOR`). Return true and draw Scene View handles for your gizmo values with the `MStateHandles` helpers (`States/MStateHandles.cs`); the inspector then shows an `Edit Handles` toggle (Edit Mode) and, when the asset is selected in the Project window, a `Preview Animal` field. Most built-in states implement it — copy from `Fall.cs` |
| `bool CustomStateInspector()` | Return true and draw your own IMGUI in the ID tab |
| `internal virtual void Reset()` | Editor defaults; call `base.Reset()` (assigns `ID` from `StateIDName`) |
| `internal virtual void SetSpeed()` | Picks the Speed Set for the current Stance |

## Calls you make

| Call | Effect |
|---|---|
| `bool AllowExit()` | Clears `IgnoreLowerStates` and `IsPersistent`, runs `AllowStateExit()`. Returns `CanExit`; does nothing when false |
| `void AllowExit(int nextState, int StateExitStatus = 0)` | Writes `StateExitStatus`, then (unless `AllowExitFromAnim`) `AllowExit()` and `animal.State_Activate(nextState)` when `nextState != -1` |
| `SetEnterStatus(int)` / `SetStatus(int)` | `StateEnterStatus` |
| `SetExitStatus(int)` | `StateExitStatus` |
| `SetFloat(float)` | `StateFloat` |
| `SetFloatSmooth(float value, float time)` | `MoveTowards` on `StateFloat`; does nothing while `StateFloat` is exactly 0 |
| `animal.State_SetFloat(float value, float smoothValue)` | Lerped `StateFloat` (`smoothValue * DeltaTime`) |
| `Debugging(string value, string color = "white")` | Logs when the state debug and `animal.debugStates` are on; `[Conditional("UNITY_EDITOR")]` |
| `DisableModes_Temp(bool disable, List<ModeID> modelist)` | Temporarily disable/enable Modes |
| `Enable(bool)` | Sets `Active`; disabling the active state calls `AllowExit()` |
| `SetPersistent(bool)` / `SetInput(bool)` | |
| `protected bool StateAnimationTags(int MainTag)` | True if the hash is the core tag or a Tag Modifier tag |

## Read-only flags and shortcuts

Public: `IsActiveState`, `IsPending`, `InCoreAnimation`, `InEnterAnimation`, `InExitAnimation`, `CanExit` (setter internal), `IsPersistent`, `IgnoreLowerStates`, `IsSleep`, `IsSleepFromState` / `IsSleepFromMode` / `IsSleepFromStance`, `OnQueue`, `OnActiveQueue`, `OnHoldByReset`, `OnEnterCoolDown`, `CanBeActivated`, `EnterStatus`, `StateProfile`, `MainTagHash`, `CurrentSpeed`, `CurrentSpeedPos`, `GizmoDebug`, `HasResetFrom`, `NoModes`, `UniqueID`.
Protected: `EnterTagHash`, `ExitTagHash`, `CurrentAnimTag`, `ActiveState`, `Anim`, `transform`, `Height`, `Gravity`, `GroundLayer`, `UpVector`, `Forward`, `Up`, `Right`, `DeltaPos`, `ScaleFactor`, `IgnoreTrigger` (`QueryTriggerInteraction.Ignore`).
Public shortcuts: `Position`, `Rotation`, `animal`.
Internal: `MovementRaw`, `MovementSmooth`, `MovementAxisMult` (multiplies the input axes while active; reset to 1,1,1 on activation), `CurrentEnterTime`, `CurrentExitTime`.

## Inspector fields

The state inspector has five tabs: **General | Tags | Limits | Speeds | <ID name>**. Labels are Unity's nicified field names except where noted.

| Tab | Label (field) | Default | Meaning |
|---|---|---|---|
| General | `ID` (+ debug icon = `m_debug`) | — | StateID; its name is the core Animator tag |
| General | `State Profile` (`m_StateProfile`) | 0 | Sent to the optional `StateProfile` Animator int (e.g. Fly as Ironman vs broom) |
| General | `Enter Input` (`Input`) | "" | Input name that activates the state; empty = automatic |
| General | `Exit Input` (`ExitInput`) | "" | Input name that allows exit |
| General | `Enter Input Value` / `Exit Input Value` | false | Current input values (BoolReference, can point to a BoolVar) |
| General | `Reset Input On Failed` | false | Clear the input when activation fails (toggle inputs) |
| General | `Override Capsule` + `New Capsule` | false | Resize the main capsule while active (`CC` button on the MAnimal copies the current capsule) |
| General | `Always Forward` | false | Force forward movement while active |
| General | `Reset Last State` | false | Set `LastState` to -1 when entering |
| General | `Allow Exit From Anim` | false | Only `AllowExitBehaviour` on the animation may allow exit; `AllowExit(next, status)` from code is ignored |
| General | `Can Transition To Itself` | false | Re-activation while active (double jump) |
| General | `Exit On Main` | true | `CanExit` only while the core-tagged animation plays |
| General | `Enter Cooldown` / `Exit Cooldown` | 0 | Seconds before re-entry / before exit is allowed |
| General | `Try Loop` | 1 | `TryActivate` runs every N frames (performance) |
| General | `Duration` | 0 | > 0: calls `AllowExit()` after N seconds |
| General | `Can Strafe` (+ `Strafe Animations`, `Movement Strafe`, `Idle Strafe`) | false | Strafing allowed in this state |
| General | `Remove Force On Enter` (+ `Force Damping`) | false | Remove external forces on entry |
| Tags | `Enter Tag` / `Exit Tag` | "" | Tags for entry/exit animations → `InEnterAnimation` / `InExitAnimation` |
| Tags | `Tag [<ID>]` (`General`) | — | `AnimalModifier` applied whenever the core tag is entered |
| Tags | `Use SendMsg` (`UseSendMessage`), `Children` (`IncludeChildren`) | false, true | How messages are delivered |
| Tags | `Messages [<ID>]` (`GeneralMessage`) | — | Messages sent on entering the core animation |
| Tags | `Tag Modifiers` | — | Per-tag `AnimationTag` + `modifier` + `tagMessages` |
| Limits | `Sleep From State` | — | While the active state is in the list, this state cannot activate |
| Limits | `Queue From` | — | Wants to activate while one of these is active → waits, activates when it exits |
| Limits | `Reset From` | — | After exiting, blocked until one of these states activates |
| Limits | `Sleep From Mode` | — | Cannot activate while one of these Modes plays |
| Limits | `No Modes` | false | No Mode can play while this state is active (Mode logs `state won't allow it`) |
| Limits | `Disable Modes` | — | Shown when `No Modes` is off. Modes matched by the list (Include/Exclude) are temporarily disabled while this state is active and re-enabled when it exits |
| Limits | `Sleep From Stance` | — | Cannot activate while one of these Stances is active |
| Limits | `Allowed Stances` | — | Empty = every Stance. Otherwise, while this state is active, changing to a Stance not matched by the list fails (Stance debug: `Failed. Active State [X] does not allow this Stance (Allowed Stances)`). The Default Stance is always allowed. The Stance's own `States` list is the other side of the same gate |
| Speeds | `Speed Sets` | empty | Own sets. Empty = every MAnimal Speed Set whose `states` list contains this ID |
| <ID name> | your subclass fields, then `Pause On Activate` | — | Drawn in declaration order; `[Header]`, `[Tooltip]`, `[Hide(nameof(x))]` work |

Every Limits list is an `IDListCheck<T>` with an Include/Exclude toggle: Exclude means "every ID except these". An empty list never matches.

Also serialized on the asset: `Priority` and `Active` (not drawn; overridden per character by the MAnimal list), and `EnterConditions` / `ExitConditions` (`Conditions2`, target = MAnimal). The conditions are not on the General–Speeds tabs; if they are not visible at the top of the ID tab either, select the state asset and switch the Inspector to Debug mode, or set them from an editor script via `SerializedObject`.

## `AnimalModifier` (General and Tag Modifiers)

`modify` is a `[Flag]` mask of `modifier`. A flag is applied only when its bit is set; `(modifier)(-1)` = all. Inspector labels in brackets.

| `modifier` bit | Field | Writes |
|---|---|---|
| `RootMotion` = 1 | `RootMotion` [RootMotion] | `animal.RootMotion` |
| `RootMotionRotation` = 8192 | `RootMotionRotation` [Root Motion Rot] | `animal.RootMotionRotation` |
| `Sprint` = 2 | `Sprint` | `animal.UseSprintState` |
| `Gravity` = 4 | `Gravity` | `animal.UseGravity` |
| `Grounded` = 8 | `Grounded` | `animal.Grounded` (align/snap to ground) |
| `OrientToGround` = 16 | `OrientToGround` [Orient Ground] | `animal.UseOrientToGround` (disabled in the drawer when Custom Rot is on or Grounded off) |
| `CustomRotation` = 32 | `CustomRotation` [Custom Rot] | `animal.UseCustomRotation` (the state aligns the body itself: Climb, Swim) |
| `IgnoreLowerStates` = 64 | `IgnoreLowerStates` | `ActiveState.IgnoreLowerStates` |
| `Persistent` = 128 | `Persistent` | `ActiveState.IsPersistent` |
| `LockMovement` = 256 | `LockMovement` [Lock Move] | `animal.LockMovement` |
| `LockInput` = 512 | `LockInput` [Lock Input] | `animal.LockInput` |
| `AdditiveRotationSpeed` = 1024 | `AdditiveRotation` [+ Rot Speed] | `animal.UseAdditiveRot` |
| `AdditivePositionSpeed` = 2048 | `AdditivePosition` [+ Pos Speed] | `animal.UseAdditivePos` |
| `FreeMovement` = 4096 | `FreeMovement` [Free Move] | `animal.FreeMovement` (pitch + rotator: Fly, UnderWater, Glide) |

Presets taken from the built-in `Reset()` methods:

- Grounded (Idle/Locomotion): RootMotion, RootMotionRotation, Grounded, OrientToGround, +Pos, +Rot on; Gravity, CustomRot, FreeMove off; Sprint off on Idle, on on Locomotion (Locomotion also uses Enter Tag `StartLocomotion`).
- Falling (Fall): RootMotion off, Gravity on, Grounded off, OrientToGround off, +Pos, +Rot on.
- Free movement (Fly/UnderWater/Glide): FreeMovement, IgnoreLowerStates, Sprint, +Pos, +Rot on; Gravity off.
- Wall/surface (Climb/Ladder/Slide/RailGrind): CustomRotation on, Gravity off, IgnoreLowerStates on (Climb, Slide, RailGrind).
- Death: Persistent, LockInput, LockMovement on, plus `No Modes`.

## `animal.*` members states commonly use

Public unless marked (int) = internal.

- Movement: `AdditivePosition`, `AdditiveRotation`, `MovementAxisRaw`, `MovementAxisSmoothed`, `RawInputAxis`, `VerticalSmooth`, `HorizontalSmooth`, `UpDownSmooth`, `MovementDetected`, `Sprint`, `HorizontalVelocity`, `HorizontalSpeed`, `DeltaPos`, `DeltaTime`, `InertiaPositionSpeed`, `AddInertia(ref Vector3, float speed = 1f)`, `MoveFromDirection(Vector3)`, `Force_Remove(float Acceleration = 0)`, `Force_Reset()` (int), `ExternalForce`, `StopMoving()`, `SetCustomSpeed(MSpeed, bool keepInertiaSpeed = false)`, `Speed_Lock(bool)`, `SpeedSet_Get(string)`, `speedSets`.
- Ground: `Grounded`, `UseGravity`, `MainRay`, `FrontRay`, `Main_Pivot_Point`, `Pivot_Multiplier`, `RayCastRadius`, `hit_Chest` / `hit_Hip` (int), `SlopeNormal`, `SlopeDirection`, `SlopeDirectionAngle`, `TerrainSlope`, `platform`, `InGroundChanger`, `GroundChanger` (`GroundSpeedChanger`), `CheckIfGrounded()`, `AlignRayCasting()` (int), `AlignPosition()`, `AlignRotation(...)`, `ResetUPVector()` (int), `Gravity_ResetValues()` (int).
- Rotation/free movement: `FreeMovement`, `PitchDirection`, `PitchAngle`, `FreeMovementRotator(float Ylimit, float bank)`, `CalculateBank(float)` (int), `CalculateRotator()` (int), `UseCustomRotation`, `UseOrientToGround`, `LockUpDownMovement`.
- Input/camera: `UseCameraInput`, `ResetCameraInput()`, `MainCamera`, `LockInput`, `LockMovement`, `InputSource`, `Strafe`.
- States/modes: `State_Get<T>()`, `State_Get(int)`, `State_Get(StateID)`, `HasState(...)`, `State_Activate(...)`, `State_Force(...)`, `State_Allow_Exit(int next, int exitStatus)`, `State_Replace(State)`, `State_Enable/State_Disable(...)`, `LastState`, `ActiveState`, `ActiveStateID`, `Mode_Interrupt()`, `Mode_Stop()`, `IsPlayingMode`, `Stance`.
- Animator: `Anim`, `AnimStateTag`, `StateTime`, `InTransition`, `TryAnimParameter(hash, value)`, `SetIntParameter`, `this.Delay_Action(...)` (MTools extension).
- Misc: `Height`, `ScaleFactor`, `GroundLayer`, `RB`, `MainCollider_Enable(bool)`, `colliders`, `DisableSelf(float)`, `debugStates` / `debugGizmos` (int).

## Built-in StateIDs

`Assets/Malbers Animations/Common/Scriptable Assets/IDs/StatesID/`: Idle 0, Locomotion 1, Jump 2, Fall 3, Swim 4, UnderWater 5, Fly 6, Climb 7, LedgeGrab 8, Slide 9, Death 10, Glide 11, WallRun 12, Ragdoll 13, Ladder 14, WallRunVertical 15. Under `Assets/Malbers Animations/Animal Controller/0 - Addons/`: ZipLine 16 (`Zipline/`, class `Zipline`), RailGrind 17 (`Railgrind/`, class `RailGrind`).

`StateEnum` (`Common/Scripts/Core/Hash.cs`, namespace `MalbersAnimations`) has constants for 0–12 plus `WallRunVertical` (15). Use `StateEnum.Fall` etc. for those; read the asset's `ID` for anything else.

Create StateIDs in the Editor (`Assets ▸ Create ▸ Malbers Animations ▸ ID ▸ State`, or the `Get ID` context menu on an existing one) so the ID is unique. From an editor script: `ScriptableObject.CreateInstance<StateID>()`, `GetID()`, `AssetDatabase.CreateAsset(...)` — the same thing `Tools ▸ Malbers Animations ▸ Create ▸ Custom State` does.
