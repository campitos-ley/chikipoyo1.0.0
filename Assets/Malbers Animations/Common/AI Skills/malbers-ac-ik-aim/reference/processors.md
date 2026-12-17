# Built-in IK and Weight Processors

Folder `Assets/Malbers Animations/Common/Scripts/IK/IK Processors/` and `.../IK/Weight Processors/`. "Menu" is the `[AddTypeMenu]` path shown in the IK Set **+** menu / weight dropdown. "Pass" tells you where the processor works:

- **IK** = `OnAnimatorIK` (Avatar calls: `SetIKPosition`, `SetBoneLocalRotation`, `SetLookAtPosition`). Humanoid Avatar only. Runs once per IK-Pass layer unless **Layer Index** > 0.
- **Late** = `LateUpdate` (writes `Transform.rotation`/`localRotation` after the Animator). Works on any rig, including generic quadrupeds and dragons.

The **+** menu lists every non-abstract `IKProcessor` subclass in the project, from any assembly. Position offsets marked **(scaled)** are multiplied by the IK Manager × Set **Scale Multiplier**.

## Generic processors (any rig)

| Class | Menu | Pass | Targets | What it does / key fields |
|---|---|---|---|---|
| `IKGenericLookAt` | `Generic/LookAt` | Late | Bone (Tag or index) | Rotates the bone to the Set's `aimer.AimDirection`. `Offset` (Euler, fixes bone axis), `upVector` (`VectorUp`/`Local`/`Global` + `LocalUp`/`WorldUp`), `rotationBlend` (0 = additive on top of the animation using the bind pose, 1 = override from animated pose to the look rotation, default 1), `RawAim` (unsmoothed direction). Needs an Aimer or deactivates itself. Used by Human Base (*Look At*, *Look At Camera*), Wolf Lite (*LookAt*), dragons, and the Bow/Pistol item profiles |
| `IKGeneric` | `Generic/IK Offset Rotation` | Late | Bone | `IK` = `RotationAdditive` ("Local Rotation Additive") or `RotationOverride` ("Local Rotation Override (Relative to Animator)"), `Offset`, `KeepChildrenRotation`. Scene rotation handle while playing with Set Gizmos on |
| `IKRotateAroundAimHorizontal` | `Generic/Rotate Around Aim Horizontal` | Late | Bone | Rotates the bone by the aim angle: `RotateAround` = `Horizontal` ("Horizontal Aim (Green)") / `Vertical` ("Vertical Aim (Red)"), `multiplier`, `Offset`, `RawAim`, `KeepChildRot`. Used by the Pistol profile |
| `IKKeepUpright` | `Generic/Keep Bone Upright (From To)` | Late | Bone | Minimal-arc `FromToRotation` of the bone's up axis to `UpReference` (`World`, `Root` default, `Gravity` (IGravity/MAnimal), `Target` + `UpTag`). `AutoAxis` (reads the bone axis from the bind pose), `BoneAxis`, `PitchOffset`, `RollOffset`, `MaxAngle`, `KeepChildrenRotation`. Removes pitch/roll a lower layer pushes into the spine; it cannot remove yaw (combine with Rotate Around Aim Vertical) |
| `IKFollowRotation` | `Generic/IK Follow Rotation` | Late | Bone | Copies the root rotation (`FollowRoot`) or a tagged `Master` transform's rotation, plus `Offset`. Used by the Pistol profile |
| `IKProcessorTwoBone` | `Generic/Two Bone IK` | Late | Goal (Tag or index) | Law-of-cosines chain: `Root`, `Mid`, `Tip` Transforms, pole `HintIndex` (-1 off) or `HintTag`, `RotationWeight`. Resolves the goal every frame |
| `IKProcessorQuadrupedFoot` | `Generic/Quadruped Foot` | Late | None (all tags) | Four `QuadLegEntry` (`FrontLeftLeg`, `FrontRightLeg`, `BackLeftLeg`, `BackRightLeg`: `UpperTag`, `LimbCount` 2–3, `FootTag`, `HintTag`), `HipTag`, `ChestTag`, `GroundLayer`, `RaycastOriginOffset` 0.3, `RaycastLength` 0.8, `NormalOffset` (scaled), `RotationWeight`, `FootDownAxis` (down; `-forward` for Z-forward rigs), `WeightFalloffAngle` 45 + `WeightCurve` (lifted feet fade out), `HipLateralStrength`/`HipLerpSpeed`, `ChestCounterStrength`/`ChestLerpSpeed` |

