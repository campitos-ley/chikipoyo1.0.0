# State Lifecycle — how MAnimal drives a State

Source files (all under `Assets/Malbers Animations/Common/Scripts/Animal Controller/`): `States/State.cs`; `MAnimalLogic.cs` (`Awake`, `OnEnable`, `ResetController`, `OnAnimalMove`, `TryActivateState`, `TryExitActiveState`, `CacheAnimatorState`); `MAnimalVariables.cs` (`ActiveState` / `LastState` / `AnimStateTag` setters); `MAnimalCallBacks.cs` (`State_Activate`, `State_Force`, `State_Replace`...).

## 1. Setup

```
MAnimal.Awake
  for each state in the list:
    clone it (Clone States on)                 → runtime object "<asset> (Runtime)"
    Active / Priority ← the MAnimal list row   → per-character values
    state.AwakeState(animal)                   → hashes ID name, Enter/Exit Tag, Tag Modifiers
                                                 collects Speed Sets that list this ID (if the Speeds tab is empty)
                                                 finds IAnimatorListener components for messages
    Priority == 0 → warning "State [<name>] has priority [0]. Please set a proper priority value"

MAnimal.OnEnable (every enable, including after Sleep/respawn)
  connect Enter Input / Exit Input / ExtraInputs to the input source
  ResetController():
    for each state: InitializeState(); InputValue = false; ResetState(); cooldowns cleared; OnAnimalEnabled()
    start state = Override Start State, else the LAST row of the list
      → activated without waiting for its animation (IsPending false, CanExit true, General applied)
    if a different state was active before the reset (e.g. Death on a respawn): its On Enter/Exit row On Exit event runs

MAnimal.OnDisable
  for each state: ExitState()  (ResetStateValues, ResetState, RestoreAnimalOnExit)
```

## 2. Per-frame loop (`OnAnimatorMove` → `OnAnimalMove`)

```
CacheAnimatorState()                 base layer (0): tag of the NEXT state while transitioning, else the current one
                                     → tag changed: ActiveState.AnimationTagEnter(tagHash)   (see §3)
ActiveState.InputAxisUpdate()        default: animal.InputAxisUpdate()
ActiveState.SetCanExit()             CanExit = !IsPending && !InTransition && Exit Cooldown elapsed
                                              && (Exit On Main ? InCoreAnimation : true)
ActiveState.OnStatePreMove(dt)
SetTargetSpeed(); MoveRotator(); AdditionalSpeed(); AdditionalRotation()
ActiveState.OnStateMove(dt)          ← your movement code
ApplyExternalForce(); active Mode OnAnimatorMove
PlatformMovement(); grounded alignment or GravityLogic()
TryExitActiveState()                 if CanExit && !IsPersistent → ActiveState.TryExitState(dt)
                                     then ActiveState.AutoExitConditions()  (Exit Conditions)
TryActivateState()                   see §4
MovementSystem                       applies AdditivePosition / AdditiveRotation, updates Animator parameters
```

`CanExit` stays true once set until the next activation. `InTransition` means the base layer has a next state.

## 3. Animator ↔ State handshake

