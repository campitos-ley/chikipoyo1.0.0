---
name: malbers-ac-ai
description: Use when making a Malbers Animal Controller (AC) character AI-driven in Unity, or debugging one — MAnimalAIControl (NavMeshAgent co-driving, SetTarget, SetDestination, Stop, stopping/slowing distance, Stop Agent On, off-mesh links, MAIAnimalLink), AITarget, MWayPoint, AIWanderArea, PointClick, FollowTarget, or the AI Brain (MAnimalBrain, MAIState, MTask, MAIDecision, transitions, WaitForPreviousTask, TaskDone, Eyes, LookDecision, PlayModeTask, MoveStopTask, PatrolTask). Also for writing custom Tasks/Decisions, converting a player prefab to an AI/NPC/enemy (ConvertToAICharacter, "AI Control" node, removing MInputLink/Player Core, stripping MEvent calls, AI hit layers), baking a NavMesh for an animal, and symptoms like "AI does not move", "walks in place", "never arrives", "spins on arrival", "Brain does nothing", "Has Arrived never true", "AI never attacks", "enemy AI moves the player's UI or camera", "AI flies away", "The Nav Mesh Agent needs to be attached to a child Gameobject".
---

# Malbers AC — AI (AI Control, NavMesh, AI Brain)

## Overview

An AC AI has two layers. Both sit on a **child** GameObject of the character, usually named `AI Control`.

1. **`MAnimalAIControl`** is the legs.
   - A `NavMeshAgent` on the same child only **plans the path**. `updatePosition` and `updateRotation` are forced off at runtime.
   - Every frame the AI Control reads `agent.desiredVelocity` and calls `animal.Move(direction × slow multiplier)`. The Animal Controller then moves the body with its own States and Speed Sets, like a player pressing a stick.
   - The agent speed has no effect. Speed comes from the Animal's Speed Set.
2. **`MAnimalBrain`** is the mind. It is optional.
   - It runs one **AI State** asset at a time. An AI State is a list of **Tasks** (things to do) plus **Transitions**. Each Transition is a **Decision** with a True State and a False State.
   - Tasks and Decisions talk to the legs through `brain.AIControl` (`SetTarget`, `SetDestination`, `Stop`, `HasArrived`).

AI States, Tasks and Decisions are **shared ScriptableObjects**. They are not cloned per character. Keep per-AI data on the Brain.

## When to Use

- "Make this wolf/human/dragon an AI", "patrol waypoints", "wander", "chase and attack the player", "flee", "follow the player", "click to move".
- Building, reading or debugging AI States, Tasks and Decisions, or writing new ones.
- Converting a player prefab or variant into an enemy or NPC.
- NavMesh problems: the AI slides, walks in place, never arrives, spins, ignores links, or does not climb or jump.

**Do not use this skill for:**

| Topic | Go to |
|---|---|
| States, Speed Sets, input, the MAnimal API | `malbers-ac-core` |
| Modes and attacks that an AI plays | `malbers-ac-modes` |
| AI with weapons (Super Item Tasks and Decisions) | `malbers-ac-super-item` |
| Damage, Stats, death | `malbers-ac-damage-stats` |
| AI mounts and horses | `malbers-ac-riding` |
| MEvents, Reactions2, Conditions2, Tags | `malbers-ac-events-scriptables` |
| Aim and look-at IK | `malbers-ac-ik-aim` |
| Building a character from scratch | `malbers-ac-character-setup` |

The AI Brain is the shipped AI system. Unity's Behavior package is not used by the AC scripts.

## Workflow A — AI that walks to targets (no Brain)

1. **Bake a NavMesh** (see "NavMesh setup" below).
2. **Add the AI node.** Create a child `AI Control` under the character root. Add `NavMeshAgent` and **Add Component ▸ Malbers/Animal Controller/AI/AI Control**.
   - `animal` and `Agent` are found automatically.
   - Stop Agent On resets to Fall, Jump, Fly and Climb.
   - **Never put the NavMeshAgent on the root.**
3. **Size the agent** to the animal:
   - Radius is about half the body width. Height is the body height. Base Offset is 0.
   - The child must sit at the root pivot, at the feet.
   - The Agent Type must match the baked surface.
4. **Create targets.**
   - `GameObject ▸ Malbers Animations ▸ Create WayPoint` / `Create WanderArea`.
   - Link waypoints through `Next Targets`.
   - Or add **Malbers/AI/AI Target** to any object to walk to.