## Humanoid processors (Avatar)

| Class | Menu | Pass | Targets | What it does / key fields |
|---|---|---|---|---|
| `HumanIKGoal` | `Humanoid/IK Goal` | IK | **IK Tag required** (goal is `GetTarget(set, Tag)`) | Pins an `AvatarIKGoal` (`goal`) to the tagged transform: `position`+`OffsetP` (scaled), `rotation`+`OffsetR`, optional elbow/knee `hint` placed at `OffsetH` (scaled) in the local space of `HintBone` (default Hips), `Distance` (RangedFloat: full weight under Min, zero over Max; either 0 = off). Reads the tagged Global Target **every pass**, so a reaction or `IKConnector` can swap it at runtime (carry box goals, zipline hands). Verify without a Tag logs an error `...has no Tag set for the [IK Processor: X]...`. Human Base *Ladder* uses four |
| `HumanIKHint` | `Humanoid/IK Hint` | IK | Target | Sets an `AvatarIKHint` (`hint`) position |
| `HumanIKGoalOffset` | `Humanoid/IK Goal Offset` | IK | None | Goal placed at `GoalOffset` (scaled) / `GoalRotation` relative to the root (`RelativeToRoot`, default on) or a humanoid bone (`RelativeTo`, default UpperChest; an optional bone the Avatar does not map falls back to its closest mapped parent), `FixHint`+`HintOffset` (scaled), `position`, `rotation`. The Move handles follow the Scene Local/Global pivot toggle. Human Base *Carry Box*, *Glider Hands* |
| `HumanIKBoneRotation` | `Humanoid/IK Human Bone Offset <Rotation>` | IK | None (optional `TargetTag`) | `SetBoneLocalRotation` on `humanBone` with `Offset` (Vector3Reference). `rotationType`: `LocalAdditive`, `LocalOverride`, `RootRelativeRotationAdditive`, `RootRelativeRotationOverride`, `WorldRotation` ("Rotation Relative to [Tag]"). Exact on spine/neck/head; limbs and hips are re-solved by the Avatar |
| `HumanIKBodyPosition` | `Humanoid/IK Body Position Offset` | IK | None | Adds `Offset` (scaled) to `Animator.bodyPosition` in `space` = `Root`/`Body`/`World` |
| `HumanIKArmPose` | `Humanoid/IK Arm and Fingers Pose` | **Late** (Transform writes, exact on limbs) | None (Avatar bones of `Side`) | Poses one arm and its hand: `Side` (`Left`/`Right`), `Pose` = `Additive` ("Additive (Offset on top of the Animation)", zero = no change) or `Override` ("Override (Local Rotation)"). Each part has a toggle + Euler rotation: `UpperArm`/`UpperArmRotation`, `LowerArm`/`LowerArmRotation`, `Hand`/`HandRotation`, `Fingers` with `Thumb`, `Index`, `Middle`, `Ring`, `Little` (`FingerPose`: `Active`, `Proximal`, `Intermediate`, `Distal`). Override only: `UpperArmFollow` = `Parent` (the shoulder), `HumanBone` (`FollowBone`, default Hips) or `Tag` (`FollowTag`, a Global Target) so the upper arm ignores shoulder/spine motion; changing it converts the stored pose so the arm stays put. `GizmoSize`, `HandleSize`. Authoring (Set **Gizmos** on, Play Mode): click a bone sphere, rotate with the handle; Scene panel buttons **Copy Scene Pose**, **Reset Bone**, **Reset All**. Verify lists bones the Avatar lacks (`The Avatar does not have these bones: ... Turn them off on the Processor`) |
| `HumanIKBodyLookAt` | `Humanoid/IK Body Look At` | IK | None (Aimer) | `SetLookAtWeight(weight, BodyWeight 0.5, HeadWeight 1, EyesWeight 1, ClampWeight 0.75)` + `SetLookAtPosition(aimOrigin + dir × Distance 50)`, `offset` (Vector2 degrees) |
| `HumanIKFootGround` | `Humanoid/Foot Ground Placement` | IK | None (Avatar legs) | Full foot grounding + pelvis + knee hints, solved once per tick. `AutoCalibrate` (measures foot/leg sizes; hides the size fields), `SoleOffset` (scaled), `RayMargin`, `FootSmooth`, `RotationSmooth`, `MaxAnkleAngle`, `Rise/FallOvershoot`, `PenetrationRecovery`, `RotateOnlyWhenPlanted`, `MinMoveThreshold`, `GroundLayer`, `TriggerInteraction`, `MaxGroundAngle` 81, `MaxSlopeAngle` 79, `BodyWeight`, `BodySmooth`, `BodyTolerance`, `AllowBodyRise`, `SwingFootPull`, `BodyHeightOffset` (scaled), `SolveKneeHints`+`KneeHintWeight`, `ShowRuntimeDebug`. Read-only: `BodyOffset`, `IsGrounded`, `GroundHit`, `PeakBodyOffset`, `PeakFootLift` (use them to calibrate). Non-humanoid → warning and disables itself |
| `HumanIKGoalRayCast` | `Humanoid/IK Goal RayCast` | IK | None (optional `Origin` tag) | Raycasts along `direction` (a root axis) up to `RayDistance.Max` on `HitMask`, ignoring triggers, and puts the goal on the hit; the weight fades with the hit distance inside the `RayDistance` range (0.5–2). Ray origin: the hand/foot bone projected onto the plane of the shoulder / upper leg, or the Global Target of the `Origin` Tag when `UseTagAsOrigin` (read every pass; no target = no IK). `position`+`NormalOffset` (scaled), `rotation`+`Offset` |
| `HumanIKGoalRayCastPlane` | `Humanoid/IK Goal RayCast Plane` | IK | None | Locks a goal to a plane found by a cast in `direction`, aligned to the hit normal (keeps limbs from clipping); `NormalOffset` (scaled) |
| `IKGoalHeightPoint` | `Humanoid/IK Goal Height Point` | IK | None | Sphere cast + ray to find a platform height for a goal (`avatarIKGoal`, `detectionLayer`, `sphereCastRadius`, `sphereCastDistance`, offsets (`targetPosOffsetDistance` scaled), `enableRotation`) |
| `IKTargetDir` | `Humanoid/IK Target Direction` | IK (overrides the 5-arg call, no layer filter) | Target | Sphere-casts toward a target carrying the Malbers `Tag` `iKTargetTag` and places the goal on the hit plus `positionOffset` (scaled, character space) |
| `SearchForTag` | `Humanoid/Search For Tag` | IK (5-arg, no layer filter) | None | Finds a tagged transform or raycasts at an angle, then sets the goal |
| `IKHumanBoneLookAt` | `Humanoid/IK Human Bone Rotation <LookAt>` | Late | None | Humanoid bone (`humanBone`) look-at / offset: `IK` type `LookAt` ("Local Look At (Aim)"), `LookAtUpDown`, `AdditiveOffset`, `RotationOverride`; `offset`, `UseAimDirection`, `upVector` |

