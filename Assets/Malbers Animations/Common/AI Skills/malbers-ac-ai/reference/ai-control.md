# MAnimalAIControl — reference

`MalbersAnimations.Controller.AI.MAnimalAIControl : MonoBehaviour, IAIControl, IAnimatorListener`

- **File:** `Assets/Malbers Animations/Common/Scripts/Animal Controller/MAnimalAIControl.cs`
- **Add Component:** `Malbers/Animal Controller/AI/AI Control`
- **Inspector tabs:** **General | Events | Debug**

Code outside the Brain should use the interface `IAIControl` (in `Core/Interfaces/IAIControl.cs`). The Brain, Mount, PointClick and MAIAnimalLink all talk to the AI through it.

## How it moves the animal

The NavMeshAgent **never moves or rotates anything**. `SetAgent()` runs in Awake and forces these settings on the agent:

| Agent property | Forced value | Why |
|---|---|---|
| `updatePosition` / `updateRotation` | false | The Animal Controller moves the character with root motion or its own speeds. |
| `speed` | 1 | Only needed so `desiredVelocity` is not zero. |
| `angularSpeed`, `acceleration` | 0 | Not used. |
| `autoBraking` | false | Braking is done with Slowing Distance instead. |
| `autoTraverseOffMeshLink` | false | Links are crossed by animation (see Off-mesh links). |
| `stoppingDistance` | Self Radius | Overwritten again on every new target. |

**Every frame (`Update → Updating()`):**

1. `ResetAgentPosition()` snaps the agent child back to its local offset and writes `Agent.nextPosition` from the transform.
2. If the AI is waiting at a waypoint, or is on an off-mesh link, it stops there.
3. `CheckMovingTarget()` runs every **Update Agent** seconds (`UpdateAI`). If the target moved, it recomputes the destination.
4. **Free Move** (Fly, Swim, or any State with General ▸ Free Movement): the agent is off and the AI steers in a straight line to `DestinationPosition` (`FreeMovement()`). There is no obstacle avoidance.
5. **Otherwise** (`UpdateAgent()`):
   - Reads `Agent.remainingDistance`.
   - Handles a partial path. When the remaining distance is Infinity, it uses the straight-line distance to the path end instead.
   - Checks arrival, then off-mesh links.
   - Otherwise sets `AIDirection = desiredVelocity.normalized` and calls `animal.Move(AIDirection * SlowMultiplier)`.

Other rules:

- **Speed** comes from the Animal's active **Speed Set**. The NavMeshAgent speed field in the inspector does nothing.
- **Slowing:** `SlowMultiplier = max(Remaining / SlowingDistance, Slowing Limit)` while the remaining distance is inside the slowing distance. It applies only when the slowing distance is larger than the stopping distance.
- **Awake** sets `animal.UseSmoothVertical = true`, which the slowing depends on.
- **Distances are scaled** by the Animal's Scale Factor when **Use Scale** is on.

## Inspector — General tab

