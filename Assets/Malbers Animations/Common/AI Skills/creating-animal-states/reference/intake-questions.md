# Intake Questions — what to ask before building a State

Ask these **before writing any code**. A State touches four things at once (script, StateID, Animator, MAnimal list), and a wrong guess in any of them shows up as "stuck in `[Pending]`" or "never exits", which is slow to debug.

How to ask:

- Ask in **one message**, grouped, and only the questions you cannot answer yourself. With Unity Editor access, look things up first (character, controller, existing states, clips) and ask the user to confirm instead of asking from scratch.
- Every question has a **default**. If the user says "you decide", use it and list the defaults you picked in the design sheet.
- **Blocking** questions (marked ★) must be answered or confirmed. Everything else can fall back to its default.
- After the answers, fill in the [State Design Sheet](#state-design-sheet) and show it to the user before building.

---

## 1. Is it really a State? ★

| Question | Why | Default |
|---|---|---|
| Does the character stop doing what it was doing (walking, falling, swimming) for the whole action, and does it own movement/gravity/collider while it lasts? | Yes → **State**. No, it plays **on top of** the current state (attack, emote, hit reaction, pick-up, dodge that keeps locomotion rules) → **Mode** (`malbers-ac-modes`). A posture that keeps the same rules but swaps animations/speeds (crouch, sneak, aim) → **Stance** | Ask |
| Is it a variant of a built-in state (a different jump, a slower swim)? | Tune or duplicate the built-in instead of writing a class ([built-in-states.md](built-in-states.md)) | Ask |

## 2. Identity ★

| Question | Why | Default |
|---|---|---|
| Name of the state (one word, PascalCase: `Dash`, `Hover`, `Crawl`) | Becomes the class name, the StateID asset name and the Animator tag. They must match exactly | Ask |
| Which character(s)? Prefab path or scene object | Each character has its own MAnimal list and Animator controller | Ask |
| Does the StateID already exist? | Reuse it; never make a second asset with the same name | Look it up |
| Should other characters share the same state asset? | Shared asset = shared tuning. Separate asset per character otherwise | Separate per character |

## 3. Animations ★

**A State cannot exist without animations, and the user provides them.** The agent never creates, generates or guesses clips. No clips named by the user → do not build the Animator part: finish the design sheet, hand over the clip list from [animation-sets.md](animation-sets.md#clip-list-to-send-to-an-animator) and stop.

This is the part users forget. Ask for the clips by **role**, not just "send me the animations", then pick the **tier** (single loop → one-shot → blend tree → enter/loop/exit → variants → authored steps + IK) from [animation-sets.md](animation-sets.md). The clips decide the tier; never design a tier the clips cannot fill.

| Question | Why | Default |
|---|---|---|
| Which clips exist for this state? Ask per role: **Enter** (start), **Loop** (main / sustain), **Exit** (end / recover), **Exit variants** (landed, blocked, cancelled), **Directional set** (forward / back / left / right, or 8-way), **Idle-in-state** (e.g. hover idle vs hover move) | Decides the tier, the sub-state machine layout and how many `StateExitStatus` / `StateFloat` values you need | Ask (at least one clip) |
| For clips that travel (vault, climb cycle, ledge pull-up): what height / distance / angle was each authored for? | Activation range, alignment, ladder step distance | Ask |
| Where are they? (folder, FBX, or already in the Animator) | Lets the agent list them (`StateAnimatorSetup.ListClips(folder)`) | Ask |
| Humanoid or Generic rig? Same rig as the character? | Humanoid clips retarget; Generic clips need the exact same skeleton | Same as character |
| Do the clips have **root motion** (the character moves in the clip) or are they **in place**? | Root motion → `RootMotion` on, code adds little. In place → `RootMotion` off, the script or a Speed Set moves the character | Ask |
| Which clips loop? Is Loop Time / Loop Pose set in the import settings? | A non-looping "loop" clip freezes on its last frame | Loop clip loops, others don't |
| Does the motion need to be mirrored (left/right from one clip)? | Animator state `Mirror` or a `StateEnterStatus` side value (WallRun uses 1 / -1) | No |
| Should the clip speed follow the movement speed? | Speed multiplier parameter on the animation state | No |
| Is there a different animation depending on where it was entered from (from Fall vs from Locomotion)? | Entry transitions inside the sub-state machine with a `LastState` condition | No |
| Missing clips: stop and send the clip list, or (only if the user asks) test the logic with placeholder clips the user names? | Placeholders hide wrong poses, lengths and root motion; they must be listed as placeholders in the design sheet and the final report | Stop and send the clip list |

## 4. Activation ★

| Question | Why | Default |
|---|---|---|
| How does it start? **Input** (a button), **Automatic** (a world condition: wall ahead, water, slope, height), **Programmatic** (a Zone, trigger, UnityEvent, another script, AI) | Picks `Enter Input` vs a `TryActivate()` override vs `State_Activate(ID)` | Input |
| Input: which input name? Does it already exist on the character's input component (MInputLink / MalbersInput)? Press or hold? | `Enter Input` must match the input name. Hold-to-stay needs exit on release | Press, new input named after the state |
| Automatic: what exactly is detected? (layer, tag, distance, angle, height above ground, speed) | Becomes the raycast / check in `TryActivate()` | Ask |
| From which states can it start? (only grounded? also in the air? not while swimming?) | `Sleep From State` (Include/Exclude) | Idle + Locomotion only |
| Blocked while any Mode plays (attacking, using an item)? While a Stance is active? | `Sleep From Mode`, `Sleep From Stance` | Not blocked |
| Re-entry delay? | `Enter Cooldown` | 0 s |
| Only once until something resets it (one air-dash per jump)? | `Reset From` (e.g. Idle, Locomotion) | No |
| Should it wait for the current state to finish instead of interrupting? | `Queue From` | No |

## 5. Behaviour while active

| Question | Why | Default |
|---|---|---|
| Who moves the character? **Animation** (root motion), **code** (fixed speed/direction), **player input** (steerable), or **physics** (gravity, impulse) | `RootMotion`, `AdditivePosition` writes, Speed Set, `Gravity` flag | Root motion if the clips have it, else player input + Speed Set |
| Can the player steer / rotate during it? Camera-relative or character-relative? | `LockMovement`, `LockInput`, `UseCameraInput` | Steerable |
| Speeds: how fast (walk/trot/run equivalents)? Can it sprint? | Own Speed Set (`SetSpeedSets`) and `Sprint` flag | One speed, no sprint |
| On the ground, in the air, or free 3D (flying/underwater)? Align to slopes? | `Grounded`, `OrientToGround`, `Gravity`, `FreeMovement`, `CustomRotation` | Grounded + orient to ground |
| Collider change (lower for crawl, smaller for a roll)? | `Override Capsule` | No |
| Can attacks / items be used during it? | `No Modes`, `Disable Modes` | Allowed |
| Which Stances are allowed inside it? | `Allowed Stances` | All |
| Strafing? | `Can Strafe` + strafe animations | No |
| Must nothing else interrupt it (only higher states)? Must *nothing at all* interrupt it? | `Ignore Lower States` vs `Persistent` | Ignore Lower States on for one-shot actions |
| IK during the state (hands on a wall, feet off)? | IK Manager weights by state (`malbers-ac-ik-aim`) | None |
| Sounds / VFX / UnityEvents on enter/exit? | MAnimal ▸ Events ▸ `On Enter Exit States`, Animator messages | None |

## 6. Exit ★

Every state needs at least one exit path, or the character is stuck forever.

| Question | Why | Default |
|---|---|---|
| What ends it? **Time** (seconds), **Animation end**, **Input released / pressed again**, **Condition lost** (no wall, no ground, out of water), **Obstacle**, **Landing** | Picks `Duration`, `AllowExitBehaviour` on the last clip, `Exit Input`, or `TryExitState()` branches | Animation end for one-shots, input release for holds |
| What should it go to afterwards? (whatever fits — usually Idle/Locomotion — or a forced one like Fall) | `AllowExit()` vs `AllowExit(StateEnum.Fall)` | Let AC decide |
| Different exit animations per reason (landed vs blocked vs cancelled)? | One `StateExitStatus` value per reason | One exit |
| Minimum time before it may exit? | `Exit Cooldown` | 0 s |
| What happens if it loses the ground mid-state? | Usually exit to Fall | Exit to Fall |

## 7. Priority and the rest of the list

| Question | Why | Default |
|---|---|---|
| Which states should it beat, and which should beat it? (e.g. above Locomotion, below Fall and Death) | Row order on the MAnimal list | Just above Locomotion/Jump for ground actions; above Fall for air actions |
| Should Death still interrupt it? | Death must stay above it; avoid `Persistent` | Yes |

## 8. Who uses it

| Question | Why | Default |
|---|---|---|
| Player only, AI only, or both? | AI activates through Brain tasks / `State_Activate`, needs no input (`malbers-ac-ai`) | Player |
| Network / multiplayer? | Programmatic activation from the network layer; avoid randomness in `TryActivate` | No |

## 9. Delivery

| Question | Why | Default |
|---|---|---|
| Where should the script go? | Inside the `MalbersAnimations` assembly (`Common/Scripts/`, not `Editor/`) so it can override `internal` members such as `Reset()` | `Common/Scripts/Animal Controller/States/Custom/` |
| Should the agent build the Animator part, or will the user do it by hand? | Building it needs Editor access; by hand needs a step list | Agent builds it if it has Editor access |
| May the agent enter Play Mode to test? | Never assume; always ask | No — compile check only |

---

## State Design Sheet

Fill this in from the answers and show it to the user before building. Every line maps to one build step.

```text
State name / StateID ........ Dash  (ID: new, next free ≥ 20)
Character(s) ................ Assets/.../MyHorse.prefab  (controller: MyHorse.controller)
Type ......................... State (not a Mode: it replaces locomotion for its duration)
Animations (from the user) ... Assets/.../Anims/Dash.fbx           tier 4: loop + exit
  Enter ...................... none
  Loop ....................... Horse_Dash (in place, loops)            tag: Dash
  Exit ....................... Horse_DashStop  → StateExitStatus 1     tag: Dash
  Variants / LastState ....... none
  Placeholders ............... none
Activation ................... Input "Dash" (press), only from Idle/Locomotion (Sleep From State: Exclude Idle, Locomotion)
Cooldowns .................... Enter 0.5 s / Exit 0 s
Movement ..................... code: forward 8 m/s, steer locked, gravity off, grounded + orient to ground
General modifier ............. RootMotion on, Grounded on, OrientToGround on, Gravity off, +Pos on, LockMovement on, LockInput on, IgnoreLowerStates on
Collider ..................... unchanged
Modes / Stances .............. No Modes off; all stances
Exit ......................... time 0.4 s → AllowExit(); obstacle → AllowExit(-1, 1); ground lost → AllowExit(Fall)
Priority ..................... above Locomotion and Jump, below Fall and Death
Users ........................ Player + AI (State_Activate)
Script path .................. Assets/Malbers Animations/Common/Scripts/Animal Controller/States/Custom/Dash.cs.txt
Defaults chosen by the agent . Enter cooldown, obstacle ray 0.6, exit status 1
Testing ...................... compile only (no Play Mode unless the user asks)
```
