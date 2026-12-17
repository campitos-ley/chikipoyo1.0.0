# Movement Pipeline, Speeds, Pivots, Zones, Respawners

## Lifecycle

| When | What MAnimal does |
|---|---|
| `Reset()` (component added, editor) | Sets every child to layer 20 (**Animal**), tag `Animal`, adds a `Rigidbody` (no gravity, rotation frozen, Continuous Dynamic, Interpolate), sets Animator `Update Mode = Fixed` (Animate Physics), creates a `Ground` Speed Set (Idle + Locomotion; Walk/Trot/Run), the Default stance, and pivots `Hip (0,0.7,-0.7)`, `Chest (0,0.7,0.7)`, `Water (0,1,0)` |
| `Awake` | Caches Animator/Rigidbody/`Aim`/main capsule; finds the `IInputSource`; hashes Animator parameters (optional ones become `0` if missing); **clones every State asset** (`Instantiate`, renamed `(Runtime)`) when `CloneStates` is on or the state belongs to another animal; copies per-animal Active/Priority onto the clones; `AwakeState` on each state; builds Mode and State dictionaries; creates a Default stance if the list is empty; unparents the animal if a parent has a non-uniform scale (`The Character is parented to an Object with an Uneven Scale. Unparenting`) |
| `OnEnable` | Adds itself to `MAnimal.Animals`; connects State/Mode/Stance inputs; `ResetController()`: finds the camera, resets locks, stances, rigidbody, ground check, starts the **last** state of the list (or `Override Start State`; ignored when the animal has no state with that ID), plays `Start With Mode` if set, `Sleep = false`. The Rigidbody reset forces `Interpolate = None` when the Animator `Update Mode` is not Fixed and logs `Rigidbody Interpolation was set to [None]...` (interpolation jitters with transform-driven movement) |
| `OnDisable` | Removes itself from `Animals`, disconnects inputs, resets Animator floats, exits all states, stops the mode, stores the current state in `OverrideStartState` |

## Per-frame order (`OnAnimatorMove` → `OnAnimalMove`)

Runs once per Animator update: every `FixedUpdate` with `Update Mode = Fixed` (the default), every frame with `Normal`. `DeltaTime` = `Time.fixedDeltaTime` or `Time.deltaTime` accordingly.

1. `DeltaPos = Position - LastPosition` (+ platform movement).
2. If `Sleep` or `InTimeline`: `Anim.ApplyBuiltinRootMotion()` and **stop here**.
3. `CacheAnimatorState()` — base-layer state info, `AnimStateTag`, `StateTime`.
4. `ResetValues()` — `AdditivePosition = Anim.deltaPosition × SpeedSet.RootMotionPos × TimeMultiplier` (when `RootMotion`), `AdditiveRotation = Slerp(identity, Anim.deltaRotation, SpeedSet.RootMotionRot)`.
5. `PreInput?.Invoke(this)` — hook to override input.
6. `ActiveState.InputAxisUpdate()` — converts `RawInputAxis` to `MovementAxis` (camera relative with `UseCameraInput`, applies `LockMovement`/axis locks, `AlwaysForward`, state `MovementAxisMult`), computes `DeltaAngle`.
7. `ActiveState.SetCanExit()`, `PreStateMovement?.Invoke(this)`, `ActiveState.OnStatePreMove(dt)`.
8. `SetTargetSpeed()` — `TargetSpeed = dt × ModeMultiplier × ScaleFactor × (MSpeed.position or strafeSpeed + Mode additive) × direction`. Backwards uses `BackSpeedMult` and the first speed of the set.
9. `MoveRotator()` (free-movement pitch/bank), `AdditionalSpeed(dt)` — lerps `InertiaPositionSpeed` toward `TargetSpeed` with `lerpPosition` and adds it to `AdditivePosition`.
10. `AdditionalRotation(dt)` (if `UseAdditiveRot`) — turn toward `DeltaAngle` with `MSpeed.rotation` and `TurnMultiplier`.
11. `ActiveState.OnStateMove(dt)` — the state's own movement.
12. External force (`Force_Add`) added to `AdditivePosition`.
13. `ActiveMode.OnAnimatorMove(dt)` (mode modifiers, charge) or the "preparing mode" watchdog (0.5 s).
14. `PlatformMovement()`.
15. Grounded branch (`Grounded && !Mode_IgnoreGrounded`): `SlopeMovement()`, ground raycasts every `AlignCycle` frames, `AlignPosition` (snap to `Height`), `AlignRotation` (to surface normal if `UseOrientToGround`, else to up). Not grounded: align to up, `GravityLogic()`.
16. `PostStateMovement?.Invoke(this)`.
17. `TryExitActiveState()` then `TryActivateState()` (walks the States list top→down). The whole walk is skipped while the active state is Persistent, **Pending** or cannot exit (`!CanExit`), a state was just activated, or a Mode is holding the state.
18. `MovementSystem()` — smooths `VerticalSmooth`/`HorizontalSmooth`/`UpDownSmooth` (these are what the Animator receives) and `SpeedMultiplier`. If `AdditivePosition` came out as NaN the additive values and inertia are zeroed and the cycle ends here, so the animal never stays frozen.
19. Apply: `Fixed` + dynamic Rigidbody → `RB.linearVelocity = AdditivePosition / dt × TimeMultiplier`; kinematic Rigidbody or `Normal` mode → capsule-swept transform move; no Rigidbody → `Position += AdditivePosition`. Then `Rotation *= AdditiveRotation` and strafe rotation (unless `DisablePosition`/`DisableRotation`).
20. `UpdateAnimatorParameters()` — writes Vertical, Horizontal, UpDown, DeltaUpDown, DeltaAngle, Slope, SpeedMultiplier, StateTime (only when changed).
21. Back in `OnAnimatorMove`: `ResetExtraMovement()` clears `ExtraAdditiveLinearVelocity` / `ExtraDeltaRotation` on every cycle, including the early-outs of steps 2 and 18.