| Foldout | Label (field) | Default | Notes |
|---|---|---|---|
| Targets | Target (`target`) | — | Initial target. `StartAI()` calls `SetTarget(target)` one frame after OnEnable. |
| | Next Target (`nextTarget`) | — | Filled from the waypoint automatically. |
| | Clear Target On Disable | true | |
| | Interrupt Mode On Target | true | A new target calls `Mode_Interrupt()` if a Mode is playing. |
| | Force Stop Mode On Target | true | Otherwise `Mode_Stop(true)`. Only one of the two runs. |
| Input Source | Disable Input AI On (`DisableInputAIOn`) | true | On enable, disables the animal's `InputSource` (MInputLink / MalbersInput) so player input and AI do not fight. |
| | Enable Input AI Off (`EnableInputAIOff`) | true | On disable, re-enables the input and resets movement. |
| AI Parameters | Update Agent (`UpdateAI`) | 0.2 | Seconds between moving-target checks. 0 = every frame. |
| | Stopping Distance (`stoppingDistance`) | 0.6 | Used when the target has **no** `IAITarget`. Otherwise the target's own radius wins. |
| | Self Radius (`selfRadius`) | 0.5 | Added to every stopping and slowing distance. If the animal itself has an `AITarget`, its radius is used instead. |
| | Slowing Distance (`slowingDistance`) | 1 | |
| | Point Stop Distance (`PointStoppingDistance`) | 0.6 | Stopping distance used by `SetDestination()`, which has no target. |
| | Stop On Target Too High | true | Stops if the destination cannot be projected onto the NavMesh within Target Height. |
| | Use Scale | true | |
| | Target Height (`targetHeight`) | 5 | Height searched when projecting the destination (`NavMesh.SamplePosition`). 0 disables the check. |
| | Look At Offset (`LookAtOffset`) | 1 | Above 0 = rotate in place towards the target after arriving. 0 disables it. |
| | Look At Start Angle / Look At Stop Angle | 4° / 1.5° | Hysteresis for the arrival rotation. Stop must stay below Start (OnValidate enforces it). |
| | Slowing Limit (`slowingLimit`) | 0.3 | Minimum SlowMultiplier. |
| | Wait Time Mult (`waitTimeMult`) | 1 | Multiplies waypoint wait times. 0 = no wait: the AI goes straight to the next waypoint. Negative values count as 0. |
| Auto Validate Destination | Auto Validate Destination | false | Samples the NavMesh around an off-mesh destination before `SetDestination`. |
| | Start Validation Movement Range | 2 | The first search radius. Each attempt grows it linearly. |
| | Max Num Validation Iterations | 4 | |
| References | Air Destination State | `Fly` (set by Reset) | State activated when the target is an **Air** waypoint and the animal has Fly. |
| | Animal (`animal`) | auto | |
| | Agent (`AgentTransform`) | auto | The **child** Transform that holds the NavMeshAgent. |
| | Stop Agent On (`stopAgentOn`, IDList<StateID>) | Fall, Jump, Fly, Climb (component Reset) | In these States the agent is disabled and the path reset. The Animal Controller moves on its own until it leaves the State. Right-click ▸ **Set Default** restores the list. |

Inspector errors to look for:

- "The NavMesh Agent needs to be attached to a child gameObject. It cannot be in the same gameObject as the Animal Controller"
- "There's no Agent found on the hierarchy on this gameobject ..."

## Events tab

| Label | Field | Type | Fired |
|---|---|---|---|
| On Enabled / On Disabled | `OnEnabled` / `OnDisabled` | UnityEvent | Component enable and disable. |
| On Position Arrived | `OnTargetPositionArrived` | Vector3Event | Every arrival, with or without a target. |
| On Target Arrived | `OnTargetArrived` | TransformEvent | Arrival at a **Target** Transform (`DestinationIsTarget` is true). It does not fire for `SetDestination` points, even while a Target is kept (Flee, Keep Distance, Circle Around), or for failed partial-path arrivals. |
| On New Target Set | `OnTargetSet` | TransformEvent | Every `SetTarget`, including null. |

`IAIControl.TargetSet` and `IAIControl.OnArrived` expose the last two. The Brain subscribes to them.

## Debug tab

- **Toggles:**
  - **Console** (`debug`): logs prefixed `[<Animal> AI]`.
  - **Gizmos** (`debugGizmos`): path corners (yellow), AIDirection arrow, stop/slow discs.
  - **In-Game Log** (`debugStatus`): a status box drawn above the animal in the Scene view while the AI Control is selected.
- **Live values in Play Mode:**
  - Target, Next Target, Destination, AI Direction.
  - Stop, Slow and Remaining distance, Slow Multiplier, Targeter Index, and an arrival progress bar.
  - Flags: Target is Moving, Target is AITarget, Target is WayPoint, Target Too High, Waiting on Target, Targeter, LookAt Target, Auto Next Target, Update Destination, AI is Moving, Is On Mode, Free Move, In OffMesh Link, Waiting, Has Arrived, Active Agent, Agent in NavMesh, Agent in OffMesh, Agent Path Pending.
  - Agent Path Status (Complete / Partial / Invalid), Agent Corners, Agent Speed.
- **Warnings:** "The NavMesh Agent is disabled" / "The NavMesh Agent is not on the NavMesh. It cannot calculate a path".

Console lines worth recognising (with Console on):

