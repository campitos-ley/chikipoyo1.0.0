# Built-in States

Every `State` subclass shipped with AC 1.5.x lives in `Assets/Malbers Animations/Common/Scripts/Animal Controller/States/`. The `+` menu path is the class's `[AddTypeMenu]`. Example assets: `Assets/Malbers Animations/Animal Controller/Human/States/` (Human) and `Animal Controller/Wolf Lite/States/` (quadruped).

Defaults below come from each class's field initializers and `Reset()`; the demo assets may use other values. Read the live asset before changing it.

## Catalogue

| Class (`+` menu) | StateID (ID) | Activation | Exits when | Key fields (State tab) |
|---|---|---|---|---|
| `Idle` (Ground/Idle) | Idle 0 | Automatic: grounded, no movement input. If the animal has no Locomotion, only grounded | Any other state takes over (activates with `CanExit` already true) | none. `Reset Last State` on by default |
| `Locomotion` (Ground/Locomotion) | Locomotion 1 | Automatic: grounded and moving (or just grounded if there is no Idle) | Another state takes over | `Fall Ray Backwards`, `Reset Inertia`, `Wall Stop` + `Stop Layer` + `Wall Stop Profiles`, `Anti Fall` (for animals without Fall). Enter Tag `StartLocomotion` |
| `Fall` (Air/Fall) | Fall 3 | Automatic: fall ray from the main pivot finds no ground within `Pivot_Multiplier × Length Multiplier` | Ground is found again | `Air Control`, `Air Rotation`, `Air Movement`, `Air Smooth`, `Offset`, `Move Multiplier`, `Check Front Obstacle`, `Length Multiplier`, `Blend Fall` + `Lower Blend Distance` (drives `StateFloat`), `Affect Stat` + `Fall Min Distance` (5) / `Fall Max Distance` (15) for fall damage, `Land Status` (distance → Exit Status), `Stuck Animal`, `Push Forward`, `Keep Inertia On Platforms` |
| `Jump` (Jump/Root Motion Jump) | Jump 2 | Input `Jump` | `Jump End` tag / profile exit time / falling | `Jump Pressed`, `Forward Pressed`, `Air Control`, `Air Rotation`, `Jumps` (multi-jump), `Coyote Time`, `Reset Jump` states, `Jump Profiles` (per vertical speed: height, fall time, cliff land...). Enter/Exit Tag `JumpStart` / `JumpEnd` and `Can Transition To Itself` are forced on in `AwakeState`. Sleeps from Fall, Fly and the Action/Attack1 Modes |
| `JumpBasic` (Jump/Basic Jump) | Jump 2 | Input `Jump` | Jump time ends, ground hit, or forced to Fall | `Air Rotation`, `Air Movement`, `Air Smooth`, `Keep Up Inertia`, `Keep Platform Inertia`, `Jumps`, `Double Jump Time`, `Jump Interrupt Ray`, `Jump Pressed Lerp`, `Coyote Time`, `Reset Jump`, `Profiles` (height, duration, gravity, air control, wait for animation), `Multiple Jumps`. Physics jump, used by the Human (`Human Jump v2`) |
| `Swim` (Water/Swim) | Swim 4 | Automatic: water found on `Water Layer` (default layer 4, Water) and the pivot is below the surface | Out of water or near ground (`[Allow Exit] No Longer in water`) | `Water Layer`, `Hit Transform` / `water Transform` names, `Up Search`, `Keep Inertia`, `Height Mult`, `On Touched Water Enter/Exit` reactions. Enter/Exit Cooldown 1 s, `Ignore Lower States` |
| `SwimUnderwater` (Water/Swim UnderWater) | UnderWater 5 | Automatic: while Swim is active (or in water) and down input is pressed. Requires a Swim state on the animal | Surfacing (back to Locomotion/Swim) or sprinting up out of the water (`Allow Fall On Exit` forces Fall) | `Bank`, `Ylimit`, `Enter Water Drag`, `Allow Fall On Exit`. Free Movement on |
| `Fly` (Air/Fly) | Fly 6 | Input `Fly` (or `State_Activate`) | Input released/toggled off, or lands (`Can Land` + `Land On` layers) | `Bank`, `Pitch Limit`, `Max Fly Height`, `Inertia Lerp`, `Impulse` + `Impulse Time` + curve (take-off), `Can Land`, `Land On`, `Land Multiplier`, `Avoid Surface` (water), `Flap Speed` / `Glide Speed`, `Glide Only`, `Auto Glide`, `Gravity Drag`, `Down Acceleration`, `Bone Blocking Landing`. Enter Tag `TakeOff` |
| `Glide` (Air/Glide) | Glide 11 | Input `Glide`, above `Start Height` | Input released, or ground near | `Gravity Drag`, `Start Height`, `Bank`, `Pitch Limit`, `Inertia Lerp`, `Use Camera Input`, `Land On`, `Check Land Distance`, `Land Distance`, `Lower Blend Distance`. Overrides `InputValue` to exit on release |
| `Climb` (Climb/Free Climb) | Climb 7 | Input (when `Enter Input` is set; the climb ray must hit), or automatically when `Automatic` and pushing forward, or while one of `Automatic By State` is active | Reaches a ledge, the ground, or loses the wall | `Climb Layer`, `Surface` (PhysicsMaterial the wall collider must use; default `Common/Physic Materials/Climbable`), `Automatic`, `Disable Main Collider`, `No Horizontal`, `Straigth Wall`, `Climb Chest Height` / `Climb Hip Height` (local Y of the two ray pivots), `Climb Ray Length`, `Sprint Climb Ray Length`, `Climb Ray Length Override`, `Wall Distance`, `Align Smoothness`, `Ground Distance` |
| `LedgeGrab` (Climb/Ledge Grab) | LedgeGrab 8 | Input `Jump` near a ledge, `Automatic`, or `Automatic By State` | Climb-up animation finishes / drop | `Ledge Layer`, `Ledge Tags`, `Automatic`, `Automatic By State`, `Kinematic`, `Disable Main Collider`, `Wall Front Angle`, `Min Terrain Angle`, `Hit Transform`, `Update Hit Transform UI`, `Profiles` (ledge heights → animations) |
| `Ladder` (Human/Ladder) | Ladder 14 | Input while an `MLadder` is focused by the character's `MInteractor` (or found through a Zone) | Top or bottom step reached (`Top Exit Step`, `Bottom Exit Step`) | `Climb Layer`, `Ladder Distance`, IK goal names (`IKGoalRightHand`...), `Hit Transform`, Enter/Exit status ints (`Bottom Enter` 1, `Top Enter` 2, `Middle Enter` 3...), `Top Align Time`, `Check Ceiling`, `Reposition On Idle`. Needs the `MLadder` component on the ladder (example prefab `Common/Scripts/Animal Controller/States/Ladder/Ladder.prefab`) |
| `Slide` (Ground/Slide) | Slide 9 | Automatic: on a `Ground Speed Changer` with Slide enabled and facing down-slope; or `Auto Slope` on any slope between `Enter Angle Slope` and `Enter Max Angle Slope`. Also checked on platform change | Speed below `Exit Speed`, slope above `Exit Slope Angle Fall` (→ Fall), flat ground for `Exit Wait Time` | `Tags`, `Orient Lerp`, `Min Slope Angle`, `Ignore Rotation`, `Rotation Angle`, `Side Movement`, `Auto Slope`, `Facing Angle Slope`. Remaps input; keeps forward movement |
| `WallRun` (WallRun/Wall Run Horizontal) | WallRun 12 | Input (or `Automatic`) with a wall left/right on `Layer` whose Unity tag is `Wall Tag` (default `WallRun`; empty = any) | `Duration` (3 s), wall lost, input released (`Input Pressed`) | `Automatic`, `Input Pressed`, `Center`, `Wall Check`, `Wall Distance`, `Start Height`, `Layer`, `Wall Tag`, `Align Lerp`, `Rotation Lerp`, `Bank`, `Exit Angle`, `Push States`, `Gravity Push`, `Up Drag`. Sleeps from Idle/Locomotion; Enter Status 1 = right wall, -1 = left |
| `WallRunVertical` (WallRun/Wall Run Vertical) | WallRunVertical 15 | `Automatic` (default on) facing a wall within `Wall Face Angle`; Input `Sprint` by default | Wall lost after `Exit Delay`, angle over `Wall Limit Angle` | `Wall Tag`, `Wall Check`, `Wall Distance`, `Center`, `Wall Layer`, `Wall Face Angle`, `Wall Limit Angle`, `Use Rotator` (no dedicated animations), `Align Smoothness`, `Side Movement`, `Exit Delay` |
| `RailGrind` (Ground/Rail Grind) | RailGrind 17 (Addons) | Automatic: the character's `MPathConstraint` is on an `MPath` whose `Activate State` is RailGrind, or a rail is found below while falling | Path end / jump | `Stand Speed Index`, `Fast Speed Index`, `Max Speed`, `Downhill Acceleration`, `Uphill Deceleration`, `Slope Friction`, `Curve Look Ahead`, `Curve Lean Angle`, `Use Camera Input`. Needs `Malbers/Animal Controller/Path Constraint` on the character and `Malbers/Animal Controller/Path` rails; demo scene in `Animal Controller/0 - Addons/Railgrind/` |
| `Zipline` (Air/Zipline) | ZipLine 16 (Addons) | Automatic: the character's `MPathConstraint` is on an `MPath` whose `Activate State` is ZipLine; or `Enter Input` pressed next to one | Line end or `Exit Input` (→ Fall), feet reach the ground (`Exit On Ground` → Locomotion), Jump (higher priority) | `Slow Speed Index`, `Fast Speed Index`, `Max Speed`, `Keep Entry Speed`, `Downhill Acceleration`, `Uphill Deceleration`, `Slope Friction`, `Slide Back On Stall`, `Low Ground Distance` / `High Ground Distance` / `Ground Blend Smooth` (drive `StateFloat`: legs tucked vs hanging), `Ground Exit Distance`, `Left Hand Target` / `Right Hand Target` (IK Manager global targets placed on the line), `Use Camera Input`. Needs a Path Constraint on the character with a Tag Profile for the line's Tag; demo scenes in `Animal Controller/0 - Addons/Zipline/` and `Railgrind/` |
| `Death` (Death/Death (Animation)) | Death 10 | Programmatic only: `State_Activate(Death)`. Stats context menu `Connect/Health Empty to Death State` wires Health ▸ On Stat Empty to it | Never (Persistent). Revival is a respawner's job (`malbers-ac-damage-stats`) | `Disable All Components`, `Disable Main Collider`, `Disable Internal Colliders`, `Is Kinematic`, `Delay Frames` (2), `Rigidbody Drag`, `Rigidbody Angular Drag`, `Disable Animal` + `Disable Animal Time` (5 s). `No Modes`, Persistent, Lock Input, Lock Movement |
| `RagdollDeath` (Death/Ragdoll Replace) | Death 10 | Same as Death | Never | `Ragdoll Prefab` (spawned in place of the character), `Drag`, `Angular Drag`, `Solver Iterations`, `Max Angular Velocity`, `Hit Force Multiplier`, `Delay Frames`, `Destroy Animal`. Uses the same Death ID: add Death **or** RagdollDeath, not both |

