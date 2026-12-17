# AI targets, waypoints and helpers

All of these live in `Assets/Malbers Animations/Common/Scripts/AI/` in the namespace `MalbersAnimations`. The AI Control only knows them through interfaces from `Core/Interfaces/IAIControl.cs`:

- `IAITarget`: `StopDistance()`, `SlowDistance()`, `GetCenterPosition(int)`, `GetCenterY()`, `Height`, `ArriveLookAt`, `TargetType`, `TargetArrived(GameObject)`
- `IAITargeterTarget : IAITarget`: slot limit
- `IWayPoint`: waypoint chaining

`SetTarget(t)` looks at the target Transform like this:

| Target has | Effect on the AI |
|---|---|
| nothing | Uses the AI Control's **Stopping Distance** and **Slowing Distance**. The destination is `target.position`. |
| `IAITarget` (AITarget, MWayPoint, AIWanderArea) | Uses the target's stop and slow distance and its center. Calls `TargetArrived()` on arrival. Arrival look-at comes from its `ArriveLookAt`. |
| `IAITargeterTarget` (AITarget with a limit) | Takes a slot (spot) around the target, or queues in the waiting ring. |
| `IWayPoint` | Fills `NextTarget` from the waypoint, which enables auto-chaining. |
| `IInteractable` with **Auto** | On arrival the AI interacts through its `MInteractor`. With no interactor it calls `Interact(0, animal)`. |
| `WayPointType.Air` and the animal has Fly | Activates **Air Destination State** (Fly) and uses free movement. |

## AITarget (`Add Component ▸ Malbers/AI/AI Target`)

Put it on anything an AI walks to or fights: the player, enemies, pickups, the ball in the fetch demo.

**If the AI animal itself has an AITarget, the AI Control uses that radius as its own Self Radius.**

| Field | Default | Notes |
|---|---|---|
| `pointType` | Ground | `Ground`, `Air`, `Water` or `Underwater`. If the object has an `ICharacterAction` (an MAnimal), it switches automatically with the character's State: Fly → Air, Swim → Water, UnderWater → Underwater, anything else → Ground. |
| `m_height` | 1.5 | Used by `GetCenterY()` (look and aim height). |
| `radius` | 0.5 | Stopping distance for AIs arriving here. Scaled by `localScale.y`. |
| `slowingDistance` | 0 | 0, or anything below the radius, means no slowing. |
| `center` | (0,0,0) | Local offset of the target point. |
| `m_arriveLookAt` | true | The arriving AI rotates to face the center. |
| `m_TargetLimit` | 0 | How many AIs can target this at once. **0 = unlimited.** The extras wait in a queue. |
| `m_WaitTargeterDistance` | 4 | Radius of the waiting ring for queued AIs (added to the radius). |
| `OnTargetArrived` | GameObjectEvent | Fires with the arriving AI's GameObject. |

With a limit set, each accepted AI gets a spot spread evenly around the target (the spots are re-spread among the AIs currently seated). Queued AIs wait on the ring with `IsWaitingOnTarget = true`, also when the limit is 1, and `PlayModeTask` will not attack while that flag is set. When one AI leaves (new target, disable, destroy), the first queued AI is promoted. Setting the same target again on an AI that already holds a spot does not take a second one. The limit can be changed in the Inspector during Play Mode.

## MWayPoint (`Add Component ▸ Malbers/AI/Waypoint`, or `GameObject ▸ Malbers Animations ▸ Create WayPoint`)

| Field | Default | Notes |
|---|---|---|
| `pointType` | Ground | Air waypoints make a flying animal fly to them. |
| `stoppingDistance` | 1 | Scaled by `localScale.y`. |
| `slowingDistance` | 0 | |
| `m_arriveLookAt` | false | |
| `m_height` | 0.5 | |
| `m_WaitTime` | 1–5 s (RangedFloat, 0–60) | Random wait before going to the next waypoint. Multiplied by the AI Control's **Wait Time Mult**. |
| `nextWayPoints` | list of Transform | A random **active** one is picked as the next target. Leave it empty to end the chain. |
| `OnTargetArrived` / `TargetArrivedReaction` | GameObjectEvent / Reaction2 | Run on arrival, with the AI's GameObject. |

Static helpers: `MWayPoint.WayPoints` (every enabled waypoint), `MWayPoint.GetWaypoint()` and `GetWaypoint(WayPointType)`.