Profiler markers (Unity Profiler, CPU module): `MAnimal.OnAnimalMove` (whole cycle), `MAnimal.StateMove` (input, state pre-move/move, speeds), `MAnimal.Ground` (platform, ground raycasts, alignment), `MAnimal.TryStates` (exit/activation checks), `MAnimal.Movement` (movement system and apply).

Consequences for custom code:
- Add movement through `animal.AdditivePosition += ...` (per-frame delta, multiply by `DeltaTime`), never by writing `transform.position` during the pipeline.
- To override player input, subscribe to `PreInput` and call `SetInputAxis`/`Move`, or set `RawInputAxis`.
- To post-process, use `PostStateMovement` (before exit/activation checks) — not `LateUpdate`.

## Root motion vs additive speed

| Source | Controlled by |
|---|---|
| Animation root motion (position) | `GlobalRootMotion` (General ▸ Movement), state modifiers (`RootMotion`), Speed Set `RootMotion Pos` multiplier (0 = none) |
| Animation root motion (rotation) | `RootMotionRotation`, Speed Set `RootMotion Rot` |
| Extra code speed | `MSpeed.position` (units/s added on top), `MSpeed.rotation`, `strafeSpeed` |
| Animator playback speed | `MSpeed.animator` → `SpeedMultiplier` parameter; `AnimatorSpeed` × `TimeMultiplier` → `Animator.speed` |
| Mode influence | Ability `Additive Position/Rotation`, `Multiplier Position/Rotation`, `Allow Movement`, `Allow Rotation`, `No Y Movement` |

## Gravity

- Active when `UseGravity && !Mode_IgnoreGravity && !Grounded` (States set `UseGravity` through their General modifier; Fall turns it on).
- Velocity grows with elapsed air time: `0.5 × t² × GravityPower × ScaleFactor × TimeMultiplier × Gravity`, starting with `Start Gravity Cycle` (`m_gravityTime`, default 10 fixed frames) of head start; capped at `Clamp Gravity Speed` (default 20, 0 = no cap). The cap is compared with the real fall speed in m/s along the gravity direction (external force included); while it is exceeded gravity stops accelerating.
- `Gravity` direction (default down), `Force` (`m_gravityPower`, 9.8). `Ground Changes Gravity` makes gravity follow the ground normal.
- Landing (`Grounded = true`) resets gravity, up-inertia, external-force air control.

## Ground alignment and slopes