`Jump` and `JumpBasic` share the Jump ID, as do `Death` and `RagdollDeath`: a character carries one of each pair. The Ragdoll StateID (13) exists for Animator/ID use; no shipped class uses it as `StateIDName`.

## Which one to copy for a new state

Copy the class source into a new file (new class name, new `StateIDName`, new StateID) inside `Common/Scripts/`; do not edit the shipped file, updates overwrite it. Copying a class does not copy its animations: check the clips the user has against what that state's Animator layout needs ([animation-sets.md](animation-sets.md)) before choosing.

| You want | Start from | Why |
|---|---|---|
| Timed burst on the ground (dash, roll-as-state, slide kick) | `templates/Dash.cs.txt` | Input, additive movement, three exits |
| Grounded variant with different rules (crawl, balance beam, carry heavy) | `Locomotion` | Grounded modifier, wall stop, speed sets |
| Airborne with gravity (hover-jump, parachute, knock-back arc) | `Fall` or `JumpBasic` | Ground ray, air control, landing exit status |
| Air/water 3D movement (swim in fluid, jetpack, zero-G) | `Fly` or `SwimUnderwater` | Free Movement, pitch/bank, rotator |
| Toggle-by-button with release-to-exit | `Glide` | `InputValue` setter override, start height check |
| Surface-attached movement (monkey bars, wall crawl, cling) | `Climb` or `WallRunVertical` | Custom Rotation, wall rays, alignment |
| Movement along authored geometry (zipline, rope, rail) | `RailGrind` (on top of a spline), `Zipline` (hanging from a spline, hand IK) or `Ladder` (discrete steps + IK) | Path/interactable driven activation |
| Slope- or surface-triggered (ice, mud, conveyor) | `Slide` | `OnPlatformChanged` activation, input remap |
| One-way terminal state (petrified, captured, KO) | `Death` | Persistent, locks, disables components |

