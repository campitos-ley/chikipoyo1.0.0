# MAnimal Scripting Cookbook

All snippets assume:

```csharp
using MalbersAnimations;             // IDs, StateID, ModeID, StanceID, MAction, Tag, Tags, Delay_Action
using MalbersAnimations.Controller;  // MAnimal, State, Mode, MSpeed
using UnityEngine;
```

and a reference `MAnimal animal`. Reference ID **assets** in serialized fields (drag from `Assets/Malbers Animations/Common/Scriptable Assets/IDs/`) instead of hard-coding ints; compare IDs by their `int` (`.ID`), not by object reference. A full compilable example is in [../templates/AnimalScriptingExample.cs.txt](../templates/AnimalScriptingExample.cs.txt).

## 1. Get the animal / the player

```csharp
animal = GetComponentInParent<MAnimal>();                 // on the character or a child

[SerializeField] Tag playerTag;                           // Scriptable Assets/Tags/Player.asset
var playerGO = Tags.GameObjectbyTagFirst(playerTag);      // Malbers Tag, needs a Tags component on the player
var player = playerGO ? playerGO.GetComponentInParent<MAnimal>() : null; // the Tags component may sit on a child

bool isPlayer = other.HasMalbersTagInParent(playerTag);   // "is this collider/GameObject part of a player?" (Tags on it or a parent)
bool hasTag   = animal.gameObject.HasMalbersTagInChildren(playerTag); // Tags anywhere under the character

foreach (var a in MAnimal.Animals) { /* every enabled animal */ }
```

There is no "main player" singleton; local multiplayer = several objects with the Player tag. The `HasMalbersTag...` extensions exist for `GameObject`, `Transform` and `Component`.

## 2. Make it jump

```csharp
[SerializeField] StateID jump;                            // IDs/StatesID/Jump (int 2)

animal.State_Activate(jump);                              // activates if CanBeActivated (priority, cooldown, not sleeping)
```

To behave exactly like the player pressing the button (respects `LockInput`, Enter Conditions, and lets input-held jumps read the button), send the input and release it later:

```csharp
animal.State_Activate_by_Input(jump, true);
// ... next frame or on button up
animal.State_Activate_by_Input(jump, false);
```

## 3. Force a state / leave the current one

```csharp
animal.State_Force(deathID);                              // ignores enabled flag, conditions and the Queue
animal.State_Force(flyID.ID, enterStatus: 1);             // with StateEnterStatus
// A forced state is still Pending until its animation starts: OnStateChange fires then, and LastState is the state it replaced.

animal.State_AllowExit();                                 // let lower states take over (only when the state CanExit)
animal.State_Allow_Exit(StateEnum.Fall);                  // allow exit, then activate Fall

animal.State_Disable(jump);                               // e.g. no jumping indoors
animal.State_Enable(jump);
```

## 4. Play an attack / action (Mode)

```csharp
[SerializeField] ModeID attack1;                          // IDs/ModeID/Attack1 (1)
[SerializeField] ModeID action;                           // IDs/ModeID/Action (4)
[SerializeField] MAction eat;                             // IDs/Actions/(2) Eat

bool ok = animal.Mode_TryActivate(attack1.ID, 2);         // ability index 2; -99 = random ability
animal.Mode_TryActivate(action.ID, eat.ID);               // Action mode + MAction id  ==  Animator Mode 4002
animal.Mode_Activate(4002);                               // same, combined int (no return value)

animal.Mode_ForceActivate(attack1.ID, 1);                 // interrupts the current mode (not a higher-priority one)
animal.Mode_TryActivate(attack1.ID, 1, AbilityStatus.ActiveByTime, 2f); // play for 2 seconds

if (animal.IsPlayingMode) animal.Mode_Interrupt();        // ModeStatus = -2
animal.Mode_Stop();
```

The ability index is the `Index` of the Ability inside that Mode on this animal (check the Modes tab). `0` plays nothing.

## 5. Do something when a mode ends

```csharp
void OnEnable()  => animal.OnModeEnd.AddListener(OnModeEnd);
void OnDisable() => animal.OnModeEnd.RemoveListener(OnModeEnd);

void OnModeEnd(int modeID, int ability)
{
    if (modeID != attack1.ID) return;
    // Never start another Mode synchronously here: the ActiveMode setter is still running.
    this.Delay_Action(() => animal.Mode_TryActivate(attack1.ID, ability + 1));
}
```

## 6. Change speed

```csharp
animal.SpeedSet_Set_Active("Ground", 3);                  // 1-based index: 1 Walk, 2 Trot, 3 Run (names from the Speeds tab)
animal.SpeedSet_Set_Active("Ground", "Run");              // by MSpeed name (case-insensitive; only sets of the Speeds tab)
animal.SpeedUp(); animal.SpeedDown();                     // limited by the set's Top Index
animal.Speed_SetTopIndex("Ground", 2);                    // cannot go faster than Trot
animal.Speed_Lock("Ground", true, 1);                     // force walk (e.g. inside a village)
animal.Speed_Lock("Ground", false);
animal.Sprint = true;                                     // sprint input (needs Can Sprint, movement, state allowing it)
animal.TimeMultiplier = 0.3f;                             // local slow motion
```

## 7. Stances

```csharp
[SerializeField] StanceID crouch;                         // IDs/StanceID/Crouch (7)
animal.Stance_Toggle(crouch);
animal.Stance_Set(crouch);
animal.Stance_Reset();                                    // back to the Default Stance
animal.Stance_SetPersistent(crouch);                      // survives state changes that would reset it
bool crouched = animal.Stance.ID == crouch.ID;
```

The stance must exist in the animal's Stances list, and needs a matching Speed Set / animations.

## 8. Strafe

