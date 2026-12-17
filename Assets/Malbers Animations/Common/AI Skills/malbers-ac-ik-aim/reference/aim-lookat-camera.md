# Aim, Look-At, Lock-On and Camera Reference

## Aim (`MalbersAnimations.Aim`, `Utilities/Aim/Aim.cs`)

`[AddComponentMenu("Malbers/Utilities/Aiming/Aim")]`, `[DefaultExecutionOrder(10000)]`, implements `IAim` and `IAnimatorListener`. Inspector tabs: **General**, **References**, **Events**. The General tab shows which source is active: *Using a Target* / *Using the Camera* / *Using the Aim Origin Forward Direction*.

### Direction source (checked every update, in this order)

1. `AimTarget` set → ray from `AimOrigin` to the target centre (`DirectionFromTarget`). Setting a target that has an `IAimTarget` (e.g. `AimTarget` component) in children stores that component's **Aim Point** instead; setting any target also re-enables the component.
2. `UseCamera && MainCamera` → ray through the screen point `m_screenCenter` (default 0.5, 0.5, adjusted for split-screen `cam.rect`), pushed forward by **Forward Cam** (0.2) (`DirectionFromCamera`). `RawAimDirection` = camera forward.
3. Otherwise → `AimOrigin.forward` (`DirectionFromDirection`).

Raycasting (when **Use Raycasting**) uses **Layer** (`m_aimLayer`), **Triggers** (`QueryTriggerInteraction`, default Ignore), **Ray Radius** (0 = ray, >0 = sphere cast), **Ray Hits** (5), **Max Distance** (100), skips hits in the **Ignore** hierarchy, the character's object core and the `AimOrigin` hierarchy, and runs every **Cycles** updates (1 = every update). **Use Aim Assist** snaps the point to an `AimTarget` with **Aim Assist** on.

### Fields

| Field (label) | Default | Notes |
|---|---|---|
| `m_active` (Active) | true | `Active` setter calls `EnterAim()`/`ExitAim()`; when false `UpdateLogic` returns early (values freeze) |
| `m_aimOrigin` (Aim Origin) | required | Context menu *Head as AimOrigin*. Setting `AimOrigin = null` restores the original |
| `m_Smoothness` | 10 | Lerp of `AimPoint` and `AimDirection`; 0 = raw |
| `m_AimTarget` (Target) | empty | `TransformReference` |
| `m_AimPosition` | empty | Helper transform moved to the hit point, activated on EnterAim, hidden on ExitAim |
| `m_Ignore` | empty | Hierarchy ignored by the ray |
| `m_camera` | Camera.main | Transform; listens to the variable if it is a TransformVar |
| `m_AimHorizontalOffset` / `m_AimVerticalOffset` | 0 | Degrees added to `HorizontalAngle` / `VerticalAngle` |
| `m_UseCamera` (Use Camera) | true | **Disable for AI** |
| `m_AimSide` | None | `AimSide { None, Left, Right }`; setter fires `OnAimSide` (0 / -1 / 1) |
| `updateMode` | LateUpdate | `UpdateType.LateUpdate` or `FixedUpdate` |
| `m_AimHorizontal` / `m_AimVertical` | `AimHorizontal` / `AimVertical` | Optional Animator float params receiving the angles |
| `UseRayCastAnimParam` | false | Angles from the hit point instead of the raw direction |
| `debug` | false | Rays + target log |

### Read-only / runtime

`AimDirection` (smoothed), `RawAimDirection`, `RawAimDirectionNoRayCast` (used by MAnimal strafing), `AimPoint` (smoothed), `RawPoint`, `AimHit` (`RaycastHit`), `ArrayHits`, `HorizontalAngle` / `VerticalAngle` (+ `_Raw`), `AimingSide` (true = right), `IsTargetAssist`, `AimRayTargetAssist`, `ScreenCenter`, `TargetRenderer`, `TargetCenter`, `LastAimTarget`.

### Methods

`Active_Set(bool)`, `Active_Toggle()`, `SetTarget(Transform|TransformVar|GameObjectVar|Component|GameObject)`, `ClearTarget()`, `SetTargetTemp(Transform)` / `ClearTargetTemp()` (remember and restore the previous target), `EnterAim()`, `ExitAim()`, `CalculateAiming()` (instant, no smoothing), `AimLogic(bool useRaycasting)`, `CalculateAngles(float)`, `ClearAimAssist()`, `SetTargetValueInternal(Transform)` (no events). `Action<RaycastHit> OnRayHitChanged`.

### Events

`OnAimRayTarget` (Transform), `OnScreenCenter` (Vector3), `OnAimSide` (int), `OnAiming` (bool), `OnUsingTarget` (bool), `OnHit` (Transform), `OnSetTarget` (Transform), `OnClearTarget`.

### Related

