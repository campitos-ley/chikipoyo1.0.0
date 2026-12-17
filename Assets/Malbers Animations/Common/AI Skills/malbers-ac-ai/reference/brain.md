# MAnimalBrain, MAIState, MTask, MAIDecision — lifecycle and API

## Components and assets

| Type | Kind | Where / menu |
|---|---|---|
| `MAnimalBrain` | MonoBehaviour | `Add Component ▸ Malbers/Animal Controller/AI/Animal Brain`. Goes on the same GameObject as `MAnimalAIControl` (the "AI Control" child). |
| `MAIState` | ScriptableObject | `Assets ▸ Create ▸ Malbers Animations ▸ Pluggable AI ▸ AI State` (default name "New AI State") |
| `MTask` | abstract ScriptableObject | Sub-assets of an AI State, or standalone (`Pluggable AI ▸ Tasks ▸ ...`) |
| `MAIDecision` | abstract ScriptableObject | Sub-assets of an AI State, or standalone (`Pluggable AI ▸ Decision ▸ ...`) |
| `MAITransition` | serializable class | `{ MAIDecision decision; MAIState trueState; MAIState falseState; }` |

All of these are in the namespace `MalbersAnimations.Controller.AI`.

**AI States, Tasks and Decisions are shared assets. They are NOT cloned per character.** Every AI that uses an AI State runs the same Task and Decision objects. That is why every per-AI value lives on the Brain:

- `TaskState<T>(index)` and `DecisionState<T>(index, this)`: typed runtime data per slot. This is the preferred option. The built-in Decisions pass `this` as the owner, so two Decisions of the same type inside one AND/OR (same index) do not share data.
- `TasksVars[]` / `DecisionsVars[]` (`BrainVars`): an older fixed store with int, float, bool, Vector3, Components and dictionaries.
- `TasksStartTime[]`, `TasksUpdateTime[]`, `DecisionsTime[]`.

The arrays are sized by **Max Alloc** (`MaxAlloc`, default 20). `StartNewState` refuses an AI State with more Tasks or Transitions than that and logs the error "[name] AI State [X] has N Tasks and M Transitions. The Brain [Max Alloc] is 20. Increase it on the Brain."

## MAnimalBrain inspector

**General tab**

| Label | Field | Default | Notes |
|---|---|---|---|
| Eyes | `Eyes` | required | Transform used by the Look Decision, Play Mode angle checks and gizmos. Without it you get the error "The AI Eyes [Reference] is missing...". The debug icon next to it toggles `debug`. |
| Current State | `currentState` | — | The AI State to start with. **If it is empty, the Brain disables itself in `StartBrain()` and logs the warning "[name] The AI Brain has no Current State assigned, so it was disabled."** |
| Transition Cool Down | `TransitionCoolDown` | 0.2 | Minimum time between two AI State transitions. |
| Disable AI On Death | `DisableAIOnDeath` | true | When the animal enters the Death state, the Brain always disables itself, which exits the Tasks once. With this option on it also calls `AIControl.SetActive(false)` and `ClearTarget()`. |
| Max Alloc | `MaxAlloc` | 20 | Size of the per-slot arrays. |

**Events tab**

These are IntEvents:

- `OnAIStateChanged(MAIState.ID)`
- `OnTaskStarted(MessageID)`: fires only when the ID is not 0.
- `OnTaskDone(MessageID)`
- `OnDecisionSucceeded(DecisionID)`: fires only when the decision's `send` matches the result.

**Debug tab**

- **Debug On Screen** (`debugAIStates`) draws "State: <name>" at the Eyes in the Scene view.
- In Play Mode the tab shows:
  - Brain Target and the current AI State.
  - Each Task with `Started: ☑ / Done: ☑` and Start Time.
  - A **Decisions** list (`Decision [i]`). A Decision is tagged `[WAIT T*]` while it waits for all Tasks, or `[WAIT T]` while it waits for one Task.
- With **debug** (the icon on the General tab) on:
  - Every Task and Decision draws its gizmos (`DrawGizmos`).
  - The console logs `[Animal] - Play AI State [Name]. Tasks[n]. Decisions[m]` and `Changed AI State from [A] to [B]. Decision: [D_x] = [True].`

