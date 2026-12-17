# Components, MAnimal setup fields, layers, camera, input, mobile

Paths are relative to `Assets/Malbers Animations/`. Code lives in `Common/Scripts/Animal Controller/` (`MAnimal.cs`, `MAnimalVariables.cs`, `MAnimalLogic.cs`, `MAnimalCallBacks.cs`) unless noted.

## 1. Root components

| Component | Required settings | What MAnimal does with it |
|---|---|---|
| `MAnimal` (`[DefaultExecutionOrder(-10)]`) | On the root | `Reset()` (adding the component): all children → layer 20, tag `Animal`, adds RB/Animator if missing, Animator `updateMode = Fixed` + `animatePhysics`, `AnimalMaterial = Flesh` (`Common/Physic Materials/Flesh.physicMaterial`), `Ground` Speed Set, `Default` Stance, pivots Hip/Chest/Water. No States. |
| `Animator` | Same GameObject; **Avatar** (Humanoid for human controllers); controller; **Apply Root Motion** on; Update Mode **Animate Physics** | Found with `FindComponent` (self → parents → children). `Awake`: `Anim.speed = AnimatorSpeed * TimeMultiplier`, initializes every `ModeBehaviour` |
| `Rigidbody` | Same GameObject, not kinematic | On enable `Reset_RigidBody()`: `useGravity = false`, `constraints = FreezeRotation`, `linearDamping = angularDamping = 0`, kinematic restored to its authored value. Interpolation forced to None when the Animator is not in Fixed/Animate Physics |
| `CapsuleCollider` (Main Collider) | Same GameObject, not trigger | States/Stances/Modes can override it (`Override Capsule`, `CC` / `C` buttons copy the main values) and restore it on exit |
| Internal colliders | Children, optional (limb/head hitboxes, ragdoll) | Only the ones listed in **Internal Colliders** are enabled/disabled by `EnableColliders()` and receive `Animal Material` |

Physics hints: the shipped human RB uses Mass 90, Collision Detection Continuous Dynamic. Keep the capsule bottom above the feet (shipped human: Center Y 1.25, Height 1.25 → bottom at 0.625) — pivots and ground alignment, not the capsule, carry the character over steps.

## 2. MAnimal fields used during setup (inspector labels)

### General tab
| Foldout | Field (label) | Serialized name | Default | Notes |
|---|---|---|---|---|
| Pivots | pivot list | `pivots` (`MPivots`: `name`, `position`) | Hip/Chest/Water from Reset | Only `Hip` and `Chest` (case-insensitive) are ground pivots. `Water` is used by Swim |
| Pivots | **Height** + **C** button | `height` | 1 | Tooltip: *Distance from Animal Hip to the ground. It is Recommended to use the Y value of the Hip Pivot*. **C** = `SetPivots()` + `CalculateCenter(true)`: Height = Hip Y (or Chest Y if no Hip) |
| Pivots | Pivot Multiplier | `m_pivotMultiplier` | 1.5 | Ray length = Multiplier × Height × Scale; also the max step-down height |
| Colliders | Main Collider | `MainCollider` | own capsule | Right-click ▸ *Find Main Collider* |
| Colliders | Internal Colliders | `colliders` | empty | Right-click ▸ *Find Internal Colliders* (collects all non-trigger child colliders and stamps Animal Material — review the list) |
| Movement | Camera Input | `useCameraInput` | var `Global Camera Input` | Move relative to camera |
| Movement | Global Root Motion | `GlobalRootMotion` | true | Off = no root motion anywhere |
| Movement | Animator Speed / Time Multiplier | `AnimatorSpeed`, `m_TimeMultiplier` | 1 / 1 | |
| Movement | Turn Multiplier, In Place Damp, Turn Limit | `TurnMultiplier`, `inPlaceDamp`, `TurnLimit` | var / 2 / 120 | Extra turn speed, in-place turn damping, slow down outside the angle |
| Ground | **Ground Layer** | `groundLayer` (`LayerReference`) | `Default` (bit 1) | Wolf Lite: Default + Ground. Must NOT include the character's own layer if its colliders can be hit |
| Ground | Orient To Ground | `m_OrientToGround` | true | Tooltip: *Disable This for Humanoids*. Setting `GlobalOrientToGround = false` from code also disables the Hip pivot |
| Ground | Debris Tag | `DebrisTag` | `Stair` | Tag steps/rocks with it for better terrain detection |
| Ground | Slope Limit, Slide Threshold, Slide Amount, Slide Damp | `SlopeLimit`, `slideThreshold`, `slideAmount`, `slideDamp` | 50 / 10 / 0.5 / 15 | |
| Ground ▸ Ground Alignment | Align Pos Lerp / Align Pos Delta / Align Rot Lerp / Align Rot Delta | `AlignPosLerp` 15, `AlignPosDelta` 2.5, `AlignRotLerp` 15, `AlignRotDelta` 2.5 | | Snap smoothing grounded / not grounded |
| Ground ▸ Ground Alignment | RayCast Radius, Use SphereCast, Align Cycle | `rayCastRadius` 0.05, `useSphereCastAlign` false, `AlignCycle` 1 | | SphereCast is more robust on ledges/grates |
| Gravity | Direction, Force, Start Gravity Cycle, Clamp Gravity Speed, Ground Changes Gravity | `m_gravityDir`, `m_gravityPower` 9.8, `m_gravityTime` 10, `m_clampGravitySpeed` 20, `ground_Changes_Gravity` false | | |
| Strafing | Can Strafe | `m_CanStrafe` | | Enabling it adds an `Aim` component if missing; needs strafe animations |

