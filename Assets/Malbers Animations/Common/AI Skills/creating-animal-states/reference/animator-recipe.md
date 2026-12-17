# Animator Recipe — building the Animator side of a State

AC reads State tags from the **base layer (layer 0)** only. Every State is one sub-state machine there, entered from the base layer's **Any State**. The script never plays animations itself: activating the State writes the `State` int and fires the `StateOn` trigger, and the Animator follows.

## Layouts by animation set

Pick the layout from the clips **the user gave you** ([intake-questions.md](intake-questions.md#3-animations-)). No clips, no Animator work: every animation state below needs a clip the user named. The tiers, the clips each one needs and the shipped sub-state machines to copy (from a single loop up to Free Climb and Ladder) are in [animation-sets.md](animation-sets.md).

| Clips | Layout inside the sub-state machine | Notes |
|---|---|---|
| Loop only | `Loop` (default) | Simplest. Exit = the next state's Any State takes over |
| One-shot (vault, roll, kick-off) | `Action` (default, not looping) + `AllowExitBehaviour` at ~0.8 | The animation decides when the State may leave. Or set `Duration` on the State |
| Enter + Loop | `Enter` → `Loop` by exit time (0.9, 0.1 s blend) | Enter Tag optional (exposes `InEnterAnimation`) |
| Enter + Loop + Exit | `Enter` → `Loop` → `Exit` (`StateExitStatus Equals 1`) + `AllowExitBehaviour` on `Exit` | Code calls `SetExitStatus(1)` while still active; the clip allows exit near its end |
| Several exits (landed / blocked / cancelled) | `Loop` → `Exit A` (`StateExitStatus == 1`), `Exit B` (`== 2`)... | One Exit Status per reason, chosen in `TryExitState()` |
| Entry variants (top/bottom, left/right, jump number) | Entry transitions on `StateEnterStatus` | Set with `Activate(status)` / `SetEnterStatus()` before the animation starts; reset to 0 when the core animation begins |
| Directional / speed-driven movement | Blend tree on `Vertical` / `Horizontal` (and `UpDown` for 3D) | Same parameters Locomotion uses; speeds come from the Speed Set |
| Continuous value (charge, distance, height) | Blend tree on `StateFloat` | Code writes `SetFloat()` / `SetFloatSmooth()` |
| Different entry per previous state | **Entry transitions inside the sub-state machine** on `LastState` (shipped `Fall`: `LastState == 1` → `Fall From Edge`) | Entry transitions are checked top to bottom; the default state is used when none matches. An extra Any State transition with `LastState Equals <prev ID>` also works (shipped `Climb From Water`), but it must sit **above** the generic one in the Any State list |
| Alternate animation sets for the same State (broom vs wings) | Entry transitions on `StateProfile` | `State Profile` field on the State |
| Random pick between clips | Entry transitions on `Random` (shipped `Death`) | The `Random` int is written by a `RandomBehavior` Animator behaviour (`Common/Scripts/Behaviors/`) placed on a state or sub-state machine that plays before the pick |

## Exact settings

**Any State → sub-state machine** (the values AC's own controller builders use):

| Setting | Value |
|---|---|
| Conditions | `StateOn` (trigger) **and** `State Equals <ID>` (+ `LastState Equals <prev>` for per-origin variants) |
| Has Exit Time | off |
| Transition Duration | 0.2 (fixed duration) |
| Offset | 0 |
| Interruption Source | **Destination** |
| Can Transition To Self | on (needed when the State re-activates itself, e.g. multi-jump) |

**Tags**: every animation state inside the sub-state machine gets the tag `<StateIDName>`, or a tag listed in the State's `Enter Tag` / `Exit Tag` / `Tag Modifiers`. An untagged state logs `The Current Animation State does not have any animation Tag`; a state with an unknown tag leaves the State `[Pending]` forever.

**Leaving the State**: no exit transition is required. When the next State activates, `StateOn` fires again and *its* Any State transition takes over. Add `State NotEquals <ID>` → Exit transitions only if you want the sub-state machine to fall back through the Exit node (rarely needed).

**Write Defaults / Foot IK**: match the rest of the controller (most states in the shipped AC controllers have Write Defaults on and Foot IK off). Mixing Write Defaults on and off in one layer causes popping.

**Root motion clips**: import with `Root Transform Rotation / Position (Y)` baked as the rest of the character's clips; set `Loop Time` (+ `Loop Pose`) on loops. The State's `RootMotion` flag decides whether the root motion is used.

## Animator behaviours (`Common/Scripts/Animal Controller/Behaviours/`)

| Behaviour | Put it on | Fields | Effect |
|---|---|---|---|
| `AllowExitBehaviour` | Last clip of a one-shot or the Exit clip | `NextState` (optional), `ExitStatus`, `m_time` (0.8) | Keeps `IgnoreLowerStates` on while playing, then calls `State_Allow_Exit(next, status)` at `m_time` |
| `StateExitBehaviour` | Exit clip | `ExitState` (optional), `StateExitStatus`, `m_time` (0.8) | Writes `StateExitStatus` on enter, allows exit at `m_time` |
| `SetStateStatusBehaviour` | Any clip | `StateEnterStatus`, `m_time` (0.8) | Writes `StateEnterStatus` at `m_time` |

With the State's `Allow Exit From Anim` on, only these behaviours can allow exit; code calls to `AllowExit(next, status)` are ignored.

## Building it

### With Editor access (agent)

Copy [../templates/Editor/StateAnimatorSetup.cs.txt](../templates/Editor/StateAnimatorSetup.cs.txt) into an Editor folder that can see the `MalbersAnimations` assembly (e.g. `Assets/Malbers Animations/Common/Scripts/Editor/Custom/`), let Unity compile, then call it from an editor script or an "execute code" tool:

```csharp
var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/.../MyHorse.controller");
UnityEngine.Debug.Log(MalbersAnimations.Controller.StateAnimatorSetup.Report(controller));          // 1. what is there
UnityEngine.Debug.Log(MalbersAnimations.Controller.StateAnimatorSetup.ListClips("Assets/.../Dash")); // 2. clips to choose from
```

After the user confirmed the design sheet:

```csharp
var id    = UnityEditor.AssetDatabase.LoadAssetAtPath<MalbersAnimations.StateID>("Assets/.../StatesID/Dash.asset");
var loop  = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>("Assets/.../Horse_Dash.anim");
var stop  = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>("Assets/.../Horse_DashStop.anim");
MalbersAnimations.Controller.StateAnimatorSetup.Build(controller, id, loop, enter: null, exit: stop, exitStatus: 1);
UnityEngine.Debug.Log(MalbersAnimations.Controller.StateAnimatorSetup.Report(controller));          // 3. check the result
```

Clips inside an FBX are sub-assets: load them with `AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()` and pick by name. `Build()` refuses to touch an existing sub-state machine of the same name and is one Undo step. Never hand-edit the `.controller` YAML.

More complex sets are added on top of what `Build()` made, one call per clip group:

```csharp
// Tier 3: the loop becomes a blend tree (clips and thresholds/positions in the same order)
StateAnimatorSetup.SetLoopBlendTree1D(controller, id, "Horizontal", new[] { left, forward, right }, new[] { -1f, 0f, 1f });
StateAnimatorSetup.SetLoopBlendTree2D(controller, id, "Horizontal", "Vertical", clips, positions);

// Tier 4-5: another first animation, picked on entry by an int parameter (StateEnterStatus, LastState, StateProfile)
StateAnimatorSetup.AddEntryVariant(controller, id, enterFromAir, "LastState", 3);          // came from Fall
StateAnimatorSetup.AddEntryVariant(controller, id, enterTop, "StateEnterStatus", 2, "CrawlStart"); // own tag = a Tag Modifier row on the State

// Tier 4-5: another exit animation for StateExitStatus == 2 (gets its own AllowExitBehaviour)
StateAnimatorSetup.AddExitVariant(controller, id, exitBlocked, 2);
```

A tag other than the StateID name must exist on the State as `Enter Tag`, `Exit Tag` or a `Tag Modifiers` row (Tags tab), otherwise the State loses its core animation while that clip plays. Anything these helpers do not cover (per-side idles, cycle-phase exits like the shipped `Ladder`) is built in the Animator window or with the `UnityEditor.Animations` API.

### By hand (user)

1. Open the character's Animator controller, select the **base layer** (layer 0).
2. Right-click ▸ **Create Sub-State Machine**, name it `<StateIDName>`.
3. Inside it, drag the clips in; set the default state (orange) to the first clip.
4. Select each animation state ▸ **Tag** = `<StateIDName>`.
5. Add the internal transitions from the layout table (Enter → Loop by exit time, Loop → Exit on `StateExitStatus`).
6. Back at the layer root: right-click **Any State** ▸ Make Transition ▸ the sub-state machine. Add conditions `StateOn` and `State Equals <ID>`; apply the settings table above.
7. Optional: add `AllowExitBehaviour` to the last clip of a one-shot.

## Checklist

- [ ] Sub-state machine on layer 0, named after the State
- [ ] Every animation state inside is tagged
- [ ] Any State transition: `StateOn` + `State Equals <ID>`, no exit time, interruption Destination
- [ ] Every animation state uses a clip the user provided (placeholders, if the user asked for them, are listed in the report)
- [ ] Per-origin (`LastState`) entries: entry transitions inside the sub-state machine, or Any State transitions above the generic one
- [ ] Loops loop; one-shots have an exit path (`AllowExitBehaviour`, `Duration` or code)
- [ ] Every `StateExitStatus` / `StateEnterStatus` value the code writes has a transition that uses it
