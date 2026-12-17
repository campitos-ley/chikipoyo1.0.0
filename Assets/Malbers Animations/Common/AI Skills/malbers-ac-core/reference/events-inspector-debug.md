# MAnimal Events, Inspector and Debug Tools

## UnityEvents (inspector: second toolbar ▸ Events)

Event types: `BoolEvent : UnityEvent<bool>`, `IntEvent : UnityEvent<int>`, `Int2Event : UnityEvent<int,int>`, `Vector3Event : UnityEvent<Vector3>` (namespace `MalbersAnimations.Events`), `SpeedModifierEvent : UnityEvent<MSpeed>` (namespace `MalbersAnimations.Controller`).

| Events sub-tab | Field | Type | Fires when |
|---|---|---|---|
| Movement | `OnSprintEnabled` ("On Sprint") | BoolEvent | Real sprint turns on/off |
| Movement | `OnMovementDetected` | BoolEvent | Movement input starts/stops |
| Movement | `OnFreeMovement` | BoolEvent | Free movement (fly/underwater) on/off |
| Movement | `OnGrounded` | BoolEvent | `Grounded` changes |
| Movement | `OnStrafe` (shown only if Can Strafe) | BoolEvent | Strafe changes |
| Movement | `OnPreTeleport` / `OnTeleport` | Vector3Event | Before / after `Teleport(Vector3)` |
| Movement | `OnGroundChangesGravity` | BoolEvent | `Gravity_DirectionFromGround` |
| State | `OnStateChange` | IntEvent (StateID int) | The new state **entered its core animation** (no longer pending) |
| State | `OnStateProfile` | IntEvent | Active state's profile changes |
| State | `OnEnterExitStates` | `List<EnterExitIDEvent<StateID>>` (`ID`, `OnEnter`, `OnExit`) | Per-state enter/exit. `OnEnter` fires on activation, `OnExit` when the state is left (and on disable) |
| Stance | `OnStanceChange` | IntEvent | New stance set |
| Stance | `OnEnterExitStances` | `List<EnterExitIDEvent<StanceID>>` | Per-stance enter/exit |
| Modes | `OnModeStart` / `OnModeEnd` | Int2Event (modeID, abilityIndex) | Mode starts / ends |
| Modes | per mode: `On [Mode] Enter`, `On [Mode] Exit`, `On [Mode] Active Ability Index changed` | fields on each `Mode` | |
| Speeds | `OnEnterExitSpeeds` | `List<OnEnterExitSpeed>` (`SpeedSet` name, `SpeedIndex`, `OnEnter`, `OnExit`) | Entering/leaving a given speed of a set (case-sensitive set name) |
| Speeds | `OnSpeedChange` | SpeedModifierEvent | Current `MSpeed` changes |
| Extras | `OnMovementLocked` / `OnInputLocked` | BoolEvent | `LockMovement` / `LockInput` set |
| Extras | `OnAnimationChange` | IntEvent | Base-layer Animation Tag changes; sends the new tag hash (`Animator.StringToHash(tag)`, `-1` when the tag is reset) |

Not in the Events tab: `OnStateActivate` (IntEvent) fires the moment a state is **activated** (before its animation, while pending). C# delegates (no inspector, no allocation): `System.Action<int> OnState`, `OnStance`, `StateCycle` (base-layer animation looped); `System.Action<int,int> ModeStart`, `ModeEnd`; `System.Action<MAnimal> PreInput`, `PreStateMovement`, `PostStateMovement`.

Each State asset also has its own enter/exit events and each Stance has `events.OnEnter/OnExit` (reached through `Stance_EnterEvent_AddListener`, which creates the On Enter/Exit row when the MAnimal has none).