```csharp
animal.CanStrafe = true;     // General ▸ Strafing ▸ Can Strafe
animal.Strafe = true;        // effective only if the active State and Stance also allow strafing; needs an Aim component
animal.Strafe_Toggle();
```

## 9. Lock the character for a cutscene / dialogue

```csharp
animal.StopMoving();         // clear the current input axis
animal.Lock(true);           // LockInput + LockMovement (animations keep playing, gravity/ground still run)
// ...
animal.Lock(false);
```

| Need | Use |
|---|---|
| Block buttons only | `animal.LockInput = true` |
| Block movement only | `animal.LockMovement = true` |
| Controller off but component enabled (Timeline drives the Animator root motion) | `animal.Sleep = true` |
| Timeline / Playable owns the character | `animal.SetTimeline(true)` (Sleep + stop mode; kinematic Rigidbody only when `Kinematic Timeline` is on in Advanced ▸ Extras, which is the default); `SetTimeline(false)` restores the Rigidbody, gravity and state checks. A kinematic animal is ignored by `Zone2` triggers |
| Fully disable | `animal.DisableAnimal()` (component + input source) |

## 10. Teleport

```csharp
animal.Teleport(spawnPoint.position);
animal.TeleportRot(spawnPoint);            // position + rotation (ignored while Sleep)
animal.OnTeleport.AddListener(OnTeleported);          // void OnTeleported(Vector3 newPosition) — e.g. snap your camera
```

A second teleport within 5 frames is ignored. Teleporting while in the air clears the fall (distance counted for fall damage, stored gravity and vertical momentum), so the character does not land with the damage or speed of the old place.

## 11. Drive movement from code (no AI component)

```csharp
animal.SetInputAxis(new Vector3(0, 0, 1));       // like a stick pushed forward (camera relative if Camera Input is on)
animal.UseCameraInput = false;                   // world/character relative input instead
animal.Move(worldDirection);                     // AI style: walk toward a world direction
animal.RotateAtDirection(worldDirection);        // turn in place
animal.StopMoving();
```

Override player input for one frame at the right moment of the pipeline:

```csharp
void OnEnable()  => animal.PreInput += OverrideInput;
void OnDisable() => animal.PreInput -= OverrideInput;
void OverrideInput(MAnimal a) { if (forceForward) a.SetInputAxis(Vector3.forward); }
```

For navigation use `MAnimalAIControl` (`malbers-ac-ai`) instead of hand-written steering.

## 12. Push the character (wind, jump pad, knockback)

```csharp
animal.Force_Add(Vector3.up + transform.forward, 12f, 5f, true); // Direction, Force, Acceleration, ResetGravity
animal.Force_Remove(Acceleration: 2f);           // 0 = remove instantly
```

## 13. React to state / ground / speed changes

```csharp
void OnEnable()
{
    animal.OnStateChange.AddListener(OnStateChanged);   // state entered its animation
    animal.OnGrounded.AddListener(OnGrounded);
    animal.OnSpeedChange.AddListener(OnSpeed);
    animal.OnStanceChange.AddListener(OnStance);
}
void OnDisable() { /* RemoveListener for each */ }

void OnStateChanged(int stateID) { if (stateID == StateEnum.Fall) { /* ... */ } }
void OnGrounded(bool grounded)   { }
void OnSpeed(MSpeed speed)       { Debug.Log(speed.name); }
void OnStance(int stanceID)      { }
```

Per-state enter/exit from code (the row for that StateID in Events ▸ State ▸ On Enter Exit States is created on demand):

```csharp
animal.State_EnterEvent_AddListener(swimID, OnStartSwimming);
animal.State_ExitEvent_AddListener(swimID, OnStopSwimming);
```

## 14. Query the current situation

```csharp
int state   = animal.ActiveStateID.ID;       // or animal.ActiveState (runtime clone)
bool air    = !animal.Grounded;
bool acting = animal.IsPlayingMode;          // animal.ActiveMode?.ID, animal.ModeAbility (e.g. 1002)
int speed   = animal.CurrentSpeedIndex;      // animal.CurrentSpeedSet.name
float horizontalSpeed = animal.HorizontalSpeed;
bool moving = animal.MovementDetected;
var jumpState = animal.State_Get<JumpBasic>();   // typed access to a runtime state (null if not present)
```

## 15. Swap a state at runtime

```csharp
[SerializeField] State newJump;              // a State asset with the same StateID
animal.State_Replace(newJump);               // cloned when Clone States is on; re-activated if it was active
```

See the demo scene `Assets/Malbers Animations/Animal Controller/1 - Demos/-- 01 Main Demos --/9 - Replace States At Runtime.unity`.

## 16. Wire from the inspector (no code)

UnityEvents cannot pass two arguments, so MAnimal exposes "pin" pairs:

| Goal | Persistent calls, in order |
|---|---|
| Button activates a state | `MAnimal.State_Pin(StateID)` then `MAnimal.State_Pin_ByInput(bool dynamic)` |
| Button plays a mode | `MAnimal.Mode_Pin(ModeID)` then `MAnimal.Mode_Pin_Input(bool dynamic)` or `Mode_Pin_AbilityActivate(int)` |
| Play Action Eat | `MAnimal.Mode_Activate(int)` with `4002` |
| Set a stance | `MAnimal.Stance_Set(StanceID)` / `Stance_Toggle(StanceID)` |

Or use Reactions (`StateReaction`, `ModeReaction`, `StanceReaction`, `SpeedReaction`, `StrafeReaction`, `TeleportReaction`, `MovementReaction`, `GravityReaction`, `ForceReaction`, `ZoneForceReaction`) inside any `Reaction2` field — see `malbers-ac-events-scriptables`. A trigger volume that applies them is a `Zone2` (see `pipeline-speeds-zones.md`).