| Class | Notes |
|---|---|
| `IAim` (`Core/Interfaces/IAim.cs`) | `Active`, `AimDirection`, `MainCamera`, `AimingSide`, `AimHit`, `AimTarget`, `AimOrigin`, `AimPoint`, `IgnoreTransform`, `SetTarget`, `HorizontalAngle`, `VerticalAngle`, `AimSide`, `ExitAim`, `EnterAim`, `CalculateAiming`, `ClearTarget` |
| `AimTarget` (`Malbers/Utilities/Aiming/Aim Target`) | Put on things that can be aimed at. `aimAssist` (centre the ray on it), `m_AimCenter` (Aim Point, defaults to itself), `UseOnTriggerEnter`, `layer` (aimer layers), `Tags` (aimer must have one), `checkIf` (Conditions2), `OnAimEnter` / `OnAimExit` (GameObject), `IsBeingAimed`, static `AimTargets` list |
| `AimReaction` | Reaction menu `Tools/Aim`: `NewTarget` (GameObjectReference) → `SetTarget`, empty → `ClearTarget` |
| `C2_AimAngle` | Condition `General/Aim Angle`: `Target` (Aim), `axis` (`Horizontal`/`Vertical`), `Limit`, `AngleOffset`. Block an action whose aim angle is impossible |
| `SetLookAtTask` | AI Brain task `General/Set Look At-Aim`: sets the Aim target on Self or Target (current AI target, a TransformVar, or clear), optional child by name (`BoneName` "Head") or Malbers `Tag` (`UseTag`). Finishes at once (`TaskDone`), also when no Aim is found or the Transform Var option has no var. `DisableOnExit` (default true) clears, when the AI State exits, only the Aim this task changed |
| `MAnimal.Aimer` | Auto-found `Aim`; strafing reads `RawAimDirectionNoRayCast`. Warning if strafing without one: `This character can strafe but there's no Aim component. Please add the Aim component` |
| `SuperItemManager.Aim`, `MWeaponManager` Aimer | Items/weapons read the same Aim for projectiles and aim IK |

## Look-at is an IK Manager Set

The old stand-alone `LookAt` component was removed: head/neck/spine look-at is an **IK Manager** Set (e.g. the `Look At` and `Look At Camera` Sets on `Animal Controller/Human/Human Base.prefab`, the `LookAt` Set on `Wolf Lite`) built from `Generic/LookAt` (`IKGenericLookAt`) processors plus `Look At Range` (`WeightLookAt`) and `Animator/Parameter (Float)` (`LookAt` parameter) weight processors. See SKILL.md "Workflow 1 — Head/spine look-at on a new character".

Scenes or prefabs saved with the old component show a **Missing Script** in its place: remove it and add the equivalent IK Set.

`LookAtBehaviour` (StateMachineBehaviour, `Behaviors/LookAtBehaviour.cs`) only talks to components implementing `ILookAtActivation`; no shipped component does now, so it has no effect on its own. To turn look-at off during an animation, drive the Set's weight instead: an `IKBehavior` on the Animator state, or the `LookAt` Animator float read by `WeightAnimParam`.

## LockOnTarget (`MalbersAnimations.Utilities.LockOnTarget`, `Utilities/Aim/LockOnTarget.cs`)

No component-menu entry; add it by name. Shipped on the player prefabs (e.g. `Human Player (Super Item)`, `Wolf Lite`).

