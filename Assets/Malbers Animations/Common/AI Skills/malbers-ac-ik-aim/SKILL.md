---
name: malbers-ac-ik-aim
description: Use when working with procedural IK, aiming or look-at on a Malbers Animal Controller (AC) character in Unity - IKManager, IKSet, IKProcessor, WeightProcessor, IKTag and Global Targets, IKSetProfile (Profile_Play), IKSetLibrary, IKSetRemap, IKReaction, IKBehavior, IKConnector, IK Scale Multiplier, the Aim component (AimTarget, AimReaction), replacing the removed LookAt component with an IK Set, LockOnTarget, LockOnCameraPivot and the Cinemachine aim / lock-on cameras, weapon aim IK (IKProfile, WeaponIKProfiles), Super Item IK profiles (Runtime IK, IK Targets), foot placement (HumanIKFootGround, IKProcessorQuadrupedFoot), arm and finger poses (HumanIKArmPose), look-at on quadrupeds and dragons, or writing a custom IK or weight processor. Also for symptoms: head does not follow the camera, IK does nothing, aim wrong on Synty / Mixamo rigs, bow or pistol jitters, IK pops instead of fading, pelvis sinks, hands miss on scaled characters, custom processor missing from the + menu, lock-on camera orbits.
---

# Animal Controller IK, Aim and Look-At

## Overview

Three cooperating pieces, all under `Assets/Malbers Animations/Common/Scripts/`:

| Piece | Component | Job |
|---|---|---|
| **Where to look** | `Aim` (`Utilities/Aim/Aim.cs`, implements `IAim`) | Every frame computes `AimDirection`, `AimPoint`, `AimHit`, `HorizontalAngle`/`VerticalAngle` from (1) a forced `AimTarget`, else (2) the camera screen centre, else (3) `AimOrigin.forward`. |
| **How to bend the body** | `IKManager` (`IK/IKManager.cs`) | Owns a list of named **IK Sets**. Each Set = a weight + a chain of **Weight Processors** (multipliers) + a list of **IK Processors** (the solvers). Processors read the Set's `aimer` (an `Aim`). |
| **Who drives it** | Animal Controller, Weapon Manager, Super Items, reactions, Animator behaviours | Enable/disable Sets by name (`Set_Enable`), push targets (`Target_Add_Global`), or hand the manager an extra Set (Super Item IK Profiles). |

**Core mental model:** an IK Set is data, not a component. The `IKManager` runs every Set twice per tick: once in `OnAnimatorIK` (Humanoid Avatar processors) and once in `LateUpdate` (Generic transform processors). Final processor weight = `Set.FinalWeight × Processor.Weight × Anim Parameters × Local Conditions`.

Everything lives in namespace `MalbersAnimations.IK` except `Aim`/`IAim` (`MalbersAnimations`), `LockOnTarget` (`MalbersAnimations.Utilities`) and the weapon `IKProfile` (`MalbersAnimations.Weapons`).

## When to Use

- "Make the character look where the camera looks" / "the head of my wolf/dragon should follow the target"
- Adding hand IK (ladder, carry box, glider), foot grounding, spine keep-upright while aiming
- Weapon or Super Item aim looks wrong on a different rig (Synty, Mixamo, custom) → Remap / Weapon IK Profiles
- Lock-on targeting and its camera
- Writing a custom IK Processor or Weight Processor
- Console shows any message listed under Verification below

**Not this skill:**
- Body slope alignment, strafing rules, Animator parameter contract → `malbers-ac-core`
- Item Actions, projectiles, aiming *actions* (not their IK) → `malbers-ac-super-item`
- Rider feet IK, reins, Straight Spine → `malbers-ac-riding`
- MEvents, Reactions2, Scriptable vars used as targets → `malbers-ac-events-scriptables`
- AI look-at tasks and targets in the brain → `malbers-ac-ai`

If you have Unity Editor access (for example an MCP for Unity server), inspect the live `IKManager` / `Aim` inspector while playing (Set weights, `Hit`, `Vertical/Horizontal Angle` debug fields). Edit prefabs through `SerializedObject` / `PrefabUtility`; never hand-edit prefab YAML (the processor lists are `[SerializeReference]` graphs).