Anything that plays **on top of** the current state (attacks, emotes, dodges, interactions) is a Mode, not a State: `malbers-ac-modes`.

## Tweaking built-ins without code

Ray lengths, pivots and distances drawn as gizmos can be dragged in the Scene View: select the character (or the state asset, then set `Preview Animal`), open the state's inspector and turn on `Edit Handles` (Edit Mode only). Fall, Fly, Climb, Ladder and most other built-ins have handles.

| Goal | Where |
|---|---|
| Stop swimming/jumping while attacking | Target state ▸ Limits ▸ `Sleep From Mode` ▸ add the Attack ModeID |
| Jump only from the ground states | Jump ▸ Limits ▸ `Sleep From State` (Include: Fall, Fly...) or Exclude mode with Idle/Locomotion |
| Glide only once per airtime | Glide ▸ Limits ▸ `Reset From` ▸ Idle, Locomotion |
| Let the current state finish before the new one (e.g. Ladder after LedgeGrab) | New state ▸ Limits ▸ `Queue From` |
| No attacks while climbing | Climb ▸ Limits ▸ `No Modes` |
| Crouch stance must not jump | Jump ▸ Limits ▸ `Sleep From Stance` |
| Re-trigger delay | General ▸ `Enter Cooldown` |
| Commit to a state for a minimum time | General ▸ `Exit Cooldown` |
| Auto-exit after N seconds | General ▸ `Duration` |
| Different key | General ▸ `Enter Input` must match an input name on the character's input component (`malbers-ac-core`) |
| Different animation set for the same state | General ▸ `State Profile` + `StateProfile` Animator int |
| Smaller collider while in the state | General ▸ `Override Capsule` (MAnimal `CC` button copies the current capsule) |
| Root motion / gravity / grounding in a state | Tags ▸ `Tag [<ID>]` flags (see `AnimalModifier` in state-api.md) |
| Different speeds in a state | Speeds tab, or MAnimal ▸ Speeds ▸ the set whose States list has the ID (`malbers-ac-modes` covers Speed Sets) |
| Disable a state for one character | Untick the row's toggle on the MAnimal list (per character), or `State_Disable(ID)` at runtime |
| Replace a state at runtime (Glide wings vs umbrella) | `animal.State_Replace(stateAsset)`; demo `Animal Controller/1 - Demos/-- 01 Main Demos --/9 - Replace States At Runtime` |
