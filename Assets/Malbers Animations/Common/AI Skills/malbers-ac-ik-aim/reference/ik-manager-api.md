# IK Manager API Reference

All types in namespace `MalbersAnimations.IK`, folder `Assets/Malbers Animations/Common/Scripts/IK/`, assembly `MalbersAnimations`.

## Update order per tick

```
Animator update
  └─ OnAnimatorIK(layer)            ← once PER Animator layer with "IK Pass" enabled
       IKManager.AnimatorIKAction?.Invoke(animator, Weight, dt, layer)   (Super Item IK profiles hook here)
       foreach Set: set.OnAnimatorIK(animator, Weight, dt, layer)
            → IKProcessor.OnAnimatorIK(set, anim, index, weight, layer)  (only processors with weight > 0)
LateUpdate (IKManager, execution order 1500)
       IKManager.UpdateIKAction?.Invoke(animator, Weight, dt)            (Super Item IK profiles hook here)
       foreach Set: set.CacheValues(animator)  → IKProcessor.CacheValue(...)   (read the animated pose)
                    set.LateUpdate(animator, Weight, dt) → IKProcessor.LateUpdate(set, anim, index, weight)
LateUpdate (Aim, execution order 10000)  → AimDirection / AimPoint for the NEXT IK pass
```

- Animator **Update Mode = Fixed** (Animate Physics): the `LateUpdate` pass runs from a `WaitForFixedUpdate` coroutine instead (`SolveFixedUpdateIK`), with `Time.fixedDeltaTime`.
- The `OnAnimatorIK` pass uses `Time.deltaTime` when the Animator is Normal, else `Time.fixedDeltaTime`.
- `DoProcessor` advances the Set weight (lerp) once per tick even though it runs in both passes.

## Weight pipeline

```
preWeight   = IKSet.Weight × IKManager.Weight
preWeight  *= each active WeightProcessor.Process(set, anim, preWeight)   (Invert → 1 - result)
             (returns 0 as soon as preWeight <= 0.001)
FinalWeight = LerpWeight > 0 ? Lerp(FinalWeight, preWeight, dt × LerpWeight) : preWeight   (once per tick)
             snapped to 1 above 0.999 and to 0 below 0.001
processorWeight = FinalWeight × Processor.Weight × Π(Anim Parameters floats) × (Check If ? 1 : 0)
             → processor called only if processorWeight > 0
```

`IKSet.Weight` itself is animated by `Enable(bool)` over **Enable Time** / **Disable Time** using the **Enter Lerp** / **Exit Lerp** curves, so a Set has two smoothers stacked: the enable coroutine and the Lerp Weight.

Most built-in weight processors return `weight × factor` (the incoming weight, not a bare 0–1 factor) and the Set multiplies that result into the running weight again. At base weight 1 this changes nothing; while the base weight is below 1 (enable/disable ramp, IK Manager `Weight` < 1) every active weight processor multiplies it in once more, so the ramp gets steeper with each one. **Invert** is applied to the returned value: `1 - (weight × factor)`.

## Scale Multiplier (position offsets)

```
OffsetScale = IKManager.ScaleMultiplier × IKSet.ScaleMultiplier        (IKProcessor.OffsetScale(set), both default 1)
```

Processors multiply their **position** offsets by it; rotation offsets, weights and ray lengths are not scaled.

| Processor | Scaled fields |
|---|---|
| `HumanIKGoal` | `OffsetP`, `OffsetH` |
| `HumanIKGoalOffset` | `GoalOffset`, `HintOffset` |
| `HumanIKBodyPosition` | `Offset` |
| `HumanIKFootGround` | `SoleOffset`, `BodyHeightOffset` |
| `HumanIKGoalRayCast`, `HumanIKGoalRayCastPlane`, `IKProcessorQuadrupedFoot` | `NormalOffset` |
| `IKGoalHeightPoint` | `targetPosOffsetDistance` |
| `IKTargetDir` | `positionOffset` |

- Use the **IK Manager** value for a rig whose bones are bigger/smaller than the rig the Sets were authored on (one Library for several character sizes); use the **Set** value for one Set (e.g. *Carry Box* = the scale of the box being carried).
- Runtime: `ikManager.Set_ScaleMultiplier("Carry Box", 1.5f)`, `set.SetScaleMultiplier(value)` (values ≤ 0 are ignored), or `IKReaction` **Set Scale** + **Scale** (applied before the Set is enabled, so the first IK frame already uses it).
- Scene handles and gizmos draw the scaled offset; dragging a handle divides by the scale, so the stored value stays unscaled.
- A Set saved before the field existed can deserialize `ScaleMultiplier` as 0; `OffsetScale` treats 0 or less as 1.