**Waypoints without a Brain.** Set the AI Control **Target** to the first waypoint. With no Brain, `AutoNextTarget` stays true, so the AI walks the chain by itself and waits at each waypoint. Demo: `Animal Controller/1 - Demos/-- 02 AI Demos --/01 Patrol No Brain`.

**Waypoints with a Brain.** The Brain turns `AutoNextTarget` off. Use the **Patrol** Task (`patrolType = LastWaypoint`) to resume the chain from the waypoint the AI Control started with. You can also use Movement-Stop `MoveToNextTarget`.

## AIWanderArea (`Add Component ▸ Malbers/AI/AI Wander Area`, or `GameObject ▸ Malbers Animations ▸ Create WanderArea`)

This is an `MWayPoint` that gives a new random point every time the AI arrives.

| Field | Default | Notes |
|---|---|---|
| `m_AreaType` | Circle | `Circle` or `Box`. |
| `radius` | 5 | Circle radius. |
| `BoxArea` | (10,1,10) | Box size. |
| `WanderWeight` | 1 | Probability (0–1) of choosing another point in the same area. With `nextWayPoints` filled, a failed roll moves the AI on to one of them. With `nextWayPoints` empty, a failed roll ends the chain (no next target), so 0 = stop after the first point and 1 = wander here forever. |
| (inherited) `stoppingDistance`, `m_WaitTime`, `nextWayPoints`, ... | | Child areas copy the main area's stopping distance and colour. |

Child AIWanderAreas under a main area form one combined region; a random child area is picked each time. The random point is **not** projected on the NavMesh by the area itself. The AI Control's Target Height / `NavMesh.SamplePosition` step handles projection, so keep the area over walkable NavMesh.

## PointClick (`Add Component ▸ Malbers/AI/Point Click`)

Click-to-move for AI-driven characters.

- **`pointClickData`**: a `PointClickData` ScriptableObject channel. The shipped asset is `Common/Assets/Point Click/PointClickData.asset`, which Reset assigns.
  - The ground raises the channel through `PointClickData.Invoke(BaseEventData)`, usually from an EventTrigger (Pointer Click).
  - This needs a camera **PhysicsRaycaster** and an **EventSystem**.
  - The shipped setup is in the `Environment AI Point Click` prefab and the `Point Click` demo scenes.
- **`Button`** (Left): the only pointer button that acts. Clicks with any other button are ignored and do not clear the target.
- **What a click does:**
  1. It samples the NavMesh within 4 m of the clicked point.
  2. It overlap-spheres `radius` (0.2) on `FindTargets` for an `IAITarget`.
  3. If it finds one, it raises `OnAITargetClick(Transform)`. Otherwise it raises `OnPointClick(Vector3)`. Both spawn `PointUI` when it is assigned (default `Common/Prefabs/Interactables/ClickPoint.prefab`).
- **`ClearTarget`** (true): clears the AI target on every accepted click.
- **Reset wiring.** Reset auto-wires `OnPointClick → MAnimalAIControl.SetDestination` and `OnAITargetClick → MAnimalAIControl.SetTarget`. The AI Control is found through the character's `IObjectCore`.

## FollowTarget / FollowTargetExtended (no NavMesh)

- **`FollowTarget`** (`Malbers/AI/Follow Target`) moves straight at `target` (TransformReference) with `animal.Move` in FixedUpdate. There is no pathfinding.
  - Fields: `stopDistance` (3), `SlowDistance` (6), `slowingLimit` (0.3), `LookAt` (true, rotate in place when arrived).
  - Good for flying followers or open ground. It walks into walls.
- **`FollowTargetExtended`** (`Malbers/AI/Follow Target Extended`) is a community extension.
  - Target by GameObject or by Malbers Tag (`delayedTargetSearch` for spawned players).
  - `targetRandomness` with `randomDistanceMin/Max` and `updateInterval`.
  - `followEnabled`, `followToogleKey` (a key character such as `f`; read with the legacy Input Manager, or with the Input System package when only that one is active), `followRangeEnabled` / `followRangeDistance` (with the range off it always follows).
  - `flyEnabled` / `landEnabled`.

Do not combine either one with an enabled `MAnimalAIControl` on the same character, because both would call `animal.Move`.