| Parameter | Type | Required | Written by | Meaning |
|---|---|---|---|---|
| `State` | int | yes | `ActiveState` setter | Current StateID. Any State transitions use `State Equals <ID>` |
| `StateOn` | trigger | yes | `ActiveState` setter | Fired once per activation. Pair with `State Equals` so re-entering the same state works |
| `LastState` | int | yes | `LastState` setter | Previous StateID (or the queued state's). One state can have per-origin entry animations |
| `StateEnterStatus` | int | yes | `SetEnterStatus` / `Activate(int)` / `SetStateStatusBehaviour` | Entry variant (jump number, ladder top/bottom). Reset to 0 when the core animation starts |
| `StateFloat` | float | yes | `SetFloat` / `animal.State_SetFloat` | Free blend value (fall distance) |
| `StateExitStatus` | int | optional | `SetExitStatus` / `AllowExit(next, status)` / `StateExitBehaviour` / `AllowExitBehaviour` | Which exit animation to play. Reset to 0 when the core animation starts |
| `StateTime` | float | optional | MAnimal | Normalized time (0–1, repeating) of the base-layer animation |
| `StateProfile` | int | optional | `State Profile` field | Alternate animation sets for the same state |

Optional parameters are skipped when missing from the controller. The required ones are part of every AC Animator controller; see `malbers-ac-core` for the full parameter contract.

**Tags** — `AnimationTagEnter(tagHash)` on the active state:

- tag == ID name (**core tag**) → `General.Modify(animal)` every time it is entered; first time per activation: `InCoreAnimation = true`, Enter/Exit Status reset to 0, `GeneralMessage` sent, `IsPending` cleared (fires `OnStateChange`), `Reset Last State` applied, `EnterCoreAnimation()`. Debug line: `[<asset>] Entering Core Animation`.
- tag in `Tag Modifiers` → that entry's modifier every time; `InCoreAnimation = false`; first time per activation: `tagMessages` sent, `IsPending` cleared, `EnterTagAnimation()`. Debug line: `[<asset>] Entering Tag Animation [<tag>]`.
- tag == `Enter Tag` / `Exit Tag` → only exposes `InEnterAnimation` / `InExitAnimation`. Add the same tag to `Tag Modifiers` if it also needs modifiers or should clear `IsPending`.
- untagged (hash 0) → treated like the core tag, plus a console log: `[<asset>] The Current Animation State does not have any animation Tag. The Animation State needs at least the animation Tag [<ID>].`
- any other tag → ignored; the state stays `[Pending]` if it never saw its core or modifier tag.

**Animator behaviours** (`Common/Scripts/Animal Controller/Behaviours/`), added to animation states:

| Behaviour | Fields | Effect |
|---|---|---|
| `AllowExitBehaviour` | `NextState` (StateID, optional), `ExitStatus`, `m_time` (0.8) | On enter sets `IgnoreLowerStates = true`; at normalized time `m_time` calls `animal.State_Allow_Exit(next, ExitStatus)`. Works with `Allow Exit From Anim` |
| `StateExitBehaviour` | `ExitState` (optional), `StateExitStatus`, `m_time` (0.8) | On enter writes `StateExitStatus` and sets `IgnoreLowerStates`; at `m_time` calls `State_Allow_Exit` |
| `SetStateStatusBehaviour` | `StateEnterStatus`, `m_time` (0.8) | Writes `StateEnterStatus` at `m_time` |

## 4. Activation

**The gate — `CanBeActivated`**, evaluated in this order (each failure logs, in orange, when state debugging is on):

1. `ActiveState == null` — `Failed [X] There's no active State [First Creation]`
2. `animal.JustActivateState` — `Another state was just activated`
3. `!Active || IsSleep` — `The State is disabled or Animal is set to Sleep`
4. `ActiveState.Priority > Priority && ActiveState.IgnoreLowerStates` — `... has High Priority and [Ignore Lower States: ON]`
5. `IsActiveState && !CanTransitionToItself` — `State is already active and [Can transition to Self: OFF]`
6. `OnEnterCoolDown` — `State is still in on Enter Cooldown`
7. `OnHoldByReset` — `State [On Hold by Reset]. It needs other states to Reset it`
8. `ActiveState.IsPending` — allowed only if this state's Priority is higher (`Pending [X] Override...`), else `The Current State is Pending..`

**Automatic loop — `MAnimal.TryActivateState()`** (runs after the exit check each frame):

- Skipped entirely while `ActiveState.IsPersistent`, while the playing Ability has `Persistent` on (see `malbers-ac-modes`), or on the frame a state was just activated.
- Walks `states` **in list order**, skipping itself, skipping lower-Priority states when `IgnoreLowerStates`, and honoring `Try Loop`.
- A candidate is considered only when the active state `!IsPending && CanExit`, and the candidate is `Active`, not on enter cooldown, not sleeping, not queued, not on hold, and `EnterConditions.Evaluate(animal) && TryActivate() && TryOverride`. Your `TryActivate()` usually starts with `base.TryActivate()` only for input states; automatic states check their world condition (and may add `CanBeActivated`).
- The **first** passing candidate activates; the loop stops.

**Input path**: input changes → `ActivatebyInput(bool)` sets `InputValue`, returns early when `Exit Input == Enter Input` and the state is already active; on press, if not sleeping / on hold / `LockInput` / just-activated and `CanBeActivated && EnterConditions` → `StatebyInput()` → `TryActivate() && TryOverride` → `Activate()`. With `Reset Input On Failed` the input is cleared when blocked.

**Programmatic**: `animal.State_Activate(ID)` → `CanBeActivated` → `Activate()` (no `TryActivate`, no Enter Conditions; delayed until the current state leaves Pending when called on the same frame as another activation). `animal.State_Force(ID)` → `ForceActivate()` (no gate; ignored only when re-forcing the active state without `Can Transition To Itself`). `animal.State_Allow_Exit(next, status)` allows the active state to exit and activates `next`.

## 5. What `Activate()` does (why `base.Activate()` is mandatory)

```
CheckQueuedState()                   Queue From matched → park on the queue, force ActiveState.AllowExit(), return
active state IsPending → false
animal.LastState = ActiveState       → LastState.ExitState(): ResetStateValues(); ResetState(); RestoreAnimalOnExit();
                                        stop Duration coroutine; On Hold by Reset if Reset From has entries
                                     → Animator LastState int
Check_Queue_States(ID)               a released queued state activates instead (return)
JustActivateState → return           another state already activated this frame
Debugging("Activated")
animal.ActiveState = this            → Animator State int + StateOn, OnStateActivate(int), Sleep From State
                                        re-evaluated for every state, NewActiveState() on every state,
                                        Override Capsule applied/reset, Stance compatibility checked
LastState.PostExitState()
SetSpeed()                           first Speed Set matching the current Stance; none → a temporary set that keeps
                                     the current vertical speed (animal.CustomSpeed = true)
MovementAxisMult = (1,1,1); CanExit = false; CurrentEnterTime = now
Remove Force On Enter → Force_Remove(Force Damping)
IsPending = true  (re-activating itself instead clears AnimStateTag so the tag fires again)
LastState OnExit event → this OnEnter event   (MAnimal ▸ Events ▸ States ▸ On Enter Exit States)
Duration > 0 → coroutine: AllowExit() after Duration ("[Allow Exit] by Duration [n seg]")
Pause On Activate → Debug.Break()
```

`ForceActivate(status)` runs the same sequence as `Activate(status)` — the previous state becomes `LastState`, its exit event and the new enter event fire, the Speed Set and `Disable Modes` are applied, and the state is `IsPending` until its animation starts (so `OnStateChange` is raised like any other activation) — but it skips every activation check, ignores the Queue and the "another state was activated this frame" gate, and clears the anim tag so the Animator tag is read again.

## 6. Exit

`AllowExit()` succeeds only when `CanExit`: it clears `IgnoreLowerStates` and `IsPersistent` and runs `AllowStateExit()`. The state has **not** left yet; the next `TryActivateState()` pass picks the first state in the list that says yes (usually Fall, Locomotion or Idle). `AllowExit(nextID, exitStatus)` writes `StateExitStatus` and, unless `Allow Exit From Anim`, also calls `State_Activate(nextID)`.

Other exit triggers: `Exit Input` (→ `StateExitByInput`, default `if (ExitInputValue) AllowExit()`), `Duration`, Exit Conditions (→ `AutoExitConditions`), `Enable(false)` / `animal.State_Disable(ID)` while active, `AllowExitBehaviour` / `StateExitBehaviour` on the animation.

## 7. Limits tab semantics (runtime)

| Field | Evaluated | Effect |
|---|---|---|
| `Sleep From State` | whenever a state activates | This state `IsSleepFromState` while the active state matches; input and automatic activation ignored |
| `Sleep From Mode` | when a Mode starts/ends | `IsSleepFromMode` while a matching Mode plays |
| `Sleep From Stance` | when the Stance changes | `IsSleepFromStance` while a matching Stance is active |
| `Queue From` | at activation | Active state matches → this state is queued; the active state is told to `AllowExit()`; this state activates when it leaves |
| `Reset From` | at exit | After exiting, `On Hold by Reset` until one of these states activates (`Reset from ResetFrom List` debug line) |
| `No Modes` | when a Mode tries to play | Mode fails: `[<Ability>] Failed to play. [<State>] state won't allow it. (No Modes is set to True)` |

Each list has Include/Exclude; an empty list never matches.

## 8. Speed Sets

`AwakeState` collects every MAnimal Speed Set whose `states` list contains this ID, unless the Speeds tab already lists sets. `SetSpeed()` picks the first set (sorted) whose stances match the current Stance (no stances = default stance). No match → a throw-away set named after the state that keeps the current vertical speed, so an unconfigured state keeps moving at whatever speed the previous state had. `SetSpeedSets(MAnimal)` runs once, in the editor, when the state is added through the `+` menu; built-ins use it to add a default set (Climb, Glide, UnderWater, WallRunVertical, Fly...).

## 9. Events reachable without code

- MAnimal ▸ Events tab ▸ State: `On State Change`, `On State Profile`, `On Enter Exit States` (per-StateID `OnEnter` / `OnExit`).
- `OnStateActivate` (int) fires at activation; `OnStateChange` (int) fires when the state leaves `IsPending` (its animation started).
- Messages: `Messages [<ID>]` / Tag Modifier `tagMessages` go to `IAnimatorListener` components on the character (children too when `Children` is on), or through `SendMessage` with `Use SendMsg`.
- Persistent UnityEvent listeners only run in Play Mode; do not "test" them by invoking in edit mode.