## IKManager (MonoBehaviour, `IIKSource`)

`[AddComponentMenu("Malbers/IK/IK Manager")]`, `[DisallowMultipleComponent]`, `[DefaultExecutionOrder(1500)]`. Must sit on the Animator's GameObject for `OnAnimatorIK`.

| Field | Default | Meaning |
|---|---|---|
| `animator` | found in `Awake` | Animator driven. Missing → `No Animator found on the GameObject [X] or its children` and the component disables itself |
| `Weight` | 1 | Global multiplier for every Set |
| `ScaleMultiplier` (*Scale Multiplier*) | 1 | Multiplies every position offset of all processors (see above). Min 0.0001 |
| `sets` | — | `List<IKSet>` |
| `library` (*IK Sets Library*) | null | `IKSetLibrary` applied on Awake when **Load on Awake** |
| `LibraryMode` | Override | `IKSetLoadMode.Override` (replace all Sets) / `Additive` (append) |
| `LoadLibraryOnAwake` (*Load on Awake*) | true | Off = bake in the Editor with **Load** |
| `AutomapOnAwake` (*On Awake* next to **Automap**) | false | Runs `Automap(true)` in `Awake` (after the Library is loaded): every row whose Tag matches an Avatar bone or goal transform is assigned from this rig, replacing a Transform already on that row; rows with other Tags are kept. Only IK Tags that are loaded (referenced by the character, its Sets, Library or Remap) can be found at runtime |
| `Remap` (*IK Set Remap*) | null | `IKSetRemap`: rig-specific replacement for IK Set Profiles handed in by items |
| `GlobalTargets` | — | `List<IDPair<IKTag, TransformReference>>`; built into `GlobalTargets_Dic` (`Dictionary<int, Transform>`) on first `OnEnable`, and copied into `GlobalTargets_Default` (the snapshot used by the Restore methods) |

Inspector: `Animator`, `Weight`, `Scale Multiplier`, foldout **Global IK Targets [n]**, **IK Set Remap**, **IK Sets Library**, then the Set list. Buttons: **Automap** (Humanoid Animator only; when rows are already filled it asks *Fill Empty Only / Cancel / Overwrite All*), **Get Targets** (shown while the list is empty: collects every Set target into Global Targets), **Clear Targets**, per Set **Save / Copy / Paste**, library **Load / Save**, and **Verify** on each Set's processor list. In Play Mode, while the selected processor draws Scene handles, Unity's own Move/Rotate tool on the character is hidden.

Public API:

| Member | Notes |
|---|---|
| `void Set_Enable(string set, bool value)` / `Set_Enable(string)` / `Set_Disable(string)` | Comma-separated names allowed. Ignored while the manager is disabled. Smooth (coroutine) |
| `void Set_Weight(string set, bool value)` | Sets `Weight` 1/0 instantly on **active** Sets only |
| `Set_Weight_1(string)` / `Set_Weight_0(string)` | Shortcuts for `Set_Weight(set, true)` / `Set_Weight(set, false)` (UnityEvent-friendly, no bool argument) |
| `void Set_ScaleMultiplier(string set, float value)` | Comma-separated names allowed. Sets the Set's `ScaleMultiplier` (values ≤ 0 ignored) |
| `IKSet FindSet(string set)` | First Set with that name (duplicates log `[IKManager] Duplicated IK Set name [X]...`) |
| `void Target_Set(string set, Transform newTarget, int index)` / `Target_Set(string set, Transform[] targets)` | Local Targets array |
| `void Target_Clear(string set)` / `Target_Clear(string set, int index)` | |
| `void Target_Add_Global(IDPair<IKTag, TransformReference>)` | Add/replace in dictionary and list (ignored when the Tag or the Transform is null) |
| `void Target_Remove_Global(IDPair<IKTag, TransformReference>)` | Sets the entry to null (the row stays, empty) |
| `void Target_Restore_Global(IKTag)` / `Target_Restore_Global(IDPair<IKTag, TransformReference>)` | Puts the Tag back to the Transform it had when the manager initialized (null if it had none). The pair overload only reads the Tag |
| `void Targets_Restore_Global()` | Restores every row of `GlobalTargets` |
| `Dictionary<int, Transform> GlobalTargets_Default` | The snapshot the Restore methods read |
| `IKSet Profile_Play(IKSetProfile)` | Play Mode only. Adds a runtime copy of the profile (after `Remap`) as a Set of this character and enables it; returns the running Set. Already playing → re-enables and returns the same Set |
| `void Profile_Stop(IKSetProfile)` / `Profile_StopAll()` | Disables the copy (Disable Time) and removes + destroys it once it is inactive |
| `bool Profile_IsPlaying(IKSetProfile)` / `IKSet Profile_GetSet(IKSetProfile)` | Keyed by the **authored** profile asset |
| `void Processor_SetEnable(string set, string processor, bool value)` | First processor whose `name` **contains** the string |
| `int Automap(bool overwrite = false)` / `Automap(bool overwrite, IReadOnlyDictionary<string, IKTag> tags, bool warnMissingTags)` | Humanoid only; returns rows assigned. The first overload only sees IK Tags that are loaded in memory |
| `IKSetProfile ResolveProfile(IKSetProfile)` / `bool HasProfileOverride(IKSetProfile)` | Through `Remap` |
| `Library_Load()`, `Library_Load(IKSetLibrary)`, `Library_Load(IKSetLibrary, IKSetLoadMode)`, `Library_Override(lib)`, `Library_Add(lib)` | Deep copies; safe at runtime (old Sets get `OnDisable`, new ones `Initialize`+`OnEnable`) |
| `List_GlobalTarget_HasTag(IKTag|string)`, `List_GlobalTarget_GetTagValue(IKTag)`, `List_GlobalTarget_HasTagValue(IKTag)` | Inspector list queries |
| `Action<Animator,float,float,int> AnimatorIKAction`, `Action<Animator,float,float> UpdateIKAction`, `Action<IKManager> OnValidateAction` | Hooks used by `SuperItemManager` |
| `Dictionary<Transform, Quaternion> BindPose` | Rest local rotations of every skinned bone, cached in Awake (used by additive processors) |
| `internal Transform GetTargetByTag(IKTag)`, `internal bool AnimatePhysics` | Internal to the assembly |

Automap tag names (asset names must match): `IK_Root` (manager transform), `IK_Hip`, `IK_Spine0`, `IK_Chest`, `IK_UpperChest`, `IK_Neck 1`, `IK_Head`, `IK_LeftShoulder`, `IK_RightShoulder`, `IK_LeftUpperArm`, `IK_RightUpperArm`, `IK_LeftForearm`, `IK_RightForearm`, `IK_LeftHand`, `IK_RightHand`, `IK_LeftFoot`, `IK_RightFoot`, `IK_LeftThigh`, `IK_RightThigh`, `IK_LeftLowerLeg`, `IK_RightLowerLeg`, plus goal transforms whose names contain `goal` + side + hand/foot/elbow/knee → `IK_<Side>Hand_Goal`, `IK_<Side>Foot_Goal`, `IK_<Side>Elbow_Goal`, `IK_<Side>Knee_Goal`. Shipped tags also include `IK_Neck 2..4`, `IK_OffHand`.

Automap details:
- **Side of a goal name:** the words `left` / `right` win; otherwise a single `l` / `r` counts only as a whole token between `_`, space, `.`, `-` or `:` (`Hand_L_Goal`, `Bip01 R Foot Goal`). A name with no side is skipped.
- **Avatar not bound to the hierarchy** (`GetBoneTransform` returns null, e.g. one shared Avatar on a renamed model): the bone names stored in the Avatar are searched on the hierarchy instead. Nothing found → `[IKManager] Automap: no Humanoid bone could be resolved on [X]. Check that the Avatar [Y] matches this hierarchy.`
- **Missing Tag asset** (button only): `[IKManager] Automap: no IK Tag asset named [X] was found on the project.` The button ends with `[IKManager] Automap: assigned N Global Target(s) from the Humanoid Avatar of [X].`
- **Empty rows are also auto-filled by bone name** (any rig, generic included) whenever the component validates in the Editor: a row whose Tag name contains `head`, `neck` (the number in the Tag picks the N-th `neck` bone down the chain, `IK_Neck 3` = third; a shorter chain leaves the row empty), `upperchest`, `chest` gets the first child transform with that word in its name, and `root` gets the manager transform. Check the result on rigs with unusual bone names.

## Playing an IK Set Profile on a character

`Profile_Play(profile)` (or `IKReaction` **Use Profile** + Activate) is for Sets that do not belong to the character's own list: an interaction pose shipped with a prop, a zone, an ability.