| Field (inspector label) | Default | Meaning |
|---|---|---|
| `height` (Height) | 1 | Distance hip pivot → ground. `C` button next to it recalculates from the pivots |
| `m_pivotMultiplier` (Pivot Multiplier) | 1.5 | Ray length multiplier for Hip/Chest; also the max step-down height |
| `groundLayer` (Ground Layer) | Default | Layers treated as ground |
| `m_OrientToGround` (Orient To Ground) | true | Tilt to the surface; **disable for humanoids** |
| `DebrisTag` | `Stair` | Tag small steps/debris for better detection |
| `SlopeLimit` | 50 | Max walkable angle; above it the animal slides/stops |
| `slideThreshold` / `slideAmount` / `slideDamp` | 10 / 0.5 / 15 | Slide start before the limit, push strength, smoothing |
| `AlignPosLerp` / `AlignPosDelta` / `AlignRotLerp` / `AlignRotDelta` | 15 / 2.5 / 15 / 2.5 | Snap smoothing |
| `rayCastRadius` (RayCast Radius) | 0.05 | Ray thickness |
| `useSphereCastAlign` (Use SphereCast) | false | SphereCast instead of thin raycasts (ledge lips, grates) |
| `AlignCycle` | 1 | Raycast every N frames (performance) |

Pivots (`List<MPivots> pivots`, class `MPivots` in `MPivot.cs`: `name`, `position`, `World(Transform)`): the ones named `Hip` and `Chest` (case-insensitive) drive ground detection. Chest-only animals use the chest ray as main; bipeds usually keep only Hip. `Water` is used by swim states. `GroundSpeedChanger` (`Malbers/Animal Controller/Ground Speed Changer`) on a floor collider overrides slide values and adds speed (ice, mud).

## Speed Sets (`MSpeedSet`) and speeds (`MSpeed`)

A State collects every Speed Set whose `States` list contains its StateID (or uses its own `State.SpeedSets` if it has any), sorts them so sets **with** a `Stances` list come first, and picks the first one that matches the current stance. A set with an empty `Stances` list matches every stance, so it is the fallback; while the stance ID is `0` (Default) **only** sets with an empty `Stances` list are considered (e.g. `Ground` for Default, `Crouch` set for the Crouch stance). If nothing matches, the state gets a one-speed custom set named after the state (`CustomSpeed = true`). The set is re-evaluated on every state and stance change.

`MSpeedSet` fields: `name`, `StartVerticalIndex` (1-based start), `TopIndex` (max with SpeedUp), `m_SprintIndex` (default 10, clamped to the list), `m_LockIndex`/`m_LockSpeed`, `m_RootMotionPos`/`m_RootMotionRot` (1), `BackSpeedMult` (0.5), `PitchLerpOn`/`PitchLerpOff`/`BankLerp` (10), `UpDownMult` (1), `states`, `stances`, `Speeds`.

`MSpeed` (struct) fields: `name`, `Vertical` (value sent to the Animator `Vertical` at full input: Walk 1, Trot 2, Run 3...), `position` (extra units/s), `lerpPosition`, `lerpPosAnim`, `rotation`, `lerpRotAnim`, `animator` (Animator speed multiplier), `lerpAnimator`, `strafeSpeed`, `lerpStrafe`. `MSpeed.Default = new MSpeed("Default", 1, 4, 4)`.

Sprint: `Sprint` is true only when `UseSprintState` (state allows it) && sprint input && `Can Sprint` && the set is not locked && `MovementDetected`; it uses the set's `SprintIndex` speed.

`SpeedModifierVar` asset (`Assets ▸ Create ▸ Malbers Animations ▸ Modifier ▸ Speeds ▸ New Speed Modifier`) replaces/adds a speed on a named set from a UnityEvent.

## Zones

Both need a trigger collider and detect characters on `Layer` (default layer 20 Animal), optional Malbers `Tags` filter, and conditions (`Conditions2`).

