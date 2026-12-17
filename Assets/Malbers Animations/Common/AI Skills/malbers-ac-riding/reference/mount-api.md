# Mount & MountTriggers reference

## Mount
`MalbersAnimations.HAP.Mount : MonoBehaviour, IAnimatorListener` — menu `Malbers/Riding/Mount`. File `Common/Scripts/Riding System/Mount/Mount.cs`. Inspector description: "Makes this animal mountable. Requires Mount Triggers and Moint Points".
Two toolbars: **General · Links · Custom Mount** and **M/D States · Events · Debug**.

### General tab
| Label | Field | Default | Notes |
|---|---|---|---|
| Active | `active` (BoolReference) | true | `CanBeMounted`. Turn off for dead/unready mounts |
| Animal | `Animal` (MAnimal, required) | auto | |
| ID | `ID` (IntReference) | 0 | Sent to the rider's `Stance` parameter. 0 horse/animal, 100 wagon (shipped wagons) |
| Instant Mount / Instant Dismount | `instantMount`, `instantDismount` | false | Skip the mount/dismount clips |
| Mount Idle | `mountIdle` | "Idle" | State played on the Mounted layer for instant mount and Start Mounted |
| **Set Values on Mounted** ▸ Mount Input / Mount AI / Mount Triggers | `Set_InputMount` (true), `Set_AIMount` (false), `Set_MTriggersMount` (false) | | Applied at End Mounting (input, AI) and Start Mounting (triggers) |
| **Set Values on Dismounted** ▸ Mount Input / Mount AI / Mount Triggers | `set_InputDismount` (false), `Set_AIDismount` (true), `Set_MTriggersDismount` (true) | | Input at Start Dismounting, AI and triggers at End Dismounting |

Tooltip on Mount Input: "Set the Input when the animal is mounted. Disable this for Mobile".