1. The profile goes through the character's **IK Set Remap** (`ResolveProfile`), is `Instantiate`d (named `<asset> (Runtime)`) and its Set is appended to `sets`, initialized and enabled with its **Enable Time**. Each character gets its own copy, because processors cache per-character state.
2. `Profile_Stop(profile)` (IKReaction Deactivate) fades it with **Disable Time**, then removes the Set and destroys the copy. A new `Profile_Play` during the fade creates a fresh copy.
3. Disabling the IK Manager removes copies that were fading out; destroying it destroys the ones still playing.
4. The Set must use **IK Tags** (an asset cannot hold scene Targets): hand it the prop's transforms with `Target_Add_Global` / IKReaction *Set Targets*, and *Restore Targets* when it stops. One IKReaction plays the profile **before** it applies its own targets, which is fine for `HumanIKGoal` (reads the Tag every pass); processors that resolve their bone in `Start` need the Global Target set by an earlier reaction or call.
5. The running Set is found by `Profile_GetSet(profile)`; its name is the Set name stored in the asset, so `Set_Weight` / `Set_ScaleMultiplier` by name also work while it plays.

## IKSet ([Serializable] class)

| Field | Default | Meaning |
|---|---|---|
| `name` (StringReference) → `Name` | | Key used by every API |
| `active` | true | Set runs at all |
| `EnableTime` / `DisableTime` | 0 / 0.25 | Seconds of the enable/disable ramp |
| `Gizmos` | false | Draw processor gizmos/handles |
| `weight` → `Weight` | 1 | Base weight |
| `ScaleMultiplier` (*Scale Multiplier*, under *IK Set General Properties*) | 1 | Multiplies this Set's position offsets on top of the IK Manager value |
| `Targets` | | `TransformReference[]` local targets |
| `ClearTargetsOnDisable` | false | Empties `Targets` at the end of `DisableSmooth` |
| `aimer` | auto (`owner.GetComponent<Aim>()`) | `Aim` read by look-at processors |
| `IKProcesors` | | `[SerializeReference] List<IKProcessor>` (alias `Processors`) |
| `weightProcessors` | | `[SerializeReference] List<WeightProcessor>` |
| `LerpWeight` | 5 | Lerp speed of `FinalWeight`; 0 = instant |
| `EnterLerp` / `ExitLerp` | linear | Curves of the enable/disable ramp |
| Events | | `OnWeightChanged` (FloatEvent), `OnSetEnable`, `OnSetDisable` (UnityEvent) |

Runtime: `FinalWeight`, `Owner` (IKManager), `sharedVars` (`Dictionary<string, object>` for processors to share data), `CurrentState`, `CurrentStance`. Methods: `Initialize(IKManager)`, `OnEnable/OnDisable(Animator, HashSet<int>)`, `Enable(bool)`, `SetWeight(bool)`, `SetScaleMultiplier(float)`, `SetTarget(Transform, int)`, `SetTargets(Transform[])`, `ClearTarget(int)`, `ClearAllTargets()`, `CacheValues(Animator)`, `OnAnimatorIK(...)`, `LateUpdate(...)`. Internal: `CurrentTick` (render frame, or `Time.fixedTimeAsDouble` when the Animator is Fixed), `InAnimatorIKPass`, `Verify`, `OnValidate`, `Processor_SetEnable`.

Inspector (shared `IKSetDrawer`): tabs **IK Set [n]**, **Weight Processors [n]**, **Events**. The first tab has the foldout **IK Set General Properties** (Enable Time, Disable Time, the Gizmos toggle, Scale Multiplier, Aimer) and the processor list; the second has **Lerp Weight** and the weight list. Processor rows show the Active toggle, name, IK Tag (only when the processor needs a target), Weight and **D** (duplicate); the green **Verify** button sits in the list header. The selected processor is drawn below the list with `[Target: <name>]` or `[No Target Needed]`, **Anim Params [IKProcessor]** (+/- rows) and **Conditions [IKProcessor]**. While playing on a manager a yellow **Final Weight** readout is shown. In an asset (profile/library) the scene-bound parts (Aimer, Targets array, Verify, the Animator parameter picker) are hidden, so asset Sets must use IK Tags.

## IKProcessor (abstract, [Serializable], held by [SerializeReference])