## Weight processors

| Class | Menu | Returns | Key fields |
|---|---|---|---|
| `WeightAimTarget` | `Aimer has Target` | 1 if `set.aimer.AimTarget` exists | — |
| `WeightLookAt` | `Look At Range` | Fade by angle between character forward and aim; 0 when the Set has no Aimer | `LookAtLimit` (RangedFloat 90–120: full below min, 0 above max; ignored if either value is 0), `AngleOffset`, `normalizedBy`, `upVector`/`LocalUp`/`WorldUp`, `GizmoRadius` |
| `WeightTarget` | `IK Manager/Target Index Exist` | 1 if `Targets[TargetIndex]` not null | `TargetIndex` |
| `WeightConditions2` | `Check Conditions2` | 1/0 from `CheckIf` (cached per tick and pass) | `CheckIf` |
| `WeightAnimParam` | `Animator/Parameter (Float)` | float param / `normalizedBy` | `Parameter` (e.g. `LookAt`), `normalizedBy` |
| `WeightAnimParamCompare` | `Animator/Parameter Compare` | 1/0 comparison | `parameter`, `parameterType`, `compare`, `m_isTrue`/`m_Value`/`value` |
| `WeightAnimParamCurve` | `Animator/Parameter Curve (Float)` | `Curve(param)` clamped 0–1 | `Parameter`, `Remap` + `Range`, `Curve` |
| `WeightAnimalState` | `Animal/Weight State` | 1 while the active State is in the list (and `Profile` matches unless -1) | `States` (`IDListCheck<StateID>`, include/exclude), `Profile` |
| `WeightAnimalMode` | `Animal/Weight Mode` | 1/0 on Mode start/end | `Modes` (`IDListCheck<ModeID>`; empty+Include = 1 while any mode plays, empty+Exclude = 0 while any mode plays), `Abilities`, `excludeAbilities` |
| `WeightAnimalStance` | `Animal/Weight Stance` | 1 while the Stance is in the list | `Stances`, `StanceWeight` |