## Workflow 1 — Head/spine look-at on a new character

1. **Aim.** Add `Malbers ▸ Utilities ▸ Aiming ▸ Aim` on the character root. Assign **Aim Origin** (context menu *Head as AimOrigin* on humanoids). Player: leave **Use Camera** on. AI: turn **Use Camera** off and give it a target (`SetTarget`, `AimReaction`, AI task *General/Set Look At-Aim*).
2. **IK Manager.** Add `Malbers ▸ IK ▸ IK Manager` **on the same GameObject as the Animator** (Unity only sends `OnAnimatorIK` there). It auto-finds the Animator and each Set's `aimer`.
3. **Global Targets.** Humanoid: press **Automap** (fills rows from the Avatar using the shipped IK Tags `IK_Head`, `IK_Neck 1`, `IK_Chest`, `IK_LeftUpperArm`, ...). Generic/quadruped: add rows by hand — IK Tag + bone Transform. Tags live in `Common/Scripts/IK/IK IDs/`; new ones via `Assets ▸ Create ▸ Malbers Animations ▸ IK Tag`.
4. **Set.** Add a Set named `Look At`. In the **IK Set** tab add `Generic/LookAt` (`IKGenericLookAt`) per bone (neck, head), give each an IK Tag and a **Weight** (0.3–0.6 each so the chain shares the rotation), adjust **Offset** until the bone faces forward (Human Base uses `(0,-90,-90)`).
5. **Weight Processors** tab: `Look At Range` (`WeightLookAt`, fades by angle between forward and aim; Human Base uses 50–110), `Animator/Parameter (Float)` with `LookAt` (lets animations mute look-at through a `LookAt` float curve/param), `Animal/Weight State` / `Animal/Weight Mode` to exclude states or attacks.
6. Press **Verify** (green, on the processor list header). Every processor logs `[IK Processor: <name>] ... [OK]` or a warning naming the missing Tag/Target.
7. Fastest path: copy the `IK Manager` from `Animal Controller/Human/Human Base.prefab` (Sets: *Look At, Look At Camera, Carry Box, Glider Hands, Ladder, Ground IK*) or `Animal Controller/Wolf Lite/Wolf Lite.prefab` (Set *LookAt*), or load an **IK Set Library** (`Common/Assets/IK/<Rig>/IK Library - *.asset`) into the manager.

## Workflow 2 — Enable IK from gameplay

| Need | Use |
|---|---|
| Turn a Set on/off from an event, trigger, pickup | `IKReaction` (Reaction menu `Malbers/IK`): Activate/Deactivate a Set, optional **Set Scale**, and Set / Clear / Restore Global Targets. Example: `Animal Controller/Human/Crate.prefab` — pick up = Activate *Carry Box* + Set Targets (hand goals), drop = Deactivate + Restore Targets |
| Play a Set the character does not own | `IKReaction` with **Use Profile** (or `Profile_Play` / `Profile_Stop`): adds a per-character runtime copy of an `IKSetProfile` asset to the manager, removed after it fades out |
| Only while an Animator state plays | `IKBehavior` StateMachineBehaviour (On Enter / On Exit / On Time window) |
| From an object that owns the targets (a crate, a lever) | `IKConnector` (`Malbers ▸ IK ▸ IK Connector`): `Set_Enable(GameObject owner)`, `Targets_Set()` |
| Code | `ikManager.Set_Enable("Look At", true)`, `Set_Weight(name, bool)`, `Set_ScaleMultiplier(name, float)`, `Target_Set(set, transform, index)`, `Target_Add_Global(new IDPair<IKTag, TransformReference>(tag, new TransformReference(t)))`, `Target_Restore_Global(tag)` |
| Fade by state/mode/stance/condition | Weight Processors on the Set (smooth fade) — see rules below |

Set names accept comma lists: `Set_Enable("Look At,Look At Camera", false)`.

## Workflow 3 — Weapon / Super Item aim on another rig