### Advanced tab
| Foldout | Field | Notes |
|---|---|---|
| References | Animator, RigidBody, Use Main Camera Direction, Main Camera (`m_MainCamera`, human template uses the `Hooks/Camera Main` TransformVar), Aimer, Default Platform | |
| Free Movement | **Rotator**, **RootBone** | Rotator = child that pitches/banks the body for fly/swim. RootBone = avatar root; Create Human fills it. At runtime the RootBone is re-parented under the Rotator (an `Offset` object is inserted when their positions differ) |
| Lock Inputs | Sleep, Lock Input, Lock Movement, Lock Forward/Horizontal/UpDown | |
| Extras | Type (`animalType`, *Value set on the Animator for Additive Pose Fixing*), Kinematic Timeline, Animal Material | Type feeds the `Type` parameter used by additive correction layers (Wolf's `Additive` layer) |
| Required / Optional Animator Parameters | parameter names + `*` (check/add required) and `+` per row | Names are configurable; see `animator-and-import.md` |

### States / Stances / Speeds tabs
- States list = priority order (top wins), bottom row = start state; **Override Start State** (`OverrideStartState`, a StateID) starts on another State of the list (ignored when the animal does not have it); `Clone States` (*Creates instances of the States so they cannot be overwritten by other animals using the same scriptable objects*). The `+` menu lists every non-abstract `State` class found in the project (any assembly) that the animal does not have yet. While the States tab is open, the selected State draws its Scene view handles with this animal as preview (`creating-animal-states`).
- Speeds tab: `MSpeedSet` (`name`, `StartVerticalIndex`, `TopIndex`, `m_SprintIndex` 10, `m_LockIndex`, `m_LockSpeed`, `m_RootMotionPos` 1, `m_RootMotionRot` 1, `BackSpeedMult` 0.5, `PitchLerpOn/Off`, `BankLerp`, `UpDownMult`, `states`, `stances`, `Speeds`). Each `MSpeed` row: **Vertical Speed** (`Vertical`), **Position** (+ `A` animator lerp `lerpPosAnim`, `L` lerp `lerpPosition`), **Rotation** (`rotation`, `L` = `lerpRotAnim`), **Animator** (`animator`, `lerpAnimator`), **Strafe** (`strafeSpeed`, `lerpStrafe`). Details → `malbers-ac-modes`.

### Inspector warnings and the Debug tab
- Tabs: `General | States | Modes | Stances` and `Advanced | Speeds | Events | Debug`. In Play Mode the inspector is hidden until the eye icon is pressed (`The Inspector is hidden in Play Mode to improve performance...`).
- Yellow `⚠` rows above the tabs (re-checked on every inspector change): `There is a missing ID in the Mode List`, `...in the Stance List`, `There is a missing State in the State List`, `There is a missing ID in the State List`, `Collider [<name>] is on the same layer as the [Ground Layer]` (one row per child collider on a Ground layer — triggers and the main capsule included), `The <Default Stance> is missing`, `The <Current Stance> is missing`.
- Start-up warnings in the Console (`MAnimal.Awake`): `Clone States` off, a State with priority 0, two States or two Modes sharing an ID (`uses a duplicate ID`; only the first is used), `Can Strafe` without an `Aim` component.
- Debug tab toggles: ` States`, ` Modes`, ` Stances`, ` Gizmos`, ` Pivots`. In Play Mode it adds **Freeze** / **Unfreeze** (also drawn bottom-right in the Scene view while the Debug tab is open): Freeze sets the animal's Time Multiplier to 0 (Animator, root motion and gravity stop on that frame — useful to pose IK), Unfreeze restores the previous value; leaving Play Mode unfreezes everything.
- Pivot gizmos need the `MALBERS_DEBUG` define (`Tools ▸ Malbers Animations ▸ Debug Gizmos [On]`); the General tab shows a reminder under the Pivots while the define is off.

## 3. Layers and tags

`Common/Scripts/Editor/MalbersSettings.cs` (`[InitializeOnLoad]`) creates, only if the slot is empty: layers **Animal (20)**, **Enemy (23)**, **BodyPart (15)**, **Item (30)**; tags **Fly**, **Climb**, **WallRun**, **Stair**; and the legacy Input Manager axis `UpDown`. Console: `Setting up layers.  Layer [20] is now called [Animal]`, `Tag: <B>Fly</B> Added`. If the slot is already used by another name the layer is **not** created — check Project Settings ▸ Tags and Layers.

| Layer / tag | Used on | Why |
|---|---|---|
| Animal (20) | Root, Rotator, body colliders, most holster/equip nodes | Hit masks of attacks, AI vision, aligners target it |
| Ignore Raycast (2) | `Internal Components` and trigger nodes (attack triggers, interactor, IK goals, audio, effects) | Keeps triggers out of ground/camera/aim raycasts |
| Item (30) | Super Items | Item hit/pick-up masks (`malbers-ac-super-item`) |
| Enemy (23) | AI enemies (set by `Convert To AI Character`) | `malbers-ac-ai` |
| Ground (11 in demos), Default, Terrain | Floors | Add to **Ground Layer** |
| Unity tag `Animal` | Character root (`MAnimal.Reset()`) | Unity throws `Tag: Animal is not defined` if the tag is missing — add it |
| Unity tag `Stair` | Steps, debris | Debris Tag |
| Malbers Tag `Player` (`Common/Scriptable Assets/Tags/Player.asset`) on a `Tags` component (`Malbers/Utilities/Tools/Tags`) | Player variants | Respawner, check points, AI brains (`LookFor.MalbersTag`) find players with it |

Legacy migration: `Tools ▸ Malbers Animations ▸ Tools ▸ Add Player Tag to Players (Open Scenes)` / `(Selected)` and `Convert Obsolete Look Decisions to Malbers Tag [Player]`.

## 4. Input

- Component: `MInputLink` (menu `Input/MInput Link [New Input System]`, `Common/Input System/Scripts/MInputLink.cs`, asmdef `MalbersAnimations.InputSystem`, compiled only when the Input System is active — define constraint `ENABLE_INPUT_SYSTEM`). Fields: `playerInput` (required), `playerInputReference` (TransformReference, default var `Player Input` hook), `clearPlayerInput` (*If the Input is disabled, clear the Player Input Reference (Useful for Mounts like the Horse)*), `resetPlayerInputOnEnable` (**Reset Player Input On Enable**, default on), `InputActions` (default `Common/Input System/Assets/Malbers Inputs.inputactions`; the field is locked to the assigned Player Input's asset), **Connect Maps** popup (`ActiveActionMapIndex`), **Find Buttons** button, `m_MapButtons` (rows), `IgnoreOnPause`.
- **Reset Player Input On Enable**: on enable the link disables and re-enables its `PlayerInput`. That unpairs and re-pairs its devices and raises the `PlayerInputManager` Join/Leave events, so turn it off on characters that are handed an already running `PlayerInput` (Swap Character, local multiplayer).
- Each row (`MInputAction`) has, in its `[<name> Properties]` foldout: `Active`, `Reset On Disable`, `Ignore On Pause`, **Block Over UI** (`blockOverUI`, default on) and the row events. Block Over UI ignores a Mouse / Touch / Pen press that starts over an interactable UI element (uGUI click / pointer-down / drag handlers that are interactable, or any UI Toolkit panel); the whole press is swallowed, including the release after dragging off the element. Keyboard and gamepad are never blocked. `MInputAction.IsPointerOverInteractableUI(InputControl)` is the public static test.
- A row's action is resolved inside the link's own `PlayerInput.actions` (by action id), so each player only answers its own devices; a row whose action is not in that asset stays unconnected.
- `Malbers Inputs` map `Gameplay` actions: Move, Look, Sprint, Action1–4, Jump, Interact, Crouch, Ability1, SpeedUp, SpeedDown, UpDown, LockOn, LockNextTarget, Reload, Zoom, Holster1–3, Strafe, Join, Pause, Return, Inventory.
- Lookup order for the PlayerInput on enable: own hierarchy (self → parents → children) → `playerInputReference` → a child `MInputLink` that has one. Failure: `[<name>]. Player Input not found. MInputLink component disabled. Make Sure you add a Player Input to the scene.`
- Other warnings: `MInputLink has no Action Maps configured...Assign an [Input Actions] asset and press [Find Buttons]`, `[Connect Maps] is set to <None> or to a missing Action Map...`, `Player Input is Disabled or Disabled in Hierarchy...`, `Up Down Input is not type float...`.
- Adding `MInputLink` by hand runs its `Reset()`: sets the `Player Input` hook, maps and buttons (Connect Maps = first map). With a `PlayerInput` in the scene it links it and **keeps that component's Input Actions** (`Player Input Found on the Scene and assigned to the MInputLink. Using its Input Actions [<asset>]`); only when it has none it assigns `Malbers Inputs` (`...Input Actions set to [Malbers Inputs]`). With no `PlayerInput` it instantiates `Common/Prefabs/Game Logic/Player Input.prefab` (`Player Input Prefab added to the scene...`).
- Row names must match State/Mode/Stance `Input` strings (core skill). One physical button can drive several rows (Press/Up/Long Press) — see `malbers-ac-super-item` for the shared-button rules.
- Legacy Input Manager characters use `MalbersInput` (e.g. `Wolf Lite (Legacy Input).prefab`).

## 5. Camera

- Drop `Common/Cinemachine/Cameras CM3.prefab` (Cinemachine 3 rig; `Cameras CM2.prefab` is the older rig kept alongside it). It contains `CM Brain`, `CM Third Person Main (New Input)`, `CM Third Person Sprint`, `CM Third Person Aim` (×2), `CM Lock On Target`, a `ThirdPersonFollowTarget` (`Common/Cinemachine/Scripts/`) and an `MEventListener` for camera-state MEvents.
- `ThirdPersonFollowTarget` (menu `Malbers/Camera/Third Person Follow Target (Cinemachine)`): `Target` = TransformReference, default var **`Camera Target`** (`Common/Scriptable Assets/Hooks/Camera Target.asset`); look input = var `Look Camera Input`. **Match Target Animator** (`matchTargetAnimator`, default on): while this camera is the active one it sets the Cinemachine Brain Update Method from the Target's Animator (searched in the Target's parents, then children) — Update Mode Animate Physics → `FixedUpdate`, Normal / Unscaled Time → `LateUpdate`. It follows character swaps and runtime Update Mode changes; a Brain set to Manual Update is left alone. Turn it off to keep a Brain Update Method you set by hand. The character fills the hook with a `TransformHook` — in human players it is `CM Main Target` inside `Player Core`. For a custom animal: add an empty child at head/shoulder height with a `TransformHook` pointing to `Camera Target` (see `malbers-ac-events-scriptables` for TransformHook).
- Other camera pieces: `Set Camera States/` (`CM Main Target`, `CM Mount Camera Target`, `CM Mount Camera State`, `CM Set Strafe State`, `Sprint Settings`), `Third Person Cinemachine/CM Third Person Main (Mobile)`, `CM Point Click`, `Mobile JoyStick Area (CM).prefab`. Lock-on setup → `malbers-ac-ik-aim`.
- Split-screen: each player bundle needs its own camera + brain (`Local Human Player.prefab`).

## 6. Mobile (touch)

- UI: `Common/Prefabs/Mobile Input/Mobile UI Human.prefab` (buttons + joysticks), parts: `Mobile Canvas`, `Mobile JoyStick (Movement)`, `Mobile JoyStick Dynamic (Movement)`, `Mobile JoyStick (Camera)`, `Mobile JoyStick Area (Camera)`, `Mobile B Jump/Sprint/Attack/Attack 2/Action/Fly/Up/Down/Interact Zone`, `Pause Button`, `Settings Menu Mobile`.
- `MobileJoystick` (`Common/Scripts/Input/MobileJoystick.cs`, menu `Malbers/Input/Mobile Joystick`): `axisValue` (Vector2Reference), `pressed`, `Dynamic`, `invertX/Y`, `deathpoint`, `sensitivityX/Y`, events `OnAxisChange`, `OnJoystickDown/Up`, `OnJoystickPressed`.
- The mobile UI drives the character through **MEvents** instead of `MInputLink`. The mobile player variants (`Steve Player Mobile (Super Item)`, `Wolf Lite Mobile`) remove `MInputLink` and add `MEventListener` rows. On any MAnimal, component ⋮ menu ▸ **Create Event Listeners** adds an `MEventListener` with `Set Movement Mobile` → `SetInputAxis(Vector2)`, `UseCameraBasedInput()`, `SetUpDownAxis(float)` (log `<B>Set Movement Mobile</B> Added to the Event Listeners`) plus `Set Attack1` / `Set Attack2` / `Set Action` / `Set Damage` → Mode pin/ability/interrupt listeners, `Set Action Status` → `Mode_Pin_Status` / `Mode_Pin_Time` on Action, `Set Sprint` → `SetSprint(bool)`, `Timeline` → `SetTimeline(bool)`, `Set Jump` / `Set Fly` → `State_Pin` + `State_Pin_ByInput`. Rows whose MEvent is already listed are skipped. **Events/Damage Event** adds only `Set Damage`. The MEvent assets are in `Common/Assets/Events/Animal Controller/`.
- Demo scenes: `Animal Controller/1 - Demos/-- 01 Main Demos --/2 - Mobile Human.unity`, `2 - Mobile.unity`.

## 7. Runtime helpers

| Component | Menu | Use |
|---|---|---|
| `SwapCharacter` | `Malbers/Animal Controller/Swap Character` | `Characters` list (`MAnimal`, prefabs are instantiated), `Fall` StateID, `OnSwap` (GameObjectEvent). `Swap()` = next, `Swap(int)`. Copies position/rotation, active state (Jump or a missing state → `Fall`), movement, inertia and gravity to the next character, then deactivates the old one. Demo `10 - Swap Characters`. Point the camera's hook at the new character in `OnSwap` if needed. Characters sharing one `PlayerInput`: turn off `MInputLink` ▸ **Reset Player Input On Enable** on them. `MRespawner.ResetRespawner(GameObject)` given a live scene character adopts it where it stands (no teleport, no Animator rebind) and only starts listening for its death |
| `ScaleBonesFix` | `Malbers/Animal Controller/Scale Bones Fix` | For models with scaled leg bones whose sit/lie/death poses no longer touch the ground: `Offset` (-0.2), `duration` (0.2); `FixHeight(bool)` lerps `MAnimal.height` by Offset. It is an `IAnimatorListener`, so call `FixHeight` from an Animator state message behaviour (`malbers-ac-events-scriptables`, MessagesBehavior) on enter/exit of those states |
| `HumanoidParent` | `Malbers/Utilities/Transform/Humanoid Parent` | Re-parents to a `HumanBodyBones` (`parent`, default Spine) on enable; `LocalPos`, `LocalRot`, `PosOffset`, `RotOffset`; **Align** button (context *Try Align*) previews without parenting; context *Copy Local* stores current local pose as offsets. `PosOffset` is measured in the **Animator's scale**: the bone's own scale is compensated, so one value works on rigs with scaled bones (e.g. a root bone at 0.01) |
| `ReParent` | `Malbers/Utilities/Tools/Parent` | Re-parent to `newParent` / bone name at start (organizing hierarchies) |
| `BoneScaler` | `Malbers/Utilities/Mesh/Bone Scaler` | Save/load bone-scale presets (`BonePreset`) for body variations |
| `ReboneMesh` | `Malbers/Utilities/Mesh/Rebone Mesh` | Rebind a `SkinnedMeshRenderer` (clothing/armor) to another skeleton's `RootBone` |
| `MRespawner` | Animal Controller | `player` (prefab or scene object) or `PlayerTag`, `RespawnState`, `RespawnTime` → `malbers-ac-damage-stats` |