**AI State inspector.**

- **Preview Gizmos on a Scene Brain [Editor Only]** foldout: drag a Brain into the **Brain** field, or pick one with the `▾` button (it lists every Brain in the open scenes), to see that state's gizmos (for example the look cone or flee radius) outside Play Mode. **Assign** sets the state as that Brain's Current State. **Ping** and **Clear** select and release the Brain.
- **ID**: the int sent by the Brain's `OnAIStateChanged`.
- **Tasks** and **Decisions** lists. The `+` button opens a searchable menu grouped by the `DisplayName` categories. Its last entry, **Empty**, adds an empty slot for a standalone asset.
  - The checkbox on each row is `active`. A green `⤴` marks a Task with `WaitForPreviousTask`.
  - Each Decision row has its **True** and **False** state fields. An empty one shows `(Do Nothing)` and a `+` button that creates a new AI State asset.
- Selecting a row draws that Task or Decision below the lists, with a **Name** field, an **Update the Asset Name** button and an **Extract the Asset** button. Extract turns a sub-asset into a standalone asset that other AI States can share.
- Tinted rows are standalone assets ("This Task is shared with other AI States").

## Start-up order

1. `MAnimalAIControl.OnEnable` disables the animal's input source, then waits one frame and runs `StartAI()`. That calls `SetTarget(inspector Target)` and sets `AIReady = true`.
2. `MAnimalBrain.Awake` does the following:
   - finds the `MAnimal` in its hierarchy;
   - finds or adds an `ILocalVars` (**MLocalVars** is added automatically);
   - finds `IAIControl` and `Stats`;
   - allocates the arrays.
3. `MAnimalBrain.OnEnable` subscribes to `AIControl.TargetSet` and `AIControl.OnArrived` (plus `OnTargetPositionArrived` when the AI Control is the built-in `MAnimalAIControl`), and to the animal's `OnStateChange`, `OnStanceChange`, `OnModeStart` and `OnModeEnd`. It adds itself to `MAnimalBrain.Brains` and raises `BrainEnabled`. It then **waits until `AIControl.AIReady`** and calls `StartBrain()`.
4. `StartBrain()`:
   1. If `currentState` is null, the Brain logs a warning and disables itself.
   2. It sets `AIControl.AutoNextTarget = false` and calls `AIControl.SetActive(true)`. From here the Brain, not the waypoints, decides where to go next. Only the Patrol Task turns it back on.
   3. It caches the current target (`Target`, `TargetAnimal`, `TargetVars`, `TargetStats`) and starts listening to the Target Animal's events. This repeats every time the AI Control gets a new target.
   4. If any Task slot is empty, it logs the error "The [State] AI State has an Empty Task. AI States can't have empty Tasks." and does not start.
   5. It calls `StartNewState(currentState)`.
   6. It records `LastWayPoint` from the AI Control's initial Target, which Patrol uses.

## One frame of an active Brain (`Update → currentState.Update_State(brain)`)

1. **Tasks.** For each started, not-done, active Task, `InternalUpdateTask` runs, which calls `UpdateTask` every `UpdateInterval`. The loop aborts if a Task changed the AI State.
2. **Transitions.** Decisions are evaluated in list order, following the rules in [decisions.md](decisions.md). The first transition that fires wins, because the loop stops once the state has changed. An empty slot is skipped.

## StartNewState(newState)

This runs on a transition, or from `brain.StartNewState(state)`, `brain.Play(state)` or `state.Play(brain)`.

Guards first:

- A null state is ignored with the warning "[name] StartNewState was called with an empty AI State. Ignored."
- **If the Brain is not running yet** (disabled, or still waiting for the AI Control), the state is stored as `currentState` and the Brain is enabled if needed. `StartBrain()` then plays it once the AI Control is ready. So `StartNewState` is also the way to start a Brain that has no Current State, or to wake a disabled one.
- A state bigger than **Max Alloc** is refused with an error.

Then:

1. `Finish_Tasks` on the old state (only when the new state is a different one): `ExitAIState` runs on every active Task. The `TaskDone` calls made while exiting do not start that state's waiting Tasks.
2. Clears the per-slot arrays. **Inactive Tasks are pre-marked Done.**
3. Invokes `OnAIStateChanged(ID)`.
4. `Start_AIState`: an active Task gets `StartTask` when its index is 0, or it does not have `WaitForPreviousTask`, or the Task before it is already done (a disabled Task). The other waiting Tasks start when `TaskDone(index-1)` is called. The loop stops if a Task started another AI State (Random AI State).
5. `Prepare_Decisions`: `PrepareDecision` runs on every Decision.

Consequences:

- **Starting the same state again is ignored by transitions.** `TransitionToState` refuses `nextState == currentState`, so a transition cannot restart the current state. A direct `StartNewState(current)` call does re-run the start, but it does not exit the Tasks first.
- **Task order is execution order.** On the same frame, Task 0 starts before Task 1. A "chain" of Tasks is simply `WaitForPreviousTask` set on each Task after the first. Each link waits for the previous Task to call `TaskDone`.
- **A disabled Task does not break a chain.** `TaskDone` skips disabled waiting Tasks and starts the next active one.

## Brain → Task callbacks

The Brain forwards these to the Tasks of the current state. The two arrival callbacks reach only **started, active** Tasks (a Task still waiting for the previous one does not get them; a Task that is already done does, which is how Patrol keeps working). The State, Stance and Mode callbacks reach every Task in the list. The Chance Task forwards the arrival and the own-animal State, Stance and Mode callbacks to the Task it picked.

- `OnTargetArrived(brain, target, index)`: forwarded from `AIControl.OnArrived`. It does not fire for `SetDestination` points, even when a Target is kept (Flee, Keep Distance, Circle Around).
- `OnPositionArrived(brain, position, index)`: forwarded from `MAnimalAIControl.OnTargetPositionArrived`. It fires on every arrival, with or without a target, so a target arrival calls `OnTargetArrived` first and then `OnPositionArrived`. A custom `IAIControl` that is not an `MAnimalAIControl` never sends it.
- `OnAnimalStateEnter` / `OnAnimalStateExit`
- `OnAnimalStanceChange`
- `OnAnimalModeStart` / `OnAnimalModeEnd`. `OnAnimalModeEnd` receives the Mode that ended.
- `OnTargetAnimalStateEnter` / `OnTargetAnimalStateExit`, `OnTargetAnimalStanceChange`, `OnTargetAnimalModeStart` / `OnTargetAnimalModeEnd`: the same events, raised by `brain.TargetAnimal`. The Brain moves its listeners when the target changes and removes them when it is disabled. A target that is the AI itself is not listened to.

Decisions get one callback: `MAIDecision.OnAnimalEventDecisionListen(brain, animal, index)`. It runs on every active Decision of the current state when this animal or the Target Animal changes State or Stance, or starts or ends a Mode. `animal` is the one that raised the event. AND and OR forward it to their children.

## MAnimalBrain public API

