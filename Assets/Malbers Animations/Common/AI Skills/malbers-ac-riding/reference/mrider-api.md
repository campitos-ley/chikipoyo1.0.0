# MRider reference

`MalbersAnimations.HAP.MRider : MonoBehaviour, IAnimatorListener, IRider`
Menu `Malbers/Riding/Rider`, `[DefaultExecutionOrder(-50)]`. File: `Common/Scripts/Riding System/Rider/MRider.cs`.
`RiderFPC : MRider` (`Malbers/Riding/Rider FPS`) overrides `MountAnimal()`/`DismountAnimal()` with a timed lerp (`MountTime`, `MountAnim`, `DismountAnim`, `DismountOffset`, `FollowRotation`) instead of mount animations.

## Inspector (tabs: General · Events · Reactions · Advanced · Debug)

### General
| Label | Field | Default | Notes |
|---|---|---|---|
| Start Mounted | `StartMounted` (BoolReference) | false | Mounts the Stored Mount one frame after OnEnable (instant, plays `Mount.MountIdle`) |
| Stored Mount (`[P]` when a prefab) | `m_MountStored` (GameObjectReference) | — | Animal for Start Mounted / Call Mount. Updated to the last mounted animal on every Start Mounting |
| Mount Conditions / Dismount Conditions | `MountConditions`, `DismountConditions` (Conditions2) | empty | Extra checks; dynamic target is the Mount |
| **Parenting** ▸ Parent to Mount | `Parent` | true | Parent the rider root to `MountPoint` |
| ▸ Link Update | `LinkUpdate` (UpdateMode flags) | Update \| FixedUpdate | When the rider snaps to the Mount Point. Forced to FixedUpdate \| LateUpdate if 0 or Parent is off |
| ▸ Dismount Type | `DismountType` | Random | `Random` (any trigger), `MountInput` (trigger whose `Direction` is closest to the raw input), `Last` (trigger used to mount). Only triggers with `Dismount` on are candidates (all of them if none is on) |
| ▸ Gravity | `Gravity` (Vector3Reference) | (0,-1,0) | Up vector restored at End Dismounting |
| **Rider Collider** ▸ Kinematic Rider | `kinematicRider` | true | Rigidbody kinematic while riding |
| ▸ Main Collider | `MainCollider` (CapsuleCollider) | required | Only collider accepted by Mount Triggers |
| ▸ Collider Modifier | `MountCollider` (OverrideCapsuleCollider) | none | Capsule settings applied while mounted (hit box on the horse) |
| ▸ Internal Colliders | `colliders` | auto | Disabled while mounted. Context menu `Find Internal Colliders` |
| **Rider Hands** | `LeftHand`, `RightHand` | humanoid bones | Context menus `Find Left Hand` / `Find Right Hand` |
| | `noRein_InLeftHand`, `noRein_InRightHand` | true / true | **true = that hand holds its rein** (the field name is historical). One hand false = both reins go to the other hand; both false = reins return to their default spot on the Mount |
| | `LeftReinOffset`, `RightReinOffset` | — | Hand-space offsets; move-handle toggle next to each |
| **Exposed Values** | `m_CanMount`, `m_CanDismount`, `m_CanCallAnimal` (BoolReference) | → BoolVars `Can Mount` / `Can Dismount` / `Can Call Mount` | Read-only in Play Mode; drive UI or input `Active` |
| **Call Mount** | `Ground` (LayerReference), `CallRadius` (30), `TeleportDistance` (7), `TeleportHeight` (3), `CallAnimalA`, `StopAnimalA`, `RiderAudio` | | Shipped riders use Call Radius 50 |
| Disable Components / Disable List | `DisableComponents`, `DisableList` | off | Disabled at Start Mounting, re-enabled at End Dismounting. An empty list = every MonoBehaviour on the rider's GameObject (except MRider) that was enabled when mounting; only those are re-enabled. Prefer an explicit list |
| Mount Inputs | `MountInputs` (`IDPair<string,bool>[]`) | empty | Applied at Start Mounting, inverted at End Dismounting |

### Advanced
`animator`, `m_rigidBody`, `m_root` ("Rider's Root"), `ReSync` (true), `SyncModes` (false; true on the Super Item rider), `ResyncThreshold` (0.1), `AlingMountTrigger` ("Align MTrigger Time", 0.2 normalized time), `MountLayer` ("Mounted"), `useIKFeet` (true).

### Events tab (UnityEvents)
Mount|Dismount: `OnStartMounting`, `OnEndMounting`, `OnStartDismounting`, `OnEndDismounting` (UnityEvent).
Other: `OnCanMount`, `OnCanDismount` (BoolEvent), `OnFindMount` (GameObjectEvent, null when leaving), `CanCallMount` (BoolEvent, only on change).

### Reactions tab (Reaction2, target = the Mount)
`OnStartMountingReaction`, `OnEndMountingReaction`, `OnStartDismountingReaction`, `OnEndDismountingReaction`, `OnFindMountReaction`, `OnLostMountReaction`.