**Event rules**
- `OnStateActivate` → pending; `OnStateChange` → the animation actually started. Use `OnStateChange` for anything visual.
- `OnModeStart`/`OnModeEnd`/`ModeStart`/`ModeEnd` run inside the `ActiveMode` setter — do not start or force another Mode synchronously from them; defer one frame (`this.Delay_Action(() => ...)`).
- Persistent (inspector) calls are Runtime Only: they do nothing when invoked from edit-time code.
- On AI prefabs, do not wire MAnimal events to global `MEvent`s (camera, crosshair, HUD) — every AI would drive the player's UI.
- UnityEvent persistent calls cannot pass an `object` parameter; expose `int`/`float`/`bool`/`string` or ID-asset overloads (MAnimal already does: `Mode_Pin(ModeID)` + `Mode_Pin_Input(bool)`, `State_Pin(StateID)` + `State_Pin_ByInput(bool)`).

## Inspector layout (`MAnimalEditor`)

Two toolbars; selecting a tab in one hides the other's content. The header shows the version and, in Play Mode, `[[SLEEP]]`, `[[IN TIMELINE]]` or `[[LOCKED]]`. The eye icon ("Hide Animal Inspector on PlayMode...") hides the inspector while playing for performance.

| Toolbar 1 | Contents |
|---|---|
| **General** | Pivots list (+ `Height` with `C` "Calculate Height and Animal Center", `Pivot Multiplier`); **Colliders** (`Main Collider`, `Internal Colliders` — right-click field ▸ `Find Internal Colliders`); **Movement** (`Camera Input`, `Always Forward`, `Use Camera Up`, `Smooth Vertical`, `Can Sprint`, `Turn Multiplier`, `In Place Damp`, `Turn Limit`, `Global Root Motion`, `Animator Speed`, `Time Multiplier`); **Ground** (`Ground Layer`, `Orient To Ground`, `Debris Tag`, `Slope Limit`, `Slide Threshold`, `Slide Amount`, `Slide Damp`, Ground Alignment: `Align Pos Lerp`, `Align Pos Delta`, `Align Rot Lerp`, `Align Rot Delta`, `RayCast Radius`, `Use SphereCast`, `Align Cycle`); **Gravity** (`Direction`, `Force`, `Start Gravity Cycle`, `Clamp Gravity Speed`, `Ground Changes Gravity`); **Strafing** (`Can Strafe`, `Strafe`, `Normalize`, `Lerp`) |
| **States** | `Override Start State`, `Clone States` toggle, States list (order = priority, `Priority` column, `[Active]`/`[Pending]`, `Test` button, `+` menu listing every `State` subclass found in **any** assembly, grouped by `[AddTypeMenu]`), selected state's inspector. Selecting a State that has Scene handles draws them in the Scene view on this animal; opened directly as an asset, such a State shows an ` Edit Handles` toggle and a `Preview Animal` field |
| **Modes** | `Start with Mode` (Mode*1000+Ability, e.g. 4002), Modes list (`Active`, `Mode`, `ID`, `Pri`, `Test`), per mode `Ignore Lower`, `Allow Rotation`, `Allow Movement`, Abilities, `Interrupt`/`Stop` buttons in Play Mode |
| **Stances** | Stances list (`Test` button), `Default Stance`, `Current Stance`, per-stance capsule override |

| Toolbar 2 | Contents |
|---|---|
| **Advanced** | **References** (`Animator`, `RigidBody`, `Use Main Camera Direction`, `Main Camera`, `Aimer`, `Default Platform`); **Free Movement** (`Rotator`, `RootBone`); **Lock Inputs** (`Sleep`, `Lock Input`, `Lock Movement`, `Lock Forward`, `Lock Horizontal`, `Lock UpDown`); **Extras** (`Type`, `Kinematic Timeline`, `Animal Material`); **Required / Optional Animator Parameters** |
| **Speeds** | Speed Sets list and their `MSpeed` entries; Play Mode shows current set, `Locked Speed`, `Using Custom Speed` |
| **Events** | Sub-tabs Movement / State / Stance / Modes / Speeds / Extras (table above) |
| **Debug** | Buttons ` States`, ` Modes`, ` Stances`, ` Gizmos`, ` Pivots`; `Show On GUI Data`; in Play Mode `Freeze` / `Unfreeze`; runtime pages Data / State / Ground / Speeds and Input / Mode / Forces / Movement |