5. **Start it.** Put the first waypoint or area in AI Control ▸ General ▸ Targets ▸ **Target**.
   - With no Brain, `AutoNextTarget` stays on, so the AI chains waypoints by itself and waits `Wait Time × Wait Time Mult` at each one.
   - Demo: `Animal Controller/1 - Demos/-- 02 AI Demos --/01 Patrol No Brain`.
6. **Click to move:** add **Malbers/AI/Point Click** to the character. Reset wires `OnPointClick → SetDestination` and `OnAITargetClick → SetTarget`. Use the `Environment AI Point Click` prefab as the ground. Demo: `-- 01 Main Demos --/4 - Point Click`.

## Workflow B — Brain: patrol → chase/attack → back

1. On the same `AI Control` child add **Malbers/Animal Controller/AI/Animal Brain**.
   - Add an `Eyes` child at head height, **facing forward**, and assign it.
   - Humans: add `HumanoidParent` to Eyes and set it to the Head bone.
2. **Copy a demo AI State folder** next to your character. Do not edit the shipped assets. Good starting points:
   - Animal: `Animal Controller/Wolf Lite/Brain` (`AC 01 Patrol`, `AC 02 Attack and Kill`, `AC 03 Find who Hurt me`).
   - Human: `Animal Controller/Super Item/AI States` or `-- 02 AI Demos (Super Item) --/01 Player vs Human Enemy (SI)/AI States`.
   - Flee: `-- 02 AI Demos --/Animal Flee Player`. Companion commands: `Human Commands Wolf/Companion AI States`.
3. Assign the first state to **Current State**. **An empty Current State disables the Brain** (it logs "The AI Brain has no Current State assigned").
4. The Wolf pattern, as an example of how states connect:

| AI State | Tasks (in order) | Transitions |
|---|---|---|
| Patrol | Set Stance (default), Set Speed (walk), **Patrol** (LastWaypoint) | **Look** (MalbersTag = Player, Companion; Move To Target off) → True: Attack. **Check Mode** (Damage, Exit) → True: Find who hurt me |
| Attack | Set Stance (combat), Set Speed (run), **Movement-Stop** (MoveToCurrentTarget), **Play Mode** (Attack1, PlayForever, near, CoolDown 1.5), **Set Look At-Aim** (Head) | **Look** (CurrentTarget) → False: Patrol. **Check State** (Target, Death, Enter) → True: Patrol |
| Find who hurt me | Movement-Stop (Stop) | **Look** (LastDamager, Move To Target on) → True: Attack. **Wait** (2 s) → True: Patrol |

5. Put a waypoint or wander area in AI Control ▸ **Target**. The Patrol Task resumes from it.
6. **Tag the player.** It needs a `Tags` component with the **Player** Tag. The Look decision's `MalbersTag` mode finds players through it.
7. **Press Play** with Brain ▸ Debug tab and AI Control ▸ Debug tab open (see Verification).

Full Task list: [reference/tasks.md](reference/tasks.md). Decisions: [reference/decisions.md](reference/decisions.md). Brain lifecycle and API: [reference/brain.md](reference/brain.md).

## Workflow C — convert a player prefab to an AI

1. **Duplicate the player prefab**, or create a Prefab Variant of it. The tool rewrites a prefab asset in place without Undo (it asks for confirmation first).
2. Run **`Tools ▸ Malbers Animations ▸ Editor ▸ Convert To AI Character`** on the copy. You can also right-click it in the Hierarchy and use **`GameObject ▸ Malbers Animations ▸ Convert To AI Character`**, which supports Undo. The tool:
   - removes MInputLink, MEventListener and `Player Core`;
   - strips UnityEvent calls that target MEvents;
   - turns off Aim ▸ Use Camera;
   - adds `AI Control` with the agent, AI Control and Brain, plus `Eyes`;
   - changes the Player tag to Enemy;
   - sets hit layers to Default + Item + Animal;
   - puts the hierarchy on the Enemy layer.
3. Read the Console report (`=== Convert To AI Character :: ...`). Then do what the tool does not do:
   - assign the Brain Current State;
   - resize the agent for non-humans;
   - remove `Reaction2` entries that raise MEvents;
   - disable Fly and Glide on humanoid AIs;
   - check the hit layers against your own layer setup.