## Context menus on MRider
| Item | Effect |
|---|---|
| `Create Mount Inputs` | MInputLink rows Mount/Dismount/CallMount on `Interact` + Mount Inputs pairs (logs `<B>Mount</B> Input created and connected to Rider.MountAnimal`, etc.). Warns if the rider uses legacy input |
| `Create Mount Inputs (Legacy MInput)` | Same with `MInput` rows on key E (Mount = Down, Dismount = LongPress 0.2 s wired through OnEndMounting/OnStartDismounting, Call Mount = Down) |
| `Create Event Listeners` | `MEventListener` entries `Rider Set Mount → MountAnimal`, `Rider Set Dismount → DismountAnimal` |
| MInputLink ▸ `Connect/'Interact' -> MRider Mount Inputs` | Same as Create Mount Inputs from the input side |

## Public API
| Member | Notes |
|---|---|
| `void MountAnimal()` | Needs `CanMount`. Animated (sets `Mount`, `MountSide`) or instant (`Mount.InstantMount`) |
| `void DismountAnimal()` | Needs `CanDismount` + Dismount Conditions |
| `void DismountAnimal(int dismountID)` | Sets `MountSide = dismountID`; picks `MountTriggers[dismountID]` only if it is a valid index > 0 |
| `void ForceDismount()` | Instant dismount while riding (used by Mount Force Dismount) |
| `void CheckMountDismount()` | Mount, else Dismount, else Call toggle — one-button helper without input |
| `void CallAnimal(bool call)` / `void CallAnimalToggle()` / `void StopMountAI()` | Call Mount |
| `void Start_Mounted()` / `Start_Mounted(GameObject mount)` | Instant mount on the stored/passed mount |
| `void Set_StoredMount(GameObject)` / `ClearStoredMount()` | |
| `void Start_Mounting()`, `End_Mounting()`, `Start_Dismounting()`, `End_Dismounting()` | Lifecycle callbacks (called by the Animator behaviours; virtual) |
| `void ReinLeftHand(bool)`, `ReinRightHand(bool)`, `GrabReinsBothHands()`, `ReleaseReinsBothHands()`, `FreeBothHands()`, `WeaponInHands()` | true = rein in that hand, false = released (rein reset). `GrabReinsBothHands()` / `FreeBothHands()` = both true (hands free of weapons hold the reins); `ReleaseReinsBothHands()` / `WeaponInHands()` = both false |
| `void EnableMountInput(bool)`, `EnableMountInput(string)`, `DisableMountInput(string)` | Forwarded to the Mount's input source |
| `void SetAnimatorSpeed(float)` | Rider Animator speed (used by Mount Animator Speeds) |
| `void UpdateCanMountDismount()` | Recomputes the three flags and fires their events |
| `Mount Montura` | Current mount (set when entering a trigger, cleared on leaving / End Dismounting) |
| `GameObject Mount` | `Montura.Animal.gameObject` |
| `Mount MountStored` (get), `MountTriggers MountTrigger`, `bool InMountTrigger` | |
| `IInputSource RiderInput`, `MAnimal RiderAnimal`, `ISleepController Character` | |
| `bool Mounted`, `IsOnHorse`, `IsRiding`, `IsMounting`, `IsDismounting`, `IsMountingDismounting` | `IsRiding = IsOnHorse && Mounted`; `IsMounting = !IsOnHorse && Mounted`; `IsDismounting = IsOnHorse && !Mounted` |
| `bool CanMount`, `CanDismount`, `CanCallAnimal` | public get, protected set |
| `bool IsAiming` | Pauses Straight Spine while true. Set by the Weapon Manager's Aim and by the Super Item Manager while its aim Action plays |
| `Action<RiderAction> RiderStatus` | Subscribe from code (`+=`) |
| static hashes `MountHash` ("Mount"), `MountSideHash` ("MountSide"), `IKLeftFootHash`, `IKRightFootHash`, `EmptyHash` ("Empty") | |
| `internal void SetMountSide(int)`, `internal int MountLayerIndex` | internal: only callable inside the `MalbersAnimations` assembly |

`enum RiderAction { StartMount, EndMount, StartDismount, EndDismount, InMountTrigger, OutMountTrigger, CallMount, CallMountStop }` (namespace `MalbersAnimations`, in `Core/Interfaces/IRider.cs`).

`IRider` exposes `IsRiding`, `Mounted`, `IsOnHorse`, `CanMount`, `CanDismount`, `IsMounting`, `InMountTrigger`, `IsDismounting`, `IsAiming`, `RiderStatus`, `ReinRightHand(bool)`, `ReinLeftHand(bool)`, `Mount`. Code against `IRider` when you want to support custom riders.

## Lifecycle (animated mount → ride → dismount)