| Component | Menu | Use |
|---|---|---|
| `Zone2` | `Malbers/Animal Controller/Zone2 (Reaction Zone)`, or `GameObject ▸ Malbers Animations ▸ Create New Zone` | The current zone. No type switch: what it does is composed from reactions (`Reaction2`) — `StateReaction`, `ModeReaction`, `StanceReaction`, `ZoneForceReaction`... See below |
| `Zone` | `Malbers/Animal Controller/Zone` | Legacy typed zone, still works. Preset types `ZoneType { Mode, State, Stance, Force, ReactionsOnly }`. State actions `StateAction { Activate, AllowExit, ForceActivate, Enable, Disable, SetExitStatus, None }`, stance actions `StanceAction { Activate, Exit, None }`. `automatic` (activate on enter) else call `animal.Zone_Activate()` (e.g. from an Interact input). `Limit`, `DisableAfterUsed`, `Angle`, `Weight`, `ForceMode`, `m_abilityStatus`, Force settings (`Force`, `EnterAcceleration`, `ExitDrag`, `LimitForce`, `ForceAirControl`). Convert with the migrator (below) |

While inside, `animal.Zone`/`InZone` are set and every State receives `OnAnimalEnterZone`/`OnAnimalExitZone`. Reactions and conditions themselves: `malbers-ac-events-scriptables`.

### Zone2 fields