Every row also has **Active** and **Invert** (returns `1 - result`). The `Animal/*` processors subscribe to `MAnimal` events in `OnEnable` and need `MAnimal` on the Animator's GameObject.

## Shipped Set recipes (copy these)

| Where | Set | Processors | Weight processors |
|---|---|---|---|
| `Animal Controller/Human/Human Base.prefab` | Look At | 2 × `IKGenericLookAt` (e.g. "Neck Look At", tag `IK_Neck 1`, weight 0.5, Offset (0,-90,-90)) | `WeightLookAt` (50–110), `WeightAnimParam` `LookAt` |
| same | Look At Camera | 2 × `IKGenericLookAt` | `WeightLookAt`, `WeightAnimParam` |
| same | Carry Box | 2 × `HumanIKGoalOffset`, 2 × `HumanIKBoneRotation` | — (enabled by the `IKReaction`s on `Animal Controller/Human/Crate.prefab`: pick up = Activate + Set Targets `IK_LeftHand_Goal` / `IK_RightHand_Goal`, drop = Deactivate + Restore Targets) |
| same | Glider Hands | 2 × `HumanIKGoalOffset` | `WeightAnimalState` |
| same | Ladder | 4 × `HumanIKGoal` | `WeightAnimalState` (Ladder) |
| same | Ground IK | `HumanIKFootGround` | `WeightAnimalState` (Idle, Locomotion), `WeightConditions2` |
| `Animal Controller/Wolf Lite/Wolf Lite.prefab` | LookAt | `IKGenericLookAt` | `WeightAimTarget`, `WeightAnimParam`, `WeightAnimalMode`, `WeightAnimalState`, `WeightLookAt` |
| `Common/Assets/IK/Default/IK Set - Bow (Default).asset` | (item profile) | `HumanIKGoal`, 3 × `IKGenericLookAt` | `WeightAnimParamCurve` |
| `Common/Assets/IK/Default/IK Set - Pistol (Default).asset` | (item profile) | `IKFollowRotation`, `IKGenericLookAt`, `IKRotateAroundAimHorizontal` | — |

Quadruped and dragon prefabs from the Malbers animal packs (when installed) use the same pattern as Wolf Lite: an **IK Manager** with Global Targets on the neck/head bones and `IKGenericLookAt` processors driven by the `Aim` component. Pack prefabs saved with the removed `LookAt` component show a **Missing Script** where it was: delete it and build the Set above (see aim-lookat-camera.md).
