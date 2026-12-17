# Weapon and Super Item Aim IK

Two item systems, two IK paths. Both read the same `Aim` component on the character.

| | Super Item (current) | Weapon Manager (legacy `MWeapon`) |
|---|---|---|
| Profile asset | `IKSetProfile` (one full IK Set: processors + weight processors) | `MalbersAnimations.Weapons.IKProfile` (bone offsets + optional LookAt) |
| Where assigned | Each Item Action Set (Super Item **IK** tab): **IK Profile** + **Dynamic IK Targets** | Each weapon: `AimIKRight` / `AimIKLeft` |
| Runs through | The character's `IKManager` hooks (`AnimatorIKAction`, `UpdateIKAction`) | `MWeaponManager.OnAnimatorIK` → `Do_Aim_IK`, `Do_2Hands_IK` |
| Per-rig override | `IKManager.Remap` (`IKSetRemap`) | `MWeaponManager.IKProfiles` (`WeaponIKProfiles`) |
| Weight source | The Set's weight processors (e.g. `Animator/Parameter Curve (Float)`) | Animator floats `IKAim` / `IKFreeHand` |

## Super Item IK

`ItemActionSet` (`Super Item/Item Actions/ItemActionSet.cs`):

| Member | Notes |
|---|---|
| `IKSetProfile IKProfile` | Authored default. Never modified at runtime |
| `List<IDPair<IKTag, TransformReference>> IKTargets` | Inspector label **Dynamic IK Targets**. Pushed with `Target_Add_Global` into the owner's IK Manager on **Set Enter**, removed with `Target_Remove_Global` on **Set Exit**. Use them to hand the item's grip points (off-hand goal, muzzle) to tagged processors. Removing leaves the tag **empty**; it does not put back a Transform the character mapped to that tag itself. Give item targets their own tags, or call `IKManager.Target_Restore_Global(tag)` afterwards |
| `IKSetProfile ActiveIKProfile` / `CurrentIKProfile` | Resolved profile for the current owner (fallback: `IKProfile`) |
| `IKSetProfile ResolveIKProfile(IKManager manager, bool runtimeCopy)` | Remap lookup + optional `Instantiate`, cached per IK Manager |
| `void ReleaseIKProfile()` | Destroys the owned runtime copy |
| `IKProfileRemapped`, `IKProfileIsRuntimeCopy`, `RuntimeCopyForced` | Inspector/debug info |

`SuperItem.RuntimeIK` (toggle **Runtime** next to the IK Profile field, default true): *"It Creates a Runtime Copy of each Ik Profile, so the values are not shared between multiple items of the same type. Disable this for Editor Settings"*.

Flow on `SuperItem.Set_Enter(set)`:
1. `IKTargets` → `User.IKManager.Target_Add_Global(...)`.
2. `profile = set.ResolveIKProfile(User.IKManager, RuntimeIK)` → `manager.ResolveProfile(IKProfile)` (Remap) → `Instantiate` when Runtime is on (always in a build if remapped). The copy is named `<asset> (Runtime)`.
3. `profile.Initialize(User.IKManager)` → `IKSet.Initialize` (processors `Start`, target resolution).
4. Every IK pass the `SuperItemManager` forwards `AnimatorIKAction` / `LateUpdateAction` to each equipped item, which runs `CurrentIKProfile.set.OnAnimatorIK(...)` and `CacheValues` + `LateUpdate(...)` — exactly like a Set owned by the manager.

Weight and scale: there is no IK weight on the Action Set. The profile's Set uses its own `Weight`, **Lerp Weight** and weight processors, multiplied by the IK Manager `Weight`. Position offsets inside the profile are multiplied by IK Manager **Scale Multiplier** × the profile Set's **Scale Multiplier**, so one profile fits a scaled copy of the same rig (rotation offsets are not scaled; a different skeleton still needs a Remap).

Requirements: `SuperItemManager.IKManager` assigned (found automatically in the character on Awake, Reset and OnValidate when empty; the Super Item Manager inspector warns `• [IK Manager] is missing: Item IK Sets (hand/aim IK) are disabled`); the character has the Global Target tags the profile uses (use **Automap** on humanoids); the profile's look-at processors get the owner's `Aim` because `Initialize` fills `aimer` from the IK Manager's GameObject.

Tuning workflow:
1. Turn the item's **Runtime** toggle off, enter Play Mode with one character, equip and aim.
2. Edit the profile (it is the asset now); changes persist after Play Mode.
3. With **Runtime** left on you can still tune in Play Mode: the IK tab then shows a read-only **Runtime IK Set** field (or **Remapped IK Set** when Runtime is off and an IK Set Remap swapped the profile) and its inline editor edits that live profile, but edits to a runtime copy are lost when the item leaves the Set.
4. To see processor handles without selecting the item, select the `IKSetProfile` asset and drop the character into its **Preview** field (an IK Manager): the selected processor's handles are drawn on that character and edits go to the asset.
5. Turn **Runtime** back on. With it off, a second character holding the same profile logs `The IK Set Profile [X] is used un-copied by [A] and [B] at the same time. The IK Processors cache per character state (bones, Owner, weights, events), so both characters will fight over it. Turn [Runtime] back on for this Item when you are done tuning the offsets.`