| Field | Default | Meaning |
|---|---|---|
| `automatic` | true | Activate as soon as the animal enters. Off = activate with `animal.Zone_Activate()` (Interact input), `zone.ActivateZone(animal)`, or the Input Mode |
| `zoneID` | -1 | Free id to recognise the zone from the animal (`ZoneID`; on a Mode zone `ZoneID` is the Input Mode's id) |
| `EnterReaction` / `ExitReaction` | — | Run on the animal when it enters / fully exits the trigger. Every entry runs |
| `ActivationReaction` | — | Runs when the zone activates; this is where the State/Mode/Stance is applied. The zone counts as activated only if **every** reaction succeeds; the first one that fails stops the rest |
| `FailedReaction` | — | Runs when the activation fails (Limit reached or an Activation Reaction failed). Automatic zones run it once per attempt, not on every retry |
| `conditions` | — | `Conditions2` gate; Dynamic Target = the entering animal |
| `InputMode` / `InputAbility` / `PrepareModeZone` | none / -99 / true | With an Input Mode, pressing **that Mode's input** inside the zone activates the zone instead of the Mode (`IsMode`). `InputAbility` -99 = any ability. `PrepareModeZone`: entering a non-automatic zone sets the Mode's Active Ability Index to `InputAbility`. The animal must have that Mode or the zone never activates |
| `Limit` | -1 | Max animals using the zone at once (negative = no limit) |
| `Weight` (label `Probability`) | 1 | Chance to activate |
| `Angle` / `DoubleSide` / `Flip` | 360 / false / false | Only activate when the animal's forward is within this angle of the zone's forward, coming from the entry side (`Flip` swaps the side, `DoubleSide` allows both). 0 or 360 = ignored |
| `BoneOnly` / `BoneName` | false / `Head` | Only colliders with that name count |
| `DisableAfterUsed` / `DisableDelay` / `RemoveAnimalOnActive` | false / 0 / false | One-shot zones; `RemoveAnimalOnActive` makes the animal exit and re-enter to use it again |
| `Layer` / `m_Tags` / `ZoneCollider` | Animal / — / first collider | Detection filter and trigger |
| `OnEnter` / `OnExit` / `OnZoneActivation` / `OnZoneFailed` | | `AnimalEvent`s |

API: `bool ActivateZone(MAnimal animal)` (true when it activated), `void ActivateZone()` (every animal inside), `HashSet<MAnimal> AnimalsInZone` / `AnimalsUsingZone`, `static List<Zone2> Zones`, `ZoneType Type` (deduced from the Input Mode and the first Activation Reaction; `IsState` / `IsStance` likewise).

Rules:
- Gate order (`CanActivateZone`): animal has the Input Mode → Probability → Limit → `conditions` → Angle; then the Activation Reaction. Only a reached Limit or a failed Activation Reaction counts as "failed" (`OnZoneFailed` + `FailedReaction`); the other gates just return false.
- An **automatic** zone whose activation fails keeps retrying every frame while the animal stays inside (so a zone that waits for a condition activates the moment it becomes true). Consequence: on an automatic zone a `Probability` under 1 is re-rolled every frame, so it only delays the activation — use a non-automatic zone for a real chance.
- Animals that are `Sleep`, disabled, or whose Rigidbody is **kinematic** are ignored on enter (e.g. a character inside a Timeline with `Kinematic Timeline` on).
- Inspector: tabs `General` / `Events`; `Automatic`, `Trigger` (the collider), `Tags`, `Global Conditions`, `Probability`; events `On Animal Enter Zone`, `On Animal Exit Zone`, `On Zone Active`, `On Zone Failed`. `debug` logs `[Enter Animal]`, `[Zone Activate]`, `[Zone Failed]`, `[Zone Failed to activate] -> Probability/Limit`.
- Push zones: add a `ZoneForceReaction` (`Malbers/Animal/Zone Force` in the reaction `+` menu) with `action = Enter` on the Activation Reaction and another with `action = Exit` on the Exit Reaction. Fields: `Direction`, `Force` (10), `EnterAcceleration` (2), `LimitForce` (8), `ForceGrounded`, `ForceAirControl` (true), `ExitDrag` (4).

### Zone → Zone2 migration

`Tools ▸ Malbers Animations ▸ Editor ▸ Zone to Zone2 Migrator` (whole folder: `Scan (Dry Run)` then `Migrate`; or `Scan Selected` / `Migrate Selected`), `GameObject ▸ Malbers Animations ▸ Migrate Zones to Zone2` (selected scene objects and children), or `Migrate to Zone2` on a `Zone` component's context menu. Read the dry-run log first: it lists what each zone becomes and any warning. The folder `Migrate` removes the old `Zone` components and **cannot be undone** (use version control); the selection and context-menu forms register Undo.

## Trigger Proxy detection

`TriggerProxy` (`Malbers/Utilities/Colliders/Trigger Proxy`) is the generic trigger relay (Layer + Tags filter, Enter/Exit/Stay events and reactions). Its `Detection` setting:

| Mode | Behaviour |
|---|---|
| `PhysicsTrigger` | Default. Normal `OnTriggerEnter/Exit` messages |
| `IntervalQuery` | The trigger collider is turned off and the area is checked every `queryInterval` (0.2 s). Much cheaper for large sensor areas (Lock On, enemy search) when many characters are around. Limits: Sphere/Box/Capsule colliders only; Enter/Exit can arrive up to one interval late; other scripts on the same GameObject stop receiving `OnTrigger` messages; do not use it for hit detection |

## Respawners

| Component | Menu | Notes |
|---|---|---|
| `MRespawner` | `Malbers/Animal Controller/Respawner` | `player` (prefab = instantiate a new one, scene object = reset it), `PlayerTag` (Malbers `Tag`, used to find the player when none is assigned), `RespawnState`, `RespawnTime` (4), `DestroyAfterRespawn`, `m_DontDestroyOnLoad`, `RestartScene`, `OnRespawned`. Works with `MCheckPoint` (`Malbers/Animal Controller/Check Point`; `SetCheckPoint`, `SetRespawnPoint`). Methods: `Respawn()`, `Respawn(float delay)`, `DelayRespawn()`, `OnCharacterDead(int StateID)`, `SetPlayer(GameObject)`, `ResetRespawner(GameObject newPlayer)` (a live scene player, e.g. after a character swap, is adopted where it stands: no teleport, only its death is tracked), `IsPlayer(GameObject)`. Warnings: `[Respawner] There's no Player assigned and no GameObject with the Tag [...] was found in the scene...` → add a `Tags` component with the Player Tag; `[Respawner] The assigned Player [...] is inactive...` → it falls back to the Tag search |
| `MRespawnerNPC` | `Malbers/Animal Controller/Respawner NPC` | Same idea for a non-player animal: `NPC` (MAnimal prefab to spawn), `RespawnState`, `RespawnTime` (10), `DestroyAfterRespawn` (true), `OnRespawned`; `OnCharacterDead(int StateID)` |
| `SimpleRespawner` | `Malbers/Animal Controller/Simple Respawner` | `animal`, `DeathID`, `RespawnState`, `RespawnTime`; `OnCharacterDead(int state)` |

Death, stats and damage flows: `malbers-ac-damage-stats`.