| Log text (inside `[<Animal> AI]`) | Meaning |
|---|---|
| `New Target [X] → (pos). Move = [True] IsAiTarget True` | SetTarget accepted. |
| `is travelling to Target: [X]` / `is travelling to: (pos)` | A path was requested. |
| `has arrived to: X → (pos)` | Arrival. Target events fire next. |
| `[Agent Path Status: PathPartial]. Force Stop. Checking Next Target` | Unreachable destination. It stopped at the end of the walkable part. |
| `Target too High!: (pos). Stopping` | No NavMesh within Target Height below the target. |
| `[Stopped]. Agent Disabled` | `Stop()` was called. |
| `There's no Next Target` | A waypoint chain ended. |
| `is waiting 2.35 seconds to go to [WP]` | Waypoint wait. |
| `is on a [OffmeshLink Animal Link] -> [name]` / `is on a [OffmeshLink Zone] -> [name]` / `is On a [OffmeshLink] -> [Jump]` / `-> [Climb]` / `-> [Fly]` / `-> [LinkTypeJumpAcross]` / `is On a [NavMeshLink] -> [Walk Across] -> name` / `is On a [Undefined or NavMeshLink]` | Off-mesh handling branch. |
| `Exit Undefined OffMeshLink` / `Complete [OffmeshLink]` | A walked-across link ended / the link was completed and the path resumed. |
| `Input Move Disabled` / `Input Move Enabled` | Input source toggled. |

This warning is always printed, even with Console off: `The Nav Mesh Agent needs to be attached to a child Gameobject, not in the same gameObject as the Animal Component`.

## Public API (verified)

**Targets and destinations:**

| Member | Notes |
|---|---|
| `void SetTarget(Transform target, bool move)` | The core call. It resolves `IAITarget` (the closest one if the target has several), `IAITargeterTarget` (slot limit), `IInteractable`, `IWayPoint` (fills NextTarget) and the Air target. When `move` is true it resets the arrival state, takes the stopping and slowing distances from the target, calculates the path and interrupts or stops a playing Mode. `SetTarget(null, true)` stops. |
| `SetTarget(Transform)` / `SetTarget(GameObject)` / `SetTarget(GameObject, bool)` | Overloads. The single-argument forms move. |
| `SetTargetOnly(Transform)` / `SetTargetOnly(GameObject)` | Assign without moving. |
| `ClearTarget()` | `SetTarget(null, false)`. Releases the targeter slot. |
| `NullTarget()` | Just `target = null`. |
| `SetDestination(Vector3)` / `SetDestination(Vector3, bool move)` / `SetDestination(Vector3Var)` | Go to a point with no target. Turns `LookAtTargetOnArrival` off and uses Point Stop Distance. **It ignores a point closer than Stopping Distance to the current destination.** |
| `SetDestinationClearTarget(Vector3)` | Clears the target first. |
| `SetNextTarget(GameObject)` / `MovetoNextTarget()` | Waypoint chaining. `MovetoNextTarget` waits `WaitTime × WaitTimeMult` on waypoints. |
| `Stop()` | Disables the agent, zeroes the direction, sets the destination to the null sentinel and calls `animal.StopMoving()`. |
| `StopWait()` | Cancels a waypoint wait. |
| `SetActive(bool)` | Enables or disables the component. |
| `ResetStoppingDistance()` / `ResetSlowingDistance()` | Back to the default values. |
| `CalculatePath()` / `Move()` / `CompleteOffMeshLink()` / `ValidateAgent()` / `StartAI()` | Lower level. Virtual. |
| `GetTargetPosition()` | The AI Target center (per targeter slot), or the target position. |
| `TryValidateDestination(range, iterations, areaMask, dest, out valid)` | NavMesh sampling helper. |

**Properties:**

- Location: `Target`, `NextTarget`, `DestinationPosition`, `HasDestination`, `AIDirection`.
- Distances: `RemainingDistance`, `StoppingDistance`, `CurrentStoppingDistance`, `CurrentSlowingDistance`, `SlowMultiplier`, `SelfRadius`.
- Status: `HasArrived`, `IsMoving`, `IsWaiting` (read-only from other assemblies), `IsWaitingOnTarget`, `TargetIsMoving`, `TargetTooHigh`, `FreeMove`, `InOffMeshLink`, `ActiveAgent`, `AIReady`, `IsOnMode`, `TargeterOn`, `StateIsBlockingAgent`.
- `DestinationIsTarget` (read-only): true when the destination is the Target's position, false when it is a point from `SetDestination` (the Target may still be kept). Target arrival (`OnTargetArrived`, the target's `TargetArrived`, auto next target) only happens while it is true.
- Behaviour switches: `AutoNextTarget`, `LookAtTargetOnArrival`, `UpdateDestinationPosition`.
- Target type: `IsAITarget`, `IsWayPoint`, `ITargeter`.
- References: `Agent`, `AgentTransform`, `Transform`, `Owner`, `WaitTimeMult`.

**Defaults changed by the Brain:**

- In Awake: `LookAtTargetOnArrival`, `AutoNextTarget` and `UpdateDestinationPosition` are true.
- `MAnimalBrain.StartBrain()` sets `AutoNextTarget = false`.
- `MAnimalBrain.Reset()` (adding the Brain in the editor) sets all three to false at edit time. They are runtime-only properties, so Awake sets them to true again.