| Member | Notes |
|---|---|
| `static IReadOnlyList<MAnimalBrain> Brains` | Every **enabled** Brain in the loaded scenes. Use it instead of `FindObjectsByType`. A Brain leaves the list when it is disabled, which includes death and an empty Current State. |
| `static event Action<MAnimalBrain> BrainEnabled` / `BrainDisabled` | Raised when a Brain enters or leaves `Brains`. Both are cleared when Play Mode starts, so subscribe at runtime (for example in `OnEnable`). |
| `IAIControl AIControl` | The movement layer. Use `SetTarget`, `SetDestination`, `Stop`, `HasArrived`, `RemainingDistance`, and so on. |
| `MAnimal Animal` / `Stats AnimalStats` | Self. |
| `Transform Target` / `MAnimal TargetAnimal` / `Stats TargetStats` / `ILocalVars TargetVars` / `bool TargetHasStats` | Refreshed on every `AIControl.OnTargetSet`. |
| `ILocalVars LocalVars` / `ExtraLocalVars` | Blackboard. The Look Decision reads `LookRange` and `LookAngle` from it. |
| `Transform Eyes` | |
| `MAIState currentState` | |
| `IWayPoint LastWayPoint` | |
| `Vector3 Position` | `AIControl.Transform.position`. |
| `float StateLastTime` | `Time.time` when the current state started. |
| `void StartNewState(MAIState)` / `void Play(MAIState)` | Force an AI State from code, a UnityEvent or a Task. On a Brain that is not running it stores the state and starts the Brain with it. |
| `void StartBrain()` | Called by `OnEnable` once the AI Control is ready. Rarely needed from outside. |
| `void TransitionToState(MAIState next, bool value, MAIDecision decision, int index)` | What decisions use. It respects the cooldown. |
| `void TaskDone(int index, bool value = true)` / `void TaskDone(MTask task)` | Mark a Task done. A repeated call with the same value does nothing. `true` raises `OnTaskDone` and starts the next active Task that waits for this one. `false` only clears the done flag. |
| `bool IsTaskDone(int)` / `bool IsTasksDone(int)` / `bool AllTasksDone()` | `IsTasksDone` returns true for an index past the current state's Tasks. `AllTasksDone` checks only the current state's Tasks. |
| `bool IsTaskStarted(int)` | True once `StartTask` ran for that slot. |
| `IReadOnlyList<bool> TasksDoneList` / `TasksStartedList` | Read-only views of the per-Task flags (one slot per Task index, `MaxAlloc` long). |
| `bool CheckForPreviousTaskDone(int)` | |
| `T TaskState<T>(int)` / `T DecisionState<T>(int)` / `T DecisionState<T>(int, object owner)` where `T : BrainState, new()` | Per-AI typed runtime data, created on first use and reused. Several types can share one slot: a Chance or AND wrapper and the item it wraps each keep their own data. The `owner` overload also separates two objects of the same type on one index (pass `this`). The data is not cleared between states, so reset it in `StartTask` / `PrepareDecision`. |
| `BrainState[] TaskStates` / `DecisionStates` | The raw slots behind the two methods above. |
| `bool CheckIfDecisionsCountDownElapsed(float, int)` / `void ResetDecisionTime(int)` / `void SetTaskStartTime(int)` | Timers. |
| `float[] TasksStartTime, TasksUpdateTime, DecisionsTime` / `BrainVars[] TasksVars, DecisionsVars` | |
| `void AllocateArrays()` | Creates the per-slot arrays once. Awake calls it. Call it yourself only for a Brain built in code that must be used before its Awake. |
| `bool BrainInitialize` | `internal`. |
| `TasksDone`, `TasksStarted`, `DecisionResult` | `internal` arrays. Read them from outside the assembly through `IsTaskDone`, `IsTaskStarted`, `TasksDoneList`, `TasksStartedList` and `AllTasksDone`. |
| `void SetLastWayPoint(Transform)` | |

Shared enums in the namespace:

- `Affected { Self, Target }`
- `ExecuteTask { OnStart, OnUpdate, OnExit }`
- `PlayWhen { PlayOnce, PlayForever, Interrupt }` (from PlayModeTask.cs)

## MTask contract (verbatim signatures)