Context menus on the component: `Create Default Stance`, `Create Event Listeners` (adds an `MEventListener` wired to the demo MEvents `Set Movement Mobile`, `Set Attack1`, `Set Attack2`, `Set Action`, `Set Damage`, `Set Action Status`, `Set Sprint`, `Timeline`, `Set Jump`, `Set Fly`), `Events/Damage Event`, `Set Pivots`. Right-click `Main Collider` ▸ `Find Main Collider`.

## Debug tools

| Tool | How | What you get |
|---|---|---|
| States debug | Debug ▸ ` States` (also the small icon in the States tab) | Activation failures from every state (`Failed <b>[X]</b> ...`, `Pending <b>[X]</b> Override...`), strafe changes; states whose own debug toggle is on also log `Activated`, `Entering Core Animation`, `Entering Tag Animation`, `[Allow Exit] ...` |
| Modes debug | ` Modes` | `[PREPARED]`, `[ANIM-ENTER]`, `[INTERRUPTED]`, `Failed to play...`, `Mode Stopped. [Ability] and [Mode] Set to Null`, `Preparing Mode [...] timed out...` |
| Stances debug | ` Stances` | `[Name] → Set: [Stance - <name> - <id>]`, `... Fail to Activate. [NOT Found]` |
| Gizmos | ` Gizmos` (inspector must be expanded) | Red dot = Center; pivots + ray length; in Play Mode green arrow = target speed, orange = inertia, yellow = move direction/slope push, cyan = external force; selected state's `StateGizmos` |
| On-screen data | ` Debug` tab + `Show On GUI Data`, animal selected | IMGUI overlay: `[Vert,Horiz,UpDown]`, Delta Angle, Pitch/Bank, State + Last, Status [Enter,Exit], Mode, Stance, Movement, Free Move, Sprint, Gravity, Grounded, Additive Pos/Rot, Speed Modifier, Horizontal Speed |
| Freeze a frame | Debug tab ▸ `Freeze` / `Unfreeze` (Play Mode; also a small panel at the bottom right of the Scene view while the Debug tab is open) | Sets `Time Multiplier` to 0 so the Animator, root motion and gravity stop on that frame (pose IK, inspect values); `Unfreeze` restores the previous value. Everything is restored when Play Mode ends |
| Profiler | Unity Profiler ▸ CPU | Markers `MAnimal.OnAnimalMove`, `MAnimal.StateMove`, `MAnimal.Ground`, `MAnimal.TryStates`, `MAnimal.Movement` show where the per-animal cost goes |
| Many animals | `Tools ▸ Malbers Animations ▸ Performance Optimizer` | Scans the selection or the project prefabs for per-character costs and fixes them (see `menu-items.md`) |
| Additive position log | Right-click the `Camera Input` field ▸ `--Debug AdditivePos--` | Logs `Additive Pos` and position changes every frame |
| Define symbol | `Tools ▸ Malbers Animations ▸ Debug Gizmos [On]/[Off]` | Adds/removes `MALBERS_DEBUG` for the current build target |

Warnings MAnimal prints on Awake that point at setup problems: `The Rigidbody is not on the same GameObject as the MAnimal component...`, `The Main Collider is not on the same GameObject as the MAnimal component...`, `[<name>] has [ClonesStates] disabled...`, `State [<name>] has priority [0]. Please set a proper priority value`, `There's no Avatar on the Animator`, `This character can strafe but there's no Aim component. Please add the Aim component`, `Make sure the Root Bone is Set on the Advanced Tab -> Misc -> RootBone...` (when a Rotator is used). On enable: `The Animal must have at least one State added` / `...at least one Stance added` (errors), and `Rigidbody Interpolation was set to [None]. Interpolation causes jitter when the Animator Update Mode is [Normal]...` (warning; the Rigidbody is changed for you — set the Animator `Update Mode` to Fixed if you want interpolation).