4. The target shape, the full step list and the manual procedure are in [reference/convert-to-ai.md](reference/convert-to-ai.md).

## Workflow D — custom Task or Decision

1. Start from [templates/FleeFromTargetTask.cs.txt](templates/FleeFromTargetTask.cs.txt) or [templates/TargetInRangeDecision.cs.txt](templates/TargetInRangeDecision.cs.txt). Both compile from any assembly.
2. Required members:
   - `public override string DisplayName => "Category/Name";`
   - For a Task: `StartTask` / `UpdateTask` / `ExitAIState(brain, index)`.
   - For a Decision: `public override bool Decide(MAnimalBrain brain, int Index)`.
3. **Call `brain.TaskDone(index)`** when the Task has finished its job. Without it, `WaitForPreviousTask` chains and `Wait For All Tasks` decisions stall forever.
4. **No per-AI data in fields.** Use `brain.TaskState<MyState>(index)` or `brain.DecisionState<MyState>(index, this)`, where `class MyState : BrainState`. Passing `this` keeps two Decisions of the same type inside one AND/OR apart.
5. **Where the script lives:** anywhere. Keep it in your own folder, outside `Assets/Malbers Animations/`, so an asset update does not delete it.
   - The AI State `+` menu lists every non-abstract `MTask` / `MAIDecision` subclass from **any assembly**, under its `DisplayName`.
   - `[CreateAssetMenu]` is only needed for standalone assets that several AI States share.
   - An optional AI Brain script icon is described in [reference/brain.md](reference/brain.md).

## Workflow E — drive the AI from code

```csharp
using MalbersAnimations.Controller.AI;   // MAnimalAIControl, MAnimalBrain, MAIState
var ai = character.GetComponentInChildren<MAnimalAIControl>();
ai.SetTarget(enemy.transform);            // move to a Transform (uses its AITarget radius if it has one)
ai.SetTarget(enemy.transform, false);     // assign only (same as SetTargetOnly)
ai.SetDestination(point);                 // go to a Vector3 (Point Stop Distance, no target, no OnTargetArrived)
ai.Stop();  ai.ClearTarget();             // halt / drop target
ai.OnTargetArrived.AddListener(t => {});  // TransformEvent; OnTargetPositionArrived(Vector3) fires for points too
bool done = ai.HasArrived; float left = ai.RemainingDistance;
character.GetComponentInChildren<MAnimalBrain>().StartNewState(fleeState); // force an AI State (also starts a disabled Brain)
foreach (var b in MAnimalBrain.Brains) { }   // every enabled Brain; static events BrainEnabled / BrainDisabled
```

Full API and inspector fields: [reference/ai-control.md](reference/ai-control.md). Targets, waypoints and helpers: [reference/targets-waypoints.md](reference/targets-waypoints.md).

## NavMesh setup

- Unity 6 uses the **AI Navigation** package (`com.unity.ai.navigation`). Add a `NavMeshSurface` to the level and bake it.
  - The demo scenes bake with one surface each (`NavMesh-Navigation.asset` next to the scene).
  - Use `NavMeshModifier` to include or exclude objects.
- **Agent Type** (`Window ▸ AI ▸ Navigation`):
  - Make its Radius and Height match the animal, or be slightly smaller.
  - The NavMeshAgent's Agent Type must be the one the surface was baked for. Otherwise the agent reports "not on the NavMesh".
  - Use **one Agent Type per animal size class**, for example Humanoid, Small (cat or wolf) and Large (horse or dragon), with one surface per type.
- **Step Height and Max Slope** must not exceed what the AC ground states can walk. Otherwise the path leads up slopes the animal slides down.
- **Links:**
  - Jumps: `NavMeshLink` on the `Jump` area (index 2), or auto-generated Jump Across links.
  - Ladders and climbs: `NavMeshLink` + `MAIAnimalLink`, or a link tagged `Climb`.
  - Air shortcuts: a link tagged `Fly`.
  - Crawl: a link that is also a `Zone`.
  - A plain `NavMeshLink` with none of these is simply walked across.
  - The `Fly` and `Climb` Unity tags must exist in the Tag Manager.
- **Flying and swimming AIs:**
  - While a Free Movement State is active (Fly, Swim, Underwater), the agent is disabled and the AI steers in a **straight line**, with no obstacle avoidance.
  - Air waypoints (`pointType = Air`) make an animal that has Fly take off, using **Air Destination State**.
  - Keep ground waypoints on the NavMesh so the AI can land and resume pathing.