Different rig:
1. Duplicate the default profile (e.g. `Common/Assets/IK/Default/IK Set - Pistol (Default).asset`), retune on the new rig.
2. Create or open an **IK Set Remap** (`Assets ▸ Create ▸ Malbers Animations ▸ IK ▸ IK Set Remap`), add a row *default profile → your profile*.
3. Assign it to the character's **IK Manager ▸ IK Set Remap**. Shipped: `Common/Assets/IK/Mixamo/Super Item Remap - Mixamo.asset`, `Common/Assets/IK/Synty/Super Item Remap - Synty.asset`, `.../Super Item Remap - Synty_Sidekicks.asset`.

## Weapon Manager aim IK

`IKProfile` (`Assets ▸ Create ▸ Malbers Animations ▸ Weapons ▸ IK Profile`, class in `IK/IKProfile.cs`, namespace `MalbersAnimations.Weapons`):

| Field | Default | Notes |
|---|---|---|
| `LookAtIK` | false | Also call `Animator.SetLookAtWeight/Position` |
| `Weight`, `BodyWeight`, `HeadWeight`, `EyesWeight`, `ClampWeight` | 1,1,1,1,0 | LookAt weights (clamped 0–1) |
| `Distance` | 100 | LookAt point distance |
| `HorizontalOffset` / `VerticalOffset` | 0 | Degrees rotating the LookAt ray |
| `horizontalToVOffset` / `verticalToHOffset` | flat curves | Extra offsets evaluated by aim direction Y (-1..1) |
| `offsets` | | `List<BoneOfsset>`: `rotationType`, `bone` (HumanBodyBones), `RotationOffset`, `Weight` |

`BoneOfsset.IKType`: `AdditiveOffset` ("Additive Local Rotation"), `OffsetOnly` ("Override Local Rotation"), `WorldRotation` ("World Rotation"), `RootRotation` ("World Rotation Relative to Root"), `LookAtDir` ("LookAt Aimer Direction"), `LootAtYAxis` ("LookAt Aimer Direction No Horizontal").

Methods: `ApplyOffsets(Animator, Vector3 origin, Vector3 direction, float weight, int layer)` (legacy, blends inside the pass) and `ApplyOffsets(..., int layer, IKProfile.WeightState state)` (caches the animated pose on the first IK pass of the tick and builds every pass's offsets from it, so nothing compounds per layer; the weight is applied later by `state.ApplyWeight(anim)` from `LateUpdate`, so the pose lands exactly on the animation as the weight reaches 0). `ApplyLookAt(...)`. Constant `MinWeight = 0.01`. **Call `ApplyOffsets` only from `OnAnimatorIK`.**

`MWeaponManager` (partial class, `Weapons/Scripts/MWeaponManager*.cs`):

| Member | Notes |
|---|---|
| `WeaponIKProfiles IKProfiles` | Per-rig overrides; tooltip: use it when the skeleton has a different bone orientation/hierarchy than the one the weapons were authored for |
| `IKProfile CurrentIKProfile` | Resolved on equip by `ResolveAimIK(weapon)`; cleared on unequip. The weapon asset is never modified |
| `virtual IKProfile ResolveAimIK(MWeapon)` | Override → weapon's own `AimIK`. With debug on logs `Aim IK Profile Override → [X] for [Weapon]` |
| `m_IKAim` ("IKAim"), `m_IKFreeHand` ("IKFreeHand") | Animator float (curve) names. `IKAimWeight` / `IK2HandsWeight` read from them each IK pass; with the parameter missing the weight stays 0 and nothing is applied. Keep both params on the controller |
| `OnAnimatorIK(int layer)` | Humanoid only, skipped while mounting/dismounting; in Combat Mode with an active weapon runs `Do_Aim_IK(layer)` then `Do_2Hands_IK(layer)` |
| `Do_2Hands_IK` | When the weapon has `TwoHandIK`, puts the free hand goal on `Weapon.IKHandPoint` (`IKHandLeft` for right-handed weapons, `IKHandRight` for left-handed), weighted by the `IKFreeHand` float |
| `LateUpdate` | `Weapon.Weapon_LateUpdate(this)` then `AimIKState.ApplyWeight(Anim)` |

`WeaponIKProfiles` (`Assets ▸ Create ▸ Malbers Animations ▸ Weapons ▸ Weapon IK Profiles`): `profiles` = `List<WeaponIKPair>` (`Weapon` WeaponID, `Right`, `Left` IKProfile; one row per Weapon ID, drawn as `[ID | R | L]`, red when the ID is empty). API: `GetProfile(int|WeaponID, bool rightHand)`, `TryGetProfile(...)`, `Refresh()` after editing at runtime. Shipped: `Common/Prefabs/Weapons/Weapon IK/Weapon IK Profiles [Default|Mixamo|Synty].asset` and per-weapon profiles (`Bow_IKProfileL/R`, `Pistol_IKProfile`, `Rifle_IKProfile`, `Throw_IKProfile`, `Torch_IKProfile`, rig variants).

## Why the aim IK pass must not move

- Every shipped and user profile was tuned against `Animator.SetBoneLocalRotation` inside `OnAnimatorIK`. Writing the same `RotationOffset` to `Transform.localRotation` in `LateUpdate` gives a different pose (Pistol aim drifts).
- The free-hand goal (`Do_2Hands_IK`) is solved in the same IK pass; if the body offsets ran later, the hand would chase last frame's weapon position (Bow jitters).
- `SetBoneLocalRotation` is exact on spine, chest, neck, head and shoulders but not on arms, legs and hips (the Avatar redistributes twist), and each IK-Pass layer reads what the previous one wrote. The `WeightState` path writes once per tick from the cached animated pose; keep custom code on the same pattern.