```csharp
public abstract class MTask : BrainBase                       // BrainBase : ScriptableObject { bool active; string Description; virtual void DrawGizmos(MAnimalBrain brain) }
{
    public abstract string DisplayName { get; }               // "[Category]/[Name]" for the [+] menu
    public IntReference MessageID = new(0);
    public FloatReference UpdateInterval = new(0.2f);
    public bool WaitForPreviousTask = false;

    public virtual void StartTask(MAnimalBrain brain, int index) { }
    public virtual void InternalUpdateTask(MAnimalBrain brain, int index)   // throttles UpdateTask by UpdateInterval
    public virtual void UpdateTask(MAnimalBrain brain, int index) { }
    public virtual void ExitAIState(MAnimalBrain brain, int index) { brain.TaskDone(index); }
    public virtual void OnTargetArrived(MAnimalBrain brain, Transform target, int index) { }
    public virtual void OnPositionArrived(MAnimalBrain brain, Vector3 Position, int index) { }
    public virtual void OnAnimalStateEnter(MAnimalBrain brain, State state, int index) { }
    public virtual void OnAnimalStateExit(MAnimalBrain brain, State state, int index) { }
    public virtual void OnAnimalStanceChange(MAnimalBrain brain, int Stance, int index) { }
    public virtual void OnAnimalModeStart(MAnimalBrain brain, Mode mode, int index) { }
    public virtual void OnAnimalModeEnd(MAnimalBrain brain, Mode mode, int index) { }
    public virtual void OnTargetAnimalStateEnter(MAnimalBrain brain, State state, int index) { }
    public virtual void OnTargetAnimalStateExit(MAnimalBrain brain, State state, int index) { }
    public virtual void OnTargetAnimalStanceChange(MAnimalBrain brain, int Stance, int index) { }
    public virtual void OnTargetAnimalModeStart(MAnimalBrain brain, Mode mode, int index) { }
    public virtual void OnTargetAnimalModeEnd(MAnimalBrain brain, Mode mode, int index) { }
}
```

Rules:

- If you override `ExitAIState`, call `base.ExitAIState(brain, index)`, or call `brain.TaskDone(index)` yourself when needed.
- `ExitAIState` is called on the **active** Tasks of the state, started or not:
  - on a transition to another state;
  - when the Brain is disabled (death included), once, and only if the Brain had started a state.
- `brain.TaskDone` calls made from `ExitAIState` mark the Task done and raise `OnTaskDone`, but do not start the next waiting Task.
- Undo in `ExitAIState` only what `StartTask` changed. Check `brain.IsTaskStarted(index)` first when the Task may still be waiting.

## MAIDecision contract (verbatim signatures)

```csharp
public abstract class MAIDecision : BrainBase
{
    public abstract string DisplayName { get; }
    public enum WSend { None, SendTrue, SendFalse }
    public IntReference DecisionID = new(0);
    public WSend send = WSend.None;
    public FloatReference interval = new(0.2f);
    public bool WaitForAllTasks;
    [Min(-1)] public int waitForTask = -1;

    public abstract bool Decide(MAnimalBrain brain, int Index);
    public virtual void PrepareDecision(MAnimalBrain brain, int Index) { }
    public virtual void FinishDecision(MAnimalBrain brain, int Index) { }
    public virtual void OnAnimalEventDecisionListen(MAnimalBrain brain, MAnimal animal, int Index) { } // self or Target Animal State/Stance/Mode events
}
```

## Custom Task / Decision scripts — where they appear

The AI State's `+` menu lists every non-abstract `MTask` / `MAIDecision` subclass from **any assembly**: your own folder, your own asmdef or Assembly-CSharp. The editor calls `MTools.GetAllTypes<MTask>()`, which reads Unity's `TypeCache`. The entry appears under the class's `DisplayName` ("Category/Name"); the menu is searchable.

| How you add it | Result |
|---|---|
| AI State ▸ `+` ▸ pick the `DisplayName` | A sub-asset inside the AI State (`T_<Class>` / `D_<Class>`). |
| `[CreateAssetMenu]` on the class, create the asset, drag it into a slot (`+ ▸ Empty` adds an empty slot) | A standalone asset that several AI States can share. |

- Keep your scripts outside `Assets/Malbers Animations/`. An asset update replaces that folder.
- An asmdef of your own must reference the `MalbersAnimations` assembly.
- The `+` menu creates a temporary instance of every type to read `DisplayName`, so `DisplayName` must not depend on other fields or assets.
- `internal` members of the Brain (`TasksDone`, `TasksStarted`, `BrainInitialize`) are not reachable from another assembly. Use the public accessors in the API table.

**Script icons (optional, cosmetic).** Built-in Tasks and Decisions show an AI Brain icon in the Project window and the AI State lists. To match them, select your script and set its icon in the Inspector, or copy the `icon:` line from the `.cs.meta` of a shipped Task (for example `PlayModeTask.cs.meta`) or Decision (for example `WaitDecision.cs.meta`). Missing icons have no effect on behaviour.