## Rules the code enforces

- **The agent must be on a child.** On the root, the AI Control logs `The Nav Mesh Agent needs to be attached to a child Gameobject, not in the same gameObject as the Animal Component`.
- **The AI Control disables the input source on enable** (`Disable Input AI On`) and re-enables it on disable. The player and the AI never drive at the same time. Remove MInputLink from AI prefabs anyway.
- **The Brain owns target sequencing.**
  - `StartBrain()` sets `AutoNextTarget = false`, so waypoints do not auto-chain under a Brain.
  - Use the **Patrol** Task (it turns chaining back on) or Movement-Stop `MoveToNextTarget`.
- **The Brain waits for `AIControl.AIReady`**, which is one frame after enable, before it starts.
- **Task order is execution order.** All Tasks without `WaitForPreviousTask` start on the state's first frame, in list order.
  - A Task with `WaitForPreviousTask` starts only when Task `index-1` calls `TaskDone`. A disabled Task counts as done, so the chain continues past it.
  - Leaving an AI State exits its Tasks without starting the ones still waiting.
  - Tasks such as **Play Mode PlayForever**, Movement-Stop **CircleAround / KeepDistance / Flee (FleeForever)**, Reactions with **repeat** and the Super Item **Item Action PlayForever** never call TaskDone. Anything waiting on them never starts. See the table in [reference/tasks.md](reference/tasks.md).
- **Transitions:**
  - They are evaluated in list order, after the Tasks.
  - An empty True or False state means "do nothing".
  - They never go to the current state.
  - They respect **Transition Cool Down** (0.2 s).
  - An empty Decision slot is skipped. The AI State inspector still flags it as an error.
- **An AI State cannot have more Tasks or Transitions than the Brain's Max Alloc** (20). The Brain refuses to start it and logs `The Brain [Max Alloc] is 20. Increase it on the Brain.`
- **The Look Decision assigns its target only when its transition fires** (`FinishDecision`), and only if the object is in view at that moment. With `MoveToTarget` on, the AI also starts moving there.
- **Stop Agent On states** (Fall, Jump, Fly, Climb by default) disable the agent. The path resumes when the State changes, unless the AI already arrived.
- **A Mode without `AllowMovement` stops the agent.** The destination is kept and resumed on Mode end.
- **A new target interrupts a playing Mode** (`Interrupt Mode On Target`, default on).
- **Death:** the Brain always exits its Tasks and disables itself. With **Disable AI On Death** (default on) it also disables the AI Control and clears the target.
- **Arrival:** the AI arrives when `RemainingDistance ≤ (target stop distance + Self Radius) × scale`.
  - Without an AITarget or waypoint on the target, **Stopping Distance** is used.
  - `SetDestination` uses **Point Stop Distance**.
  - `OnTargetArrived` fires only when the destination is the Target itself (`DestinationIsTarget`). A `SetDestination` point never fires it, even while a Target is kept (Flee, Keep Distance, Circle Around). `OnTargetPositionArrived` fires for both.
  - An unreachable (partial) path ends as a failed arrival: it stops, and no `OnTargetArrived` fires.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| AI does not move at all. The Debug tab shows `Agent not on the NavMesh` or "Agent Disabled" | No bake, the wrong Agent Type, or the agent child is offset or floating | Bake for that Agent Type. Keep the agent child at the feet with Base Offset 0. Spawn on the NavMesh, and move the character with `animal.Teleport` so the agent is warped with it. |