| Member | Kind | Notes |
|---|---|---|
| `string name`, `bool Active`, `float Weight` | fields (hidden, drawn by the Set) | |
| `int TargetIndex` | field, `[Min(-1)]` | Index into `IKSet.Targets`; shown only when `RequireTargets && Tag == null` |
| `string[] AnimParameters` | field | Animator float params multiplied into the weight (missing names ignored) |
| `Conditions2 CheckIf` | field | Local hard gate (evaluated once per tick per phase) |
| `IKTag Tag` | field | When set, target comes from Global Targets |
| `Transform Bone { get; set; }` | property | Set in `Start` = `GetTarget(set)` |
| `abstract bool RequireTargets { get; }` | | false for Avatar-only processors |
| `virtual Transform GetTarget(IKSet set)` / `GetTarget(IKSet set, IKTag tag)` | | Tag path vs index path |
| `virtual void Start(IKSet, Animator, int index)` | | Called from `IKSet.Initialize`. Base logs a warning if a tagged target is missing |
| `virtual void CacheValue(IKSet, Animator, int)` | | Right before the LateUpdate pass (store the animated pose) |
| `virtual void OnEnable/OnDisable(IKSet, Animator, int)` | | With the manager/Set |
| `virtual void OnAnimatorIK(IKSet, Animator, int index, float weight, int layer)` | | IK pass |
| `virtual void LateUpdate(IKSet, Animator, int index, float weight)` | | Transform pass |
| `virtual void OnDrawGizmos(IKManager, IKSet, Animator, float weight)` | | Selected processor, Set Gizmos on |
| `abstract void Verify(IKManager, IKSet, Animator, int index)` | | Run by the **Verify** button; log `[OK]` or warnings |
| `float GetProcessorAnimWeight(Animator)`, `float GetProcessorConditionWeight(IKSet, Animator)` | | Used by the Set |
| `static float OffsetScale(IKSet set)` | public static | IK Manager × Set Scale Multiplier; multiply position offsets by it (null Set → 1; a Set without Owner → the Set value only) |
| `internal virtual OnSceneGUI(IKSet, Animator, Object target, int index)`, `internal virtual OnValidate(IKManager, IKSet)` | | Overridable only inside the `MalbersAnimations` assembly. A processor that overrides `OnSceneGUI` counts as "has Scene handles" (the IK Manager hides Unity's transform tool for it in Play Mode) |

Custom processors may live in any assembly that references `MalbersAnimations`: the **+** menu is built from `MTools.GetAllTypes<IKProcessor>()`, which in the Editor uses `TypeCache` over every assembly and lists each non-abstract subclass under its `[AddTypeMenu]` path (the class name when the attribute is missing). The menu creates the instance with `Activator.CreateInstance`, so keep a public parameterless constructor. From outside the assembly the `internal` members are out of reach: no Scene handles (`OnSceneGUI`), no `OnValidate`, no `IKSet.CurrentTick` / `InAnimatorIKPass` (compute the tick yourself as the templates do), and `IKManager.GetTargetByTag` (use the public `GetTarget(set, tag)` or `manager.GlobalTargets_Dic`).

`IKProcessorOnAnimIK : IKProcessor` adds `int LayerIndex` (`[Min(-1)]`, default 0) and `public abstract void OnAnimatorIK(IKSet set, Animator anim, int index, float weight)`. Its 5-argument override filters first: `if (LayerIndex > 0 && LayerIndex != layer) return;` — 0 means **every** IK layer (there is no "base layer only" value).

## WeightProcessor (abstract, [Serializable], [SerializeReference])

| Member | Notes |
|---|---|
| `virtual string DynamicName` | Row label |
| `bool Active`, `bool Invert` | Toggle / red "invert" button on the row |
| `abstract float Process(IKSet set, Animator Anim, float weight)` | Return `weight × factor` |
| `virtual void OnEnable(IKSet, Animator)` / `OnDisable(IKSet, Animator)` | Subscribe/unsubscribe to character events here |
| `virtual void OnDrawGizmos(IKSet, Animator)` / `OnHandlesGizmos(IKSet, Animator)` | |

Adding one in the inspector: add an element to **Weight Processors**; an empty row shows a type dropdown (all assemblies, public, non-abstract, `[Serializable]`). If the new row duplicated the previous processor, press its trash icon to clear it and pick the type.

## Assets

| Asset | Create menu | Content / behaviour |
|---|---|---|
| `IKTag` (`IDs`) | `Malbers Animations/IK Tag` | `ID = name.GetHashCode()` on validate |
| `IKSetProfile` | `Malbers Animations/IK/IK Processor Profile` | One `IKSet set`. `internal Initialize(IKManager)`. Paste button imports a Set copied from an IK Manager. **Preview** field (not saved): drop a scene character's IK Manager to see and drag the selected processor's Scene handles on it while the asset is selected (the Set's Gizmos toggle must be on). Edits go to the asset; an item playing a **Runtime** copy does not show them live |
| `IKSetLibrary` | `Malbers Animations/IK/IK Set Library` | `Description`, `List<IKSet> sets`, `CloneSets()`, `StoreSets(List<IKSet>)`, `static DeepCopy(List<IKSet>)` |
| `IKSetRemap` | `Malbers Animations/IK/IK Set Remap` | `Description`, `remap` (`List<IDPair<IKSetProfile, IKSetProfile>>` default→rig), `Initialize()`, `TryGetProfile`, `GetProfile`, `HasProfile`. Half-filled rows ignored; call `Initialize()` after editing at runtime |

Shipped: `Common/Assets/IK/Default|Mixamo|Synty/` (`IK Library - Default 3DsMax Biped`, `IK Library - Mixamo`, `IK Library - Synty`, `IK Library - Synty_Sidekicks`, per-item `IK Set - Bow|Pistol|Rifle|Spear|Throw (<Rig>)` (no Throw set for Mixamo), `Super Item Remap - Mixamo|Synty|Synty_Sidekicks`).

## Drivers

| Class | Type | Key members |
|---|---|---|
| `IKReaction` | `Reaction`, menu `Malbers/IK`, ReactionType `IIKSource` | `action` (`IKReactionType.Activate/Deactivate`), `UseProfile` (*Use Profile*: play/stop an asset instead of a named Set) → `IKSet` (StringReference, default "IKSetName", comma list) or `Profile` (`IKSetProfile`), `SetScale` + `Scale` (FloatReference, new Set Scale Multiplier), `targetAction` (`IKReactionTargetType.SetTargets/ClearTargets/RestoreTargets`), `targets` (`IDPair<IKTag, TransformReference>[]`). *Restore Targets* ignores the Transforms and, with an empty list, restores **every** Global Target; Set/Clear with an empty list do nothing. Reactor must be an `IKManager`. Row label e.g. `IK Activate [Carry Box] x1.5 (SetTargets 2)`, `IK Play Profile [X]` |
| `IKBehavior` | `StateMachineBehaviour` | `IKSet`, `OnEnter`+`enable`, `OnExit`+`m_enable`, `OnTime`+`timeThreshold` (RangedFloat 0.4–0.8) + `_enable`. Finds `IIKSource` on the Animator GameObject |
| `IKConnector` | MonoBehaviour, `Malbers/IK/IK Connector` | `ikSet` (comma list), `SetTargetOnSource`, `SetTargetOnEnable`, `targets`; `Set_IKSource(GameObject|Component)`, `Targets_Set()`, `Targets_Clear()`, `Set_Enable(GameObject|Component)`, `Set_Disable(...)`, `Set_Enable()`, `Set_Disable()` |
| `Zipline` | Animal State (see `creating-animal-states`) | **Hands IK**: `LeftHandTarget` / `RightHandTarget` (IK Tags). While on the line the State moves the Global Target Transforms of those tags onto the line every frame (at the Tag Profile pivot, facing along the line). Map those tags to helper Transforms, never to bones. The hands follow only when an enabled Set has hand goal processors (`HumanIKGoal`) using the same tags; the grip is the goal's position offset. Needs an IK Manager on the character |
| `IIKSource` | interface (`MalbersAnimations`) | `Owner`, `Set_Enable(string)`, `Set_Enable(string,bool)`, `Set_Weight(string,bool)`, `Set_Disable(string)`, `Target_Set(string, Transform[])`, `Target_Clear(string)`, `Target_Set(string, Transform, int)`, `Target_Clear(string, int)`, `FindSet(string)` |

## Hierarchy walks and runtime grafts

Projectiles and effects that stick to a character are parented under a runtime link object marked with the `HierarchyLink` component (`MalbersAnimations`, `Utilities/Tools/HierarchyLink.cs`). `MTools.GetClosestTransform` skips those subtrees. Any custom code that walks a character's hierarchy to find bones or IK targets (closest bone, tag search, target discovery) should do the same: `if (t.TryGetComponent<HierarchyLink>(out _)) skip the whole branch`, otherwise it can pick a stuck arrow instead of a bone.