1. **Enter trigger** (`MountTriggers.OnTriggerEnter`, rider Main Collider) → `MountTriggerEnter(mount, trigger)`: sets `Montura`, `MountTrigger`; `OnFindMount`, `OnFindMountReaction`, `RiderStatus(InMountTrigger)`; `Mount.OnCanBeMounted(CanBeMountedByState)` unless Auto Mount; `Mount.NearbyRider = rider`; flags updated (`OnCanMount(true)`). Auto Mount → `MountAnimal()` now.
2. **`MountAnimal()`** → Animator `Mount = true`, `MountSide = trigger.MountID`.
3. **MountBehavior.OnStateEnter** → `MountSide = 0`, reset float params, `Start_Mounting()`:
   `Mount.StartMounting(rider)` (Mount `Rider` set, rider IK set `Rider Feet` targets, `Mount.Mounted = true` → Mount **On Start Mounting**, Mount Triggers set per `Set Values on Mounted`), Rigidbody gravity off / FreezeAll / Discrete / kinematic, internal colliders off, Collider Modifier applied and Main Collider off, call stopped, Stored Mount = this animal, parent to `MountPoint`, Disable List off, **OnStartMounting**, reaction, `RiderStatus(StartMount)`, rider `MAnimal.Sleep = true`, `RiderInput.MoveCharacter = false`, **Mount Inputs applied**.
   **OnStateMove** → first `Align MTrigger Time` of the clip lerps to the trigger transform, then curves (`MovetoMountPoint` or the trigger's Adjustment) onto the Mount Point.
4. **MountBehavior.OnStateExit** → `End_Mounting()`: `IsOnHorse = true`, local pose zeroed, Animator update mode copied from the mount, `Grounded/State/Mode/ModeStatus/Stance(=Mount.ID)` copied, parameter forwarding connected (+ ReSync), **OnEndMounting**, reaction, `Mount.End_Mounting()` (mount input enabled with the rider's PlayerInput per `Mount Input`, AI per `Mount AI`, Animator speed, Mount **On End Mounting**), `RiderStatus(EndMount)`, `StateOn` trigger, Main Collider back on with the modifier, `SendMessage("SetIgnoreTransform", mount)`.
5. **Riding**: `UpdateRiderTransform()` snaps to the Mount Point per `Link Update`. `OnAnimatorIK`: feet/knee IK (weights 1, or the `IKLeftFoot`/`IKRightFoot` curves while mounting/dismounting), reins, Straight Spine (`SetLookAtPosition(Mount.MonturaSpineOffset)` unless `IsAiming`).
6. **`DismountAnimal()`** → `Mount.Mounted = Mounted = false` (this is when the Mount's **On Start Dismounting** event fires), trigger chosen by Dismount Type, `MountSide = trigger.DismountID`. Instant Dismount: `Start_Dismounting` + `End_Dismounting` and the rider is placed 0.2 m behind the trigger.
7. **DismountBehavior.OnStateEnter** → `Start_Dismounting()`: unparent, `Mount.Start_Dismounting()` (mount input per `Set Values on Dismounted ▸ Mount Input`, `Animal.Mode_Interrupt()`, reins reset), Animator update mode restored, `Stance/Mode/ModeStatus` = 0, forwarding disconnected, Animator speed restored, **OnStartDismounting**, reaction, `RiderStatus(StartDismount)`, `SendMessage("ClearIgnoreTransform")`. OnStateMove keeps the rider relative to the Mount Point plus root motion, clamps to the ground after `findGroundTime` (0.6), and uprights the rider during the exit transition.
8. **DismountBehavior.OnStateExit** → `End_Dismounting()`: `IsOnHorse = false`, `Mount.EndDismounting()` (Mount **On End Dismounting**, triggers/AI per `Set Values on Dismounted`, rider IK targets cleared), Rigidbody restored, Animator speed 1 and floats reset, up vector realigned to `-Gravity`, colliders restored, Disable List on, **OnEndDismounting**, reaction, `RiderStatus(EndDismount)`, `MoveCharacter = true`, **Mount Inputs inverted**, `MAnimal.Sleep = false` (Grounded if the mount was), `SendMessage("ResetInputAxis")`, `Montura = null`.
9. **Leave trigger** → `MountTriggerExit()`: `Mount.ExitMountTrigger()` (`OnCanBeMounted(false)`), `OnFindMount(null)`, `OnLostMountReaction`, `RiderStatus(OutMountTrigger)`.

## Call Mount flow (`CallAnimal(true)`)
Requires `CanCallAnimal` (`!Montura && !Mounted && !IsOnHorse && Stored Mount != null`). If the Stored Mount is a prefab asset it is instantiated at a raycast point behind the rider. Then, only if `Mount.AI != null && AI.Active`: teleport when farther than `Call Radius`, `AI.SetActive(true)`, `AI.SetTarget(RiderRoot, true)`, `AI.Move()`, play `CallAnimalA`, Mount **On Called**, `RiderStatus(CallMount)`. `CallAnimal(false)` → `StopMountAI()` (Stop + ClearTarget), `StopAnimalA`, `RiderStatus(CallMountStop)`. Demo: `Horse AnimSet Pro/1 - Demos/8 - HAP Call Horse.unity` (uses `Horse AI.prefab`).