| Brain does nothing. Console: "The AI Brain has no Current State assigned, so it was disabled." | **Current State** is empty, so the Brain disabled itself | Assign an AI State |
| Console: `AI State has an Empty Task`, the Brain is disabled | A Task slot is None | Fill it or remove it |
| Walks in place, or slides without animation | Speed Set or locomotion missing, or `LockMovement` is set | Check the Animal's Speed Sets and States (`malbers-ac-core`). The agent speed is irrelevant. |
| Spins or wobbles on arrival | Stop distance smaller than the root's turning circle, or the Look At angles are too tight | Raise Stopping Distance or the target radius, and raise **Look At Start Angle**. Set **Look At Offset** to 0 to disable arrival rotation. |
| Never reaches the target, circles it | Stop distance smaller than the target's collider radius | Add an `AITarget` with the right `radius` to the target, or raise Stopping Distance |
| "Target Too High" in the log, AI stops | No NavMesh within **Target Height** under the target (on a roof, flying) | Raise Target Height, turn off Stop On Target Too High, or branch with the **Is Target too High** decision |
| Has Arrived decision is never true | `CheckBy = Name` with a `TargetName` the Target doesn't have, `CheckBy = Transform` with an empty variable, or `SetDestination` (no Target) with a name/transform check | Set `CheckBy = None`, or clear `TargetName` |
| AI never attacks | The Play Mode Task has `near` on but the AI never arrives, the AI is queued on a limited AITarget (`Waiting on Target`), there are no Eyes, or `ModeAngle` is too small | Check the AI Control Debug flags and the Brain Eyes |
| The shoot or attack Task never starts | It has `WaitForPreviousTask` behind a Task that never finishes (Aim or Mode PlayForever) | Turn off `WaitForPreviousTask` on that Task |
| Waypoints stop after the first one under a Brain | `AutoNextTarget` is off under a Brain | Use the Patrol Task |
| Waits too long at waypoints | The waypoint `m_WaitTime` range or the AI Control **Wait Time Mult** is high | Lower them. Wait Time Mult 0 means no wait. The Patrol Task has `IgnoreWaitTime`. |
| Console: `AI State [X] has N Tasks and M Transitions. The Brain [Max Alloc] is 20` | The AI State is bigger than the Brain arrays | Raise **Max Alloc** on the Brain |
| The enemy moves the player's stamina bar, weapon icon or aim camera | The AI prefab still raises global **MEvents** (UnityEvent calls or Reaction2 MEvent reactions cloned from the player) | Strip them (see convert-to-ai.md), or filter the listeners by owner |
| AI weapons never hit the player, or AIs hit each other | Hit layers still cloned from the player | AI triggers and Override Item Layer = Default + Item + the player's layer, and never the AI's own layer |
| AI flies away | Fly or Glide is enabled on the AI, a Look decision has `MoveToTarget` on, and the target is unreachable | Disable Fly/Glide on humanoid AIs. Turn `MoveToTarget` off for static shooters. |
| Look decision never sees the player | The player lacks the Player Tag, Eyes face backwards or down, or an obstacle on `ObstacleLayer` is in the way | Add the Tag, rotate the Eyes, and check the gizmo arc with Brain debug on |
| Two AIs share one Wait or Chance roll | A custom Task stores state in its fields | Use `brain.TaskState<T>(index)` |
| Custom Task is not in the `+` menu | The class is abstract, does not derive from `MTask` / `MAIDecision`, or the project has compile errors. The assembly does not matter. | Fix the script, then look under its `DisplayName` category or type its name in the menu's search box |

## Verification

**AI Control ▸ Debug tab.**

- Turn on **Console**, **Gizmos** and **In-Game Log**, then select the character in Play Mode.
- Expected sequence:
  1. `New Target [X] → (pos). Move = [True]`
  2. `is travelling to Target: [X]`
  3. `has arrived to: X`
- Live flags: **Active Agent**, **Agent in NavMesh**, **Has Arrived**, **Free Move**, **Waiting on Target**.
- **Agent Path Status** should be `PathComplete`. `PathPartial` means the target is unreachable.
- Gizmos: yellow path corners, a white AIDirection arrow, a green stop disc and a cyan slow disc.

**Brain.**

- Turn on the debug icon on the General tab. The console shows `Play AI State [Name]. Tasks[n]. Decisions[m]` and `Changed AI State from [A] to [B]. Decision: [D_x] = [True].`
- The **Debug** tab shows each Task's `Started / Done` state. Decisions that are waiting on Tasks are tagged `[WAIT T]` or `[WAIT T*]`.
- **Debug On Screen** labels the state at the Eyes.
- The AI State inspector's **Preview Gizmos on a Scene Brain** shows look cones and radii without entering Play Mode.

**Conversion.** Check the Console report, then check in the prefab:

- there is no MInputLink or Player Core;
- the Brain Eyes and Current State are set;
- no UnityEvent or Reaction targets an MEvent asset.

**With Unity Editor access (MCP):**

- Read the live values: `HasArrived`, `ActiveAgent`, `Agent.pathStatus`, `brain.currentState.name`.
- Change prefabs only through `SerializedObject` / `PrefabUtility`.
- Ask the user before entering Play Mode.
