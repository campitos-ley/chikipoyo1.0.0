# Rider Animator, demo scenes and prefabs

## Rider Animator contract

| Requirement | Where it comes from |
|---|---|
| Layer named `Mounted` (MRider `MountLayer`) | `Horse AnimSet Pro/Resources/Layers/Mount v2.controller` (single layer `Mounted`) |
| `Mount` (bool), `MountSide` (int) | written by MRider |
| `IKLeftFoot`, `IKRightFoot` (float) | curves on the mount/dismount clips; drive the feet-IK weights while mounting/dismounting |
| AC parameters `State`, `StateOn`, `LastState`, `StateEnterStatus`, `Mode`, `ModeOn`, `ModeStatus`, `Vertical`, `Horizontal`, `UpDown`, `Grounded`, `Movement`, `Strafe`, `Stance`, `StateFloat`, `StateTime`, `SpeedMultiplier`, `DeltaAngle`, `Slope`, `AimHorizontal` | forwarded from the **Mount's** MAnimal while riding (same names, same hashes) |

- In Awake MRider sets the `Mounted` layer weight to 1 and plays its `Empty` state.
- MRider only writes parameters that exist in the rider controller; missing ones are skipped silently (no error), so a missing parameter shows up as a rider that never changes pose.
- The `Mounted` layer holds: `Empty`, the `Mount` sub-machine (Mount Animal Left/Right/Back/Above/FrontLeft/FrontRight, Carriage, Wagon, Dragon, Elephant), `Dismount` (the matching Dismount states), Idle/Idles, Locomotion (Locomotion Core, Strafe, Wagon), Jump/Fall/Landing, Swim, Fly (Fly Tree, Fly Strafe), UnderWater, Death, Damage, Actions and Attacks (horse attacks/rears for the rider), Sleep. Stance transitions check `Stance` (e.g. `100` for wagons).
- Mount states carry `MountBehavior` (`MovetoMountPoint` curve, `AnimationMult`); dismount states carry `DismountBehavior` (`findGroundTime`, default 0.6).
- Copy the layer with `Assets ▸ Malbers Animations ▸ Copy Animator Layer` on `Mount v2` then `Paste Animator Layer` on your controller (missing parameters are added; type mismatches are logged and skipped).

Ready-made rider controllers in `Horse AnimSet Pro/2 - Animations/`:

| Controller | Layers | Used by |
|---|---|---|
| `AC Human v6 Rider.controller` | States, Mounted, Left Arm Pose, Right Arm Pose, Mode (Left Arm), Mode (Right Arm), Mode (Both Arms), Modes (Full Body), Mode (Upper Body) | `Rider Base.prefab`, `Rider Base (Super Item).prefab`, `Cowboy (Super Item).prefab` |
| `AC Human v5 Rider.controller` | States, Mounted, Left Arm, Right Arm, Both Arms, Modes (Full Body), Upper Body (Weapons) | older content |
| `AC Human v4 Rider.controller` | older | older content |

Layer order: `Mounted` is layer 1, right after the base `States` layer; the arm-pose and Mode layers (weapons) come after it and are evaluated on top of it.

## Demo scenes — `Horse AnimSet Pro/1 - Demos/`

| Scene | Shows | Rider / Mount prefabs |
|---|---|---|
| `1 - HAP Horse Only` | Player horse, no rider | Horse Realistic / Pegasus / Poly Art / Unicorn |
| `1 - HAP Riding Only` | Plain mount/dismount | `Rider Base (Super Item)` + Horse Realistic / Pegasus |
| `2 - HAP Riding Combat 1 (Holsters)` | Super Item combat on horseback, holsters | `Cowboy (Super Item)` + several horses |
| `2 - HAP Riding Combat 3 (Assasin Creed Style)` | Fast-weapon style combat | `Cowboy (Super Item)` + Horse Realistic |
| `2 - HAP TopDown` | Top-down camera riding + Super Item | `Rider Base (Super Item)` + Horse Realistic |
| `3 - HAP Basic FPS` | First-person rider | `Rider FPC` + Horse Poly Art |
| `3 - HAP Ragdoll` | Ragdoll horse death | Horse Realistic |
| `4 - HAP Mobile`, `4 - HAP Mobile Pegasus` | Mobile UI (MEvents, no MInputLink on the rider) | `Rider Base Mobile (Super Item)`, `Cowboy (Mobile)`, mobile horses/wagons |
| `5 - HAP AI Sample` | AI horse carrying the rider (Mount AI on, Mount Input off, Start Mounted) | `Cowboy (Super Item)` + `Horse AI` |
| `5 - HAP AI Pegassus Travel` | AI flying mount | `Cowboy (Super Item)` + Pegasus |
| `5 - HAP AI Sample Carriage` | AI carriage | carriage prefabs |
| `5 - HAP Point Click` | Click-to-move with an AI horse | `Horse AI` |
| `6 - HAP Mine Craft` | Stylised horse | `Horse Mine Craft` (old input) |
| `7 - HAP Wagon` | Wagons | `Cowboy (Combat)` + `Single Wagon Horse`, `Double Wagon Horses`, `Western Wagon` |
| `8 - HAP Call Horse` | Call Mount / Stored Mount | `Cowboy (Combat)` + `Horse AI` |

Rideable animals of other packs usually ship a `<Animal> Rideable.unity` next to the prefab in `4 - Rideable (Requires HAP)` folders (Forest Pack, Birds, Savannah elephant/rhino, Pets, Dragons, Horned Monster).

## Prefabs — `Horse AnimSet Pro/4 - Prefabs/`

| Prefab | Role |
|---|---|
| `Montura.prefab` | Base mount: `Mount` + `Mount Triggers` (Left, Right, Front Left, Front Right, Back, Above) + `Mount Base`/`MountPoint` + feet/knee IK + nested `On Mount` camera object |
| `Mount Points.prefab`, `Mount Triggers.prefab` | Loose copies of the point/trigger rigs to drop on a new animal |
| `Horses/Horse Base New Input.prefab` | Montura + MInputLink horse base; parent of `Horse Realistic`, `Horse Poly Art` |
| `Horses/Horse Realistic.prefab` | Main horse; parent of `Horse AI`, `Horse Realistic Pegasus`, `Horse Unicorn` |
| `Horses/Old Input/*` | Legacy `MalbersInput` versions |
| `Rider/*` | See SKILL.md Workflow A |
| `Wagon/*` | See [wagons.md](wagons.md) |
| `UI/Mount UI.prefab` | Mount/dismount prompt driven by the `Rider Mount UI` / `Rider Dismount UI` MEvents |

## HAP scriptable assets — `Horse AnimSet Pro/3 - Assets/`

- `Variables/`: BoolVars `Can Mount`, `Can Dismount`, `Can Call Mount` (bound to MRider Exposed Values), MountSide IntVars, `NonRider Inputs`, `RC Combat Mode`.
- `Events/Rider/`: MEvents `Rider Can Mount`, `Rider Can Dismount`, `Rider Can Call Mount`, `Rider Mount UI`, `Rider Dismount UI`, `Rider Set Mount`, `Rider Set Dismount`, `Rider is Riding`.
- `States/Horse/`: horse State assets (Idle, Locomotion, Jump, Fall, Fly, Swim, Death, carriage Idle/Locomotion, Glide).

These MEvents are global: use them on the player only (per-player scoping with MEvent sender/owner filter is covered by `malbers-ac-events-scriptables`).