**Animal events it listens to:**

- `OnStateActivate` → `OnState`: Free Move and Stop Agent On handling.
- `OnModeStart`: stops the agent unless the Mode's `AllowMovement` is on. The destination is kept.
- `OnModeEnd`: recalculates the path unless the AI already arrived.
- `OnTeleport`: `Agent.Warp` to the Agent child's position, and completes any off-mesh link. A new path is requested only when there is a destination, the AI has not arrived and it is not waiting at a waypoint.

## Off-mesh links

The AI detects `Agent.isOnOffMeshLink` and crosses the link itself. The branches, in order:

1. **Manual link (a `NavMeshLink` component) that has an `MAIAnimalLink`** on the same GameObject: `MAIAnimalLink.Execute()` takes over. It aligns to the nearest end, runs the Start Reaction, drives the animal from start to end (by direction or by input axis, e.g. ladders and climbing), then runs the End Reaction and completes the link.
2. **Manual link whose GameObject has a `Zone`** (`IZone`): `Zone.ActivateZone(animal)` (e.g. a crawl Zone).
3. **Manual link tagged `Fly`**: activates the Air Destination State and flies to the end point.
4. **Manual link tagged `Climb`**: activates the Climb state and pushes forward until Climb exits.
5. **Manual link with area index 2** (the built-in `Jump` area): moves towards the end and activates the Jump state.
6. **Plain manual `NavMeshLink`** (none of the above) **or a manual link with no owner**: walks straight to the end point, then completes the link. The walk ends when the animal is within the Agent radius of the end point, measured horizontally, so a link that climbs or drops a step still finishes.
7. **Auto-generated Jump Across link**: activates the Jump state.
8. **Auto-generated Drop Down link**: completes it immediately and the animal just walks off, letting Fall take over.

The `Fly` and `Climb` tags must exist in the Tag Manager. The asset's demo project defines Animal, Fly, Water, Climb, Stair and WallRun.

### MAIAnimalLink (`Add Component ▸ Malbers/AI/AI Animal Link`)

| Field | Default | Notes |
|---|---|---|
| `start` / `end` | required | Align points. The error "Please assign the Start and End Align Points" is logged if either is missing. |
| `BiDirectional` | true | |
| `ReactionsConditions`, `StartReaction`, `EndReaction` | — | Reaction2 plus Conditions2, run on the animal. |
| `StoppingDistance` / `SlowingDistance` / `SlowingLimit` | 1 / 1 / 0.3 | Arrival at the end point. |
| `TimeInOffMesh` | 0 | Above 0 = safety timeout that forces the link to complete. |
| `AlignToLinkFromStart` / `AlignToLinkFromEnd` / `AlignTime` | true / true / 0.2 | Snap to the align point before crossing. |
| `width` | 0 | Match the NavMeshLink width. |
| `AlignRotation` / `UseAnimRotation` / `MinAlignAngle` | true / true / 1.5 | |
| `UseDirection` / `LinkDirection` / `SwapYZ` | true / false / false | Direction mode. `SwapYZ` is for climbing and ladders. |
| `InputAxisFromStart` / `InputAxisFromEnd` | forward | Input mode, used when `UseDirection` is off. |
| `debug` | true | Logs `OffMeshLink - [name] -> ...` (Editor only). |

- The **Use Anim Rotation** alignment gives up after 3 seconds and the AI moves on, so a character that cannot finish turning does not block the link.
- Each AI tracks its own remaining distance, so one AI reaching the end does not end another AI's crossing. `RemainingDistance` and `SlowMultiplier` on the component only reflect the last AI that updated the link; use `SlowMult(float remaining)` for a given distance.
- The crossing stops early when the AI Control is disabled or the link is completed by something else (a State change, a teleport). The End Reaction then does not run.
- `MAIAnimalLink.OffMeshLinks` is the static list of enabled links.

Demo: `Animal Controller/1 - Demos/-- 02 AI Demos --/Human AI Links (Ladder, Climb)`.

## A* Pathfinding integration

`Assets/Malbers Animations/Integrations/AStar PathFinding/AStarAIControl.cs` (`Malbers/Animal Controller/AI/AI Control (A*)`) derives from `MAnimalAIControl` and uses the A* Pathfinding Project `RichAI` and `Seeker` components instead of a NavMeshAgent. It only compiles when that third-party package is installed. It ships with its own sample scenes in that folder.