### Links tab
`MountBase` (parent of the Mount Point), `MountPoint` (**obligatory**), `RiderFeetIKSet` ("IK Set", default `"Rider Feet"` — targets `[FootLeftIK, FootRightIK, KneeLeftIK, KneeRightIK]` are pushed into the rider's `IIKSource` IK set of that name if one exists), `FootLeftIK`, `FootRightIK`, `KneeLeftIK`, `KneeRightIK`, Reins [Optional]: `LeftRein`, `RightRein` (their default local positions are restored when a hand releases the rein).

### Custom Mount tab
| Label | Field | Default |
|---|---|---|
| Straight Spine | `straightSpine` | false (horses) — true on dragons/other animals |
| ▸ Transf Ref | `StraightSpineOffsetTransform` | the Mount's transform |
| ▸ Point Offset | `pointOffset` | (0,0,3) |
| ▸ Smoothness | `smoothSM` | 0.5 |
| Animator Speeds | `UseSpeedModifiers` | false |
| ▸ Animator Speed Multipliers | `SpeedMultipliers` (`SpeedTimeMultiplier { string name; float AnimSpeed }`) | Name = the animal's MSpeed name, e.g. Walk/Trot/Run |

Rider Animator speed = `AnimSpeed × speed.animator × Animal.AnimatorSpeed` for the matching speed, else 1.

### M/D States tab
`MountOnly` + `MountOnlyStates`, `DismountOnly` + `DismountOnlyStates`, `ForceDismount` + `ForceDismountStates` (lists of `StateID`). Evaluated on every `Animal.OnStateActivate`.

### Events tab
| Inspector label | Field | When |
|---|---|---|
| On Start Mounting | `OnMounted` (GameObjectEvent, rider) | `Mounted` becomes true (rider Start Mounting) |
| On End Mounting | `OnEndMounting` | End of mount |
| On Start Dismounting | `OnDismounted` | `Mounted` becomes false (DismountAnimal / Start Dismounting) |
| On End Dismounting | `OnEndDismounting` | End of dismount |
| On Can Be Mounted | `OnCanBeMounted` (BoolEvent) | Rider enters (state value) / leaves (false) a trigger. `Reset()` wires the `Rider Mount UI` MEvent here |
| On Called | `OnCalled` (GameObjectEvent, rider) | Call Mount |

The HAP `Montura` prefab uses On Start Mounting / On Start Dismounting to toggle its nested `On Mount` object (camera target, a variant of `Common/Cinemachine/Set Camera States/CM Mount Camera Target.prefab`).

### Debug tab (Play Mode)
Current Rider, Nearby Rider, Mounted/Can Dismount, Can Be Mounted by State, Can Be Mounted, Straight Spine.

### Public API
| Member | Notes |
|---|---|
| `bool Mounted` | setter fires OnMounted / OnDismounted on change |
| `bool CanBeMounted` (get/set `active`), `CanBeMountedByState`, `CanBeDismountedByState`, `virtual bool CanDismount` | |
| `MRider Rider`, `MRider NearbyRider`, `IIKSource RiderIK` | |
| `IInputSource MountInput` (= `Animal.InputSource`), `IAIControl AI` (get; internal set) | |
| `List<MountTriggers> MountTriggers` | cached in Awake (includes inactive) |
| `bool StraightSpine`, `Vector3 MonturaSpineOffset` | |
| `void EnableInput(bool)` | gives the rider's PlayerInput to the mount input, enables/disables it, copies the rider's MoveAxis, `Animal.StopMoving()` |
| `void EnableAI(bool)` | `AI?.SetActive(value)` |
| `void PauseStraightSpine(bool)` | for aiming |
| `void StraightMount(bool)` | toggle Straight Spine |
| `void Set_MountTriggers(bool)`, `ExitMountTrigger()` | |
| `void StartMounting(MRider)`, `End_Mounting()`, `Start_Dismounting()`, `EndDismounting()` | called by MRider (virtual) |
| `ResetLeftRein()`, `ResetRightRein()` | |
| `static List<Mount> AllMounts` | every enabled Mount |

`IKReins` (in `Mount/IKReins.cs`) is **obsolete** (an empty component, its old code is commented out); use the Mount's rein points and the `MRider` rein API.

## MountTriggers
`MalbersAnimations.HAP.MountTriggers` — menu `Malbers/Riding/Mount Trigger`. Needs a trigger collider on the same GameObject.

| Field | Default | Notes |
|---|---|---|
| `Montura` (Mount, required) | parent Mount | |
| `AutoMount` | false | "If true when the Rider enter the Trigger it will mount automatically" |
| `Dismount` | true | "Can be used also for dismounting". Every Dismount Type (Random, MountInput, Last) only picks triggers with it on; if none has it on, all triggers are used |
| `MountID` | — | Animator `MountSide` value for the mount clip |
| `m_DismountID` | — | `DismountID` property = `m_DismountID` or `MountID` when 0 |
| `Direction` (Vector3Reference) | — | Local direction for Dismount Type = MountInput |
| `Adjustment` (TransformAnimation) | none | Mount/dismount fine tuning |

Error when there is no Mount: `No Mount Script Found... please add one`.

## MountSide IDs

Thresholds used by the `Mounted` layer in `Horse AnimSet Pro/Resources/Layers/Mount v2.controller`, with the matching IntVar assets in `Horse AnimSet Pro/3 - Assets/Variables/`:

| MountSide | IntVar asset(s) | Mount v2 states |
|---|---|---|
| 1 | `Mount Left`, `Dismount Left` | Mount/Dismount Animal Left |
| 2 | `Mount Right` | Mount/Dismount Animal Right |
| 3 | `Dismount Back` | Mount/Dismount Animal Back |
| 4 | `Mount Above` | Mount Animal Above |
| 11 / 12 | `Dismount Carriage Left/Right` | Mount/Dismount Carriage Left/Right |
| 21 / 22 | `Dismount Wagon Left`, `Mount Wagon Right` | Mount/Dismount Wagon Left/Right |
| 31 / 32 | `Dismount Dragon Left/Right` | Mount/Dismount Dragon Left/Right |
| 41 / 42 | `Dismount Front Left/Right` | Mount Animal FrontLeft/FrontRight, Dismount Animal Front Left/Right |
| 51 / 52 | `Dismount Elephant Left/Right` | Mount/Dismount Elephant (Front) Left/Right |

The state-to-number pairing above follows the IntVar names; confirm on the actual transition when adding a new side. A new side = new clips in the `Mounted` layer with `MountSide == N` transitions, a `MountBehavior` (mount) or `DismountBehavior` (dismount) on the state, and `IKLeftFoot`/`IKRightFoot` curves on the clips.

## TransformAnimation as Mount Trigger Adjustment
`Assets ▸ Create ▸ Malbers Animations ▸ Extras ▸ Anim Transform`, set **Used for = MountTriggerAdjustment**. Then the first two fields read **Mount** (`time`, multiplier on the mount clip's root motion) and **Dismount** (`delay`, multiplier on the dismount clip's root motion). `Position`/`Rotation` toggles with curves (`PosCurve` or per-axis `PosXCurve/PosYCurve/PosZCurve` × `Position`, `RotCurve`) replace the default `MovetoMountPoint` curve of `MountBehavior`. Shipped examples: `Dragons/.../4 - Rideable (Requires HAP)/Unka Mount.asset`, `Unka Mount Front.asset`, `LDTiger MountTrigers Adjustment.asset`.

## AI mounts

- `Mount.AI` = first `IAIControl` in the animal hierarchy (e.g. `MAnimalAIControl`). `MAnimalAIControl.SetActive(bool)` enables/disables the component.
- **Player rides an AI animal** (default HAP horses, `Horse AI.prefab`): Mount AI off while mounted, on after dismount → the horse can wander/follow and be called.
- **AI carries the player** (`5 - HAP AI Sample.unity`, `5 - HAP Point Click.unity`): `Set Values on Mounted ▸ Mount AI = on`, `Mount Input = off` — the AI drives the animal while the rider sits.
- There is no dedicated brain task for an AI *rider*. An AI character can still call `MRider.MountAnimal()` / `DismountAnimal()` from Reactions/UnityEvents once it is inside a trigger. Strip the global MEvent calls (`Rider Can Mount`, `Rider Mount UI`, `Rider is Riding`, `Set Camera Settings`...) that `MRider.Reset()` wires, or the AI drives the player's UI and camera. See `malbers-ac-ai`.

## Dragons and other flying mounts

- Rideable dragons: `Dragons/<n>/1 - <X> AC/4 - Rideable (Requires HAP)/` — e.g. `Unka Re Mount.prefab`, `Irval Dragon Mount.prefab`, `Kuzar Dragon Mount.prefab`, `Elemental Dragon Mount.prefab`, `LDTiger/LDSea/LDMouse Realistic Mount.prefab`, each with a `<X> Rideable.unity` scene (these scenes use `Cowboy (Combat)`).
- Unka's Mount: Straight Spine on (`Point Offset` z 9, Smoothness 1), Animator Speeds Walk/Trot/Run 0.666, Mount Only / Dismount Only = Idle + Locomotion, Force Dismount = Death + UnderWater, triggers on `Dismount Dragon Left/Right` and `Dismount Front Left/Right`.
- Flying needs nothing rider-specific: the dragon's `Fly` State ID is forwarded to the rider Animator and the `Mounted` layer has Fly / Fly Tree / Fly Strafe states. Locomotion re-sync also runs in Fly and Swim. Keep dismounting restricted (Dismount Only) so the rider cannot jump off mid-air; the dismount behaviour only clamps to the ground under the rider.
- Pegasus/winged horses: `Horse Realistic Pegasus.prefab` (`5 - HAP AI Pegassus Travel.unity`, `4 - HAP Mobile Pegasus.unity`).