- **Super Item:** each Item Action Set has an **IK Profile** (`IKSetProfile` asset = one Set) plus **Dynamic IK Targets** (Tag→Transform pairs pushed into the owner's Global Targets on Set enter). The `SuperItemManager` needs an **IK Manager** reference (auto-found in the character on Awake/Reset when empty); with no IK Manager on the character, item IK never runs. For a different rig assign an **IK Set Remap** on the character's IK Manager (`Common/Assets/IK/Synty/Super Item Remap - Synty.asset`, `.../Mixamo/Super Item Remap - Mixamo.asset`): default profile → rig profile.
- **Weapon Manager (MWeapon):** weapons carry `AimIKRight`/`AimIKLeft` (`MalbersAnimations.Weapons.IKProfile`). For a different rig assign **IK Profiles** (`WeaponIKProfiles`, e.g. `Common/Prefabs/Weapons/Weapon IK/Weapon IK Profiles [Synty].asset`) on the Weapon Manager; per Weapon ID it overrides both hands. The Animator needs float params `IKAim` and `IKFreeHand` (names configurable) — their curve values are the aim / off-hand IK weights.
- Details: [reference/weapon-item-ik.md](reference/weapon-item-ik.md).

## Workflow 4 — Foot placement

- Humanoid: one Set (Human Base calls it *Ground IK*) with `Humanoid/Foot Ground Placement` (`HumanIKFootGround`). **Auto Calibrate** on measures the legs; set **Ground Layer**. Gate with `Animal/Weight State` (Idle, Locomotion) plus a `Check Conditions2` weight processor so it fades out in the air.
- Quadruped/generic: `Generic/Quadruped Foot` (`IKProcessorQuadrupedFoot`) — per leg an **Upper Tag**, **Limb Count** (2 or 3 for hock legs), optional **Foot Tag**/**Hint Tag**, plus **Hip Tag**/**Chest Tag**. All bones come from Global Targets, so tag every one first.
- Body tilt on slopes is `MAnimal` ground alignment, not IK (`malbers-ac-core`).

## Workflow 5 — Lock-on

1. `LockOnTarget` on the player (needs `Aim` and a `RuntimeGameObjects` **Targets** set that your detection trigger fills). Optional **Lock On Tags** lock onto a tagged child (a head bone) instead of the root.
2. Input → `LockTargetToggle()` / `LockTarget(bool)`, `Target_Next()` / `Target_Previous()` / `Target_Scroll(float|Vector2)`.
3. Locking calls `aim.SetTarget(...)`, so every look-at Set now follows the enemy. `OnTargetChanged` should write the `Locked Target` TransformVar (`Common/Scriptable Assets/Hooks/`).
4. Camera: `Common/Cinemachine/Third Person Cinemachine/CM Lock On Target.prefab` (listens to the `Set Camera LockOnTarget` MEvent). Its `LockOnCameraPivot` sits on `Camera Target`, yaws toward `Locked Target`; vcam **Follow = pivot with Third Person Follow**, **LookAt = its Aim Point with Hard Look At**. Details and the other camera prefabs: [reference/aim-lookat-camera.md](reference/aim-lookat-camera.md).

## Workflow 6 — Custom processor

1. Pick the base: `IKProcessor` (Transform writes in `LateUpdate`, any rig) or `IKProcessorOnAnimIK` (Avatar calls in `OnAnimatorIK`: `SetIKPosition`, `SetBoneLocalRotation`, `SetLookAtPosition`).
2. Start from [templates/IKBonePointAtAim.cs.txt](templates/IKBonePointAtAim.cs.txt) or [templates/HumanIKGoalFollow.cs.txt](templates/HumanIKGoalFollow.cs.txt). Mandatory: `[System.Serializable]`, `[AddTypeMenu("Custom/...")]`, `RequireTargets`, `Verify(...)`, and for humanoid the 4-argument `OnAnimatorIK`.
3. **The file can live in any assembly that references `MalbersAnimations`** (`Assembly-CSharp` works): the IK Set **+** menu lists every non-abstract `IKProcessor` subclass of the project (`TypeCache`). Only inside the `MalbersAnimations` assembly (asset folder, or an `.asmref` pointing to it) can you override the `internal` hooks `OnSceneGUI` (Scene handles) and `OnValidate`, or read `IKSet.CurrentTick`. `[SerializeReference]` stores the assembly name: moving a used class to another assembly breaks saved Sets.
4. Multiply **position** offsets by `OffsetScale(set)` (IK Manager × Set **Scale Multiplier**), never rotations.
5. Custom **Weight Processors** ([templates/WeightDistanceToAimTarget.cs.txt](templates/WeightDistanceToAimTarget.cs.txt)) also live anywhere: the type dropdown lists public, non-abstract, `[Serializable]` classes of all assemblies.
6. API and built-in processors to copy from: see Reference files.

## Cheat Sheet

| Asset / component | Create / add |
|---|---|
| IK Manager | `Add Component ▸ Malbers ▸ IK ▸ IK Manager` |
| IK Tag | `Assets ▸ Create ▸ Malbers Animations ▸ IK Tag` |
| One reusable Set (item IK profile) | `Assets ▸ Create ▸ Malbers Animations ▸ IK ▸ IK Processor Profile` (`IKSetProfile`) |
| All Sets of a rig | `Assets ▸ Create ▸ Malbers Animations ▸ IK ▸ IK Set Library` |
| Rig swap for item profiles | `Assets ▸ Create ▸ Malbers Animations ▸ IK ▸ IK Set Remap` |
| Weapon aim profile | `Assets ▸ Create ▸ Malbers Animations ▸ Weapons ▸ IK Profile` |
| Per-rig weapon profile overrides | `Assets ▸ Create ▸ Malbers Animations ▸ Weapons ▸ Weapon IK Profiles` |
| Aim / Aim Target | `Add Component ▸ Malbers ▸ Utilities ▸ Aiming ▸ ...` (no Look At component: use an IK Set) |
| Lock-on camera pivot | `Add Component ▸ Malbers ▸ Camera ▸ Lock On Camera Pivot (Cinemachine)` |

| Execution order | Class |
|---|---|
| 1500 | `IKManager` (`LateUpdate` pass; `OnAnimatorIK` is Animator-driven) |
| 10000 | `Aim` (`LateUpdate` by default, **Update Mode** can be FixedUpdate) |

## Rules the Code Enforces

- **`OnAnimatorIK` fires once per Animator layer with IK Pass enabled**, not once per frame (the shipped Human controller has several). `IKProcessorOnAnimIK.LayerIndex = 0` runs on **every** IK layer; `LayerIndex > 0` runs only on that layer. Anything that smooths or accumulates (`Lerp`, `bodyPosition +=`, `GetIKPosition() + offset`) must solve once per tick and only write on later passes — see `HumanIKFootGround` and the humanoid template. Tick = `Time.fixedTimeAsDouble` when the Animator update mode is Fixed, else `Time.frameCount`.
- **Each IK-Pass layer sees the previous layer's `SetBoneLocalRotation`.** An additive offset written with `LayerIndex 0` compounds once per IK layer. Build additive results from a rotation cached on the first pass of the tick.
- **`SetBoneLocalRotation` is exact on spine/chest/neck/head but not on arms, legs and hips** (humanoid twist redistribution re-solves them by several degrees). For limbs prefer IK Goals/Hints, `Humanoid/IK Arm and Fingers Pose` (`HumanIKArmPose`, Transform writes in `LateUpdate`), or blend in `LateUpdate` from a cached animated pose.
- **Weapon aim IK must stay inside `OnAnimatorIK`.** `IKProfile.ApplyOffsets` uses `SetBoneLocalRotation` and runs in the same pass as the off-hand goal (`Do_2Hands_IK`). Moving it to `LateUpdate` (or replacing it with Transform writes) changes every tuned profile and makes two-handed weapons jitter one frame behind.
- **Set weights fade, processor gates pop.** Weight Processors feed the Set weight, which lerps by **Lerp Weight** (default 5) once per tick. A processor's local **Check If** (Conditions2) is a hard 0/1 multiplier applied after. Gate with a `Check Conditions2` weight processor when you want a fade.
- **A processor never runs at weight 0**, and the Set stops calling it as soon as the product is 0. Do not rely on a "weight 0" call to restore bones.
- **Weight processors short-circuit:** once the running product is ≤ 0.001 the chain returns 0; later processors are not evaluated.
- **Target resolution:** a processor with an **IK Tag** reads `GlobalTargets` only (its Target Index is ignored); without a Tag it reads the Set's **Targets** array. Most processors resolve in `Start` (Set initialization), so swap their target before the Set initializes; `HumanIKGoal` (and the `Origin` of `HumanIKGoalRayCast`) reads the Global Target every pass, so `Target_Add_Global` / Restore take effect live. The editor warns *"This IK Processor uses a Target Index. Assign an IK Tag instead so the Set can be reused by any character."*
- **IK Tag identity = asset name** (`ID = name.GetHashCode()` in `OnValidate`). Renaming a tag changes its ID; two tags with the same name collide. **Automap** finds tags by the shipped names (`IK_Head`, `IK_LeftHand_Goal`, ...).
- **`Animal/Weight State|Mode|Stance` need `MAnimal` on the Animator's GameObject** (`anim.TryGetComponent`), otherwise they disable themselves with *"The State weight processor requires an Animal Controller. Disabling it"*.
- **`IKGenericLookAt` and the look-at processors need an Aimer.** `IKSet.Initialize` fills `aimer` from the IK Manager's GameObject; if none, `IKGenericLookAt` logs a warning and sets itself inactive.
- **Libraries are deep-copied** (`IKSetLibrary.CloneSets`); the asset is never modified at runtime. **Load on Awake + Override** replaces every Set on the manager.
- **Super Item IK profiles are per-character copies** when **Runtime** is on (the default). Off = the asset itself is used (tuning mode, Editor only); in builds a remapped profile is always copied.
- **`Set_Enable` does nothing while the IK Manager is disabled**, and `Set_Weight` does nothing on an inactive Set.
- **Scale Multiplier scales position offsets only:** IK Manager value × the Set's value multiplies the Goal / Hint / Body / Sole / Normal offsets of the built-in processors; rotations and ray lengths are untouched.
- **Global Targets remember their start value** (snapshot when the manager initializes): `Target_Restore_Global(tag)` / `Targets_Restore_Global()` (IKReaction *Restore Targets*) put them back; *Clear Targets* leaves the Tag empty.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Humanoid processors (goals, look-at, foot, bone rotation) do nothing; generic ones work | IK Manager not on the Animator's GameObject, or no Animator layer has **IK Pass** | Move the component; tick IK Pass on the layer(s) |
| Look-at works in Play Mode for one frame then dies / warning about Aimer | Set has no `aimer` (no `Aim` on the manager's GameObject) | Add `Aim` there or drag it into the Set's Aimer field |
| Head ignores the camera on AI | `Aim` **Use Camera** off and no Aim Target | `aim.SetTarget(t)`, `AimReaction`, or AI task *General/Set Look At-Aim* |
| Head snaps back to forward when turning | `WeightLookAt` range (Look At Range) too narrow | Widen **Look At Limit** (min fade start, max zero) |
| Look-at pops on/off | Gating with a processor's local Check If | Use a `Check Conditions2` / `Animal/Weight State` weight processor on the Set |
| Pelvis sinks / smoothing too fast / offsets 4× strong | Custom humanoid processor integrates once per IK layer | Tick-guard the solve (template), or set **Layer Index** |
| Warning `...has no Target set for the [IK Processor: X] with the Tag Y. Please add a reference in the [Targets Global] list .` | Global Target row missing / empty | Add Tag→bone row or press **Automap** |
| Pistol/Bow aim twisted on Synty or Mixamo | Profiles authored for the default biped | Assign **IK Set Remap** (Super Item) or **IK Profiles** (Weapon Manager) for that rig |
| Two characters with the same item fight over IK / warning `...is used un-copied by [A] and [B]...` | Item **Runtime** IK toggle off | Turn **Runtime** back on after tuning |
| Weapon aim IK never applies | Animator lacks the `IKAim` float param/curve (weight stays 0) | Add the params the Weapon Manager names |
| Super Item IK Profile ignored | No `IKManager` on the character (so `SuperItemManager.IKManager` stays empty), or the IK Manager is disabled | Add/enable an IK Manager on the Animator GameObject |
| Custom processor missing from the **+** menu | Class is abstract, does not derive from `IKProcessor`, or the script did not compile (the assembly does not matter) | Fix the class; without `[System.Serializable]` it is listed but not saved |
| Hand/foot offsets miss on a scaled rig or a bigger carried box | Position offsets authored for another scale | **Scale Multiplier** on the IK Manager (rig) or the Set (`IKReaction` **Set Scale**) |
| Hand IK keeps following the dropped object | Global Target still points at it | IKReaction *Restore Targets* on drop |
| Lock-on camera orbits when enemy is close | Camera-space Body (Position Composer) + Aim on a different target feeding each other | Use the `LockOnCameraPivot` + Third Person Follow setup of `CM Lock On Target` |
| IK or arrows latch onto a stuck projectile instead of a bone | Custom hierarchy walk visits runtime grafts | Skip subtrees carrying `HierarchyLink` (see reference) |
| AI enemy triggers the player's aim camera / reticle | AI item/prefab raises global MEvents (`Set Camera AimState`, `Weapon Reticle`) | Strip those MEvent calls from AI prefabs (`malbers-ac-events-scriptables`) |

## Verification

- **Verify button** (IK Manager ▸ Set ▸ processor list header, only on a live manager): logs per processor, e.g. `[IK Processor: Neck Look At] [OK]` (some add the type, `[IK Processor: X][IKGeneric] [OK]`) or a warning such as `There's no Global Targets with the Tag IK_Head on the IK Manager. Please Add the Tag to your Global Targets and add a Transform value`.
- **Set ▸ Gizmos** toggle: draws the selected processor's gizmos/handles (IK Manager must be expanded in the inspector). `HumanIKFootGround` also has **Show Runtime Debug**.
- **Aim** inspector (General tab, playing): *Camera Side*, *Vertical/Horizontal Angle* (+Raw), *Hit*, *Aim Assist*. Turn on **debug** to draw rays and log `[<name>] - New Target Set [<target>]`.
- **LockOnTarget** debug logs `Locked Target: <name>`, `Locked Next Target: ...`, `Reset Locked Target: [Empty]`.
- Other messages the code prints: `No Animator found on the GameObject [X] or its children`; `[IKManager] Duplicated IK Set name [X]. FindSet() will only return the first one.`; `[IKManager] Automap needs a Humanoid Animator on [X].`; `[IKManager] Automap: no Humanoid bone could be resolved on [X]...`; `[Foot Ground Placement: X] The Animator is not Humanoid...Use [Generic/Quadruped Foot] instead.`; `This character can strafe but there's no Aim component. Please add the Aim component`.
- Watch the Set's weight slider and `OnWeightChanged` while toggling states; the Set weight should ramp, not jump.

## Reference files

- [reference/ik-manager-api.md](reference/ik-manager-api.md) — IKManager / IKSet / IKProcessor / WeightProcessor members, update order, Scale Multiplier, playing Profiles, libraries, remap, reactions
- [reference/processors.md](reference/processors.md) — every built-in IK and Weight Processor with menu path, pass and key fields
- [reference/aim-lookat-camera.md](reference/aim-lookat-camera.md) — Aim, AimTarget, look-at via IK Sets, LockOnTarget, Cinemachine prefabs and scripts
- [reference/weapon-item-ik.md](reference/weapon-item-ik.md) — Weapon `IKProfile`, `WeaponIKProfiles`, Super Item IK profiles, remap, runtime copies
- Templates: [IKBonePointAtAim.cs.txt](templates/IKBonePointAtAim.cs.txt), [HumanIKGoalFollow.cs.txt](templates/HumanIKGoalFollow.cs.txt), [WeightDistanceToAimTarget.cs.txt](templates/WeightDistanceToAimTarget.cs.txt)