| Field | Default | Notes |
|---|---|---|
| `Auto` | false | Lock automatically when the first target enters the set |
| `aim` | required | The `Aim` it drives |
| `Targets` | required | `RuntimeGameObjects` of potential targets (cleared on Awake) |
| `LockOnTags` | empty | Lock on the first child carrying one of these Malbers Tags (a head), else the root |
| `NextTargetTime` | 0 | Cooldown for Next/Previous |
| `CheckForObstacles` | false | Drop the lock when the Aim ray hits something else (different layer, not the target's hierarchy) |
| `AutoSwapOnObstacle` | false | Try the other targets instead of dropping |
| `debug` | false | Logs `Locked Target: X`, `Locked Next Target: X`, `Locked Previous Target: X`, `Reset Locked Target: [Empty]` |
| `OnTargetChanged` | | TransformEvent (sends the `AimTarget` Aim Point when present, else the locked transform; null on reset) |
| `OnLockingTarget` | | BoolEvent |

API: `LockTargetToggle()`, `LockTarget(bool)` (both ignored while `Time.timeScale == 0`), `Target_Next()`, `Target_Previous()`, `Target_Scroll(float)`, `Target_Scroll(Vector2)`. Read-only: `LockedTarget`, `LockingOn`, `IsAimTarget`, `AimAssistPoint`, `TargetIndex`, `NextTargetCooldown`, `Owner`. Locking calls `aim.SetTarget`, so all look-at IK now tracks the enemy. When a target leaves the set while locked, the nearest remaining one is locked the next frame.

## Cinemachine cameras (`Assets/Malbers Animations/Common/Cinemachine/`)

Scripts compile in their own assembly `MalbersAnimations.Cinemachine` (references Cinemachine's `Unity.Cinemachine` assembly and `MalbersAnimations`).

| Script | Menu | Role |
|---|---|---|
| `ThirdPersonFollowTarget` | `Malbers/Camera/Third Person Follow Target (Cinemachine)` | Orbit input on a third-person vcam: `Brain`, `AllowCameraRotation`, `unscaledTime`, `priority` (10), `CameraDistance` (6), `Target` (what to follow), `look` (Vector2Reference input), `upVector`, `XMultiplier`/`YMultiplier`, `TopClamp` 70 / `BottomClamp` -30, `LerpRotation`, `lerpPosition`, `invertX/Y`, `RotationOnLate`, `matchTargetAnimator` (default true, see below), `CurrentDevice`, `UsingMouse`, `GamepadMult`, `OnActiveCamera` |
| `ThirdPersonFollowZoom` | `Malbers/Camera/Third Person Follow Zoom (Cinemachine)` | Stepped zoom in/out |
| `LockOnCameraPivot` | `Malbers/Camera/Lock On Camera Pivot (Cinemachine)` | `Follow` (TransformReference, Reset wires the `Camera Target` var), `Target` (Reset wires `Locked Target`), `AimPoint` (midpoint transform for the vcam LookAt), `AimPointBias` 0.5, `AimPointHeight`, `RotationSmoothTime` 0.15, `HoldLastTarget` true (keep facing the last locked position after the lock is released), `OnlyYaw` true, `DetachOnAwake` true, `Brain` (matches Late/Fixed update; found automatically when empty). `SetFollow(Transform)`, `SetTarget(Transform)`, `Snap()` |

`matchTargetAnimator` (Third Person Follow Target): while that camera is the active one it sets the Cinemachine Brain **Update Method** from the Animator found on its `Target` (parents first, then children): Animator Update Mode Fixed → Fixed Update, Normal / Unscaled Time → Late Update. It follows a character swap (the Animator is looked up again when `Target` changes) and leaves a Brain set to Manual Update alone. A Brain Update Method set by hand is therefore overwritten in Play Mode; turn the toggle off on every third-person camera to keep your own.

Prefabs: `Cameras CM3.prefab` (+ `Cameras CM2.prefab`), `CM Brain.prefab`, `Third Person Cinemachine/CM Third Person Main` (+ `(New Input)`, `(Mobile)`), `CM Third Person Aim`, `CM Third Person Strafe`, `CM Third Person Sprint`, `CM Third Person Mount`, `CM Lock On Target`, `CM Point Click`; `Set Camera States/` helpers. The third-person cameras are a `CinemachineCamera` + `CinemachineThirdPersonFollow` + `ThirdPersonFollowTarget`; the state cameras also carry an `MEventListener` for their MEvent in `Common/Assets/Events/Camera/` (Aim → `Set Camera AimState`, Sprint → `Set Camera SprintState`, Mount → `Set Camera Mount State`, Lock On → `Set Camera LockOnTarget`; Strafe and Lock On also listen to `Set Camera Settings`). The follow point is the `Camera Target` TransformVar (`Common/Scriptable Assets/Hooks/`); the lock-on target is `Locked Target`. Full camera rig setup belongs to `malbers-ac-character-setup`.

Who raises the aim camera: the Human Base prefab and the aiming Super Items (`Bow (SI)`, `Pistol (SI)`, `Rifle (SI)`, `Rock (SI)`, `Fireball (SI)`) invoke `Set Camera AimState`. **On AI copies of those prefabs/items strip those calls**, or an AI aiming its bow switches the player's camera (see `malbers-ac-events-scriptables` / `malbers-ac-ai`).

### Lock-on camera rule

Never pair a camera-space Body (Position Composer, which places the camera along the camera's own forward) with an Aim that tracks a different target: the aim rotation moves the body, the body moves the aim, and with the enemy close the camera orbits; damping cannot fix a feedback loop. `CM Lock On Target` avoids it: `LockOnCameraPivot` sits on the player's Camera Target and yaws toward the Locked Target (position from world data), the vcam **Follow = the pivot** with **Third Person Follow**, **LookAt = the pivot's Aim Point** with **Hard Look At**. The pivot unparents itself on Awake because the vcam moves its own transform.

Setup:
1. Put `CM Lock On Target` in the scene under your camera rig.
2. `LockOnTarget.OnTargetChanged` → set the `Locked Target` TransformVar; `OnLockingTarget` → raise `Set Camera LockOnTarget` (or your own camera switch).
3. Clearing the lock sends null. With `HoldLastTarget` on (default) the pivot keeps facing the last locked position, so the camera does not swing while it blends back to the normal camera; with it off the pivot turns to the Follow's forward again. A lock that starts from no target snaps the pivot; switching from one target to another turns over `RotationSmoothTime`.
