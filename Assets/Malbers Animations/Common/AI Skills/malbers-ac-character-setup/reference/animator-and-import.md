# Animator controller, import settings and FBX pitfalls

Paths relative to `Assets/Malbers Animations/`. The full parameter contract (types, who writes each) is in `malbers-ac-core` ▸ `reference/ids-input-animator.md`; this file covers what you do when **setting up** a character.

## 1. Which controller

| Character | Controller to start from | Layers |
|---|---|---|
| Humanoid, Super Item | `Animal Controller/Super Item/AC Human v6.controller` | `States`, `Left Arm Pose`, `Right Arm Pose`, `Mode (Left Arm)`, `Mode (Right Arm)`, `Mode (Both Arms)`, `Modes (Full Body)`, `Mode (Upper Body)` |
| Humanoid, legacy Weapon Manager | `Common/Human Anims/AC Human v5.controller` | |
| Humanoid rider | `Horse AnimSet Pro/2 - Animations/AC Human v6 Rider.controller` | + Mounted layer (`malbers-ac-riding`) |
| Quadruped | `Animal Controller/Wolf Lite/Animations/Wolf Lite Animal v2.controller` or the pack animal closest to yours | `States`, `Modes`, `Additive`, `UpperBody` |
| Minimal / capsule | `Animal Controller/Empty Controller/Empty Controller.controller` | `Base Layer` |

**Humanoids:** use `AC Human v6` directly — Mecanim retargets every clip to any Humanoid avatar. Only duplicate it if you will change states/clips; to swap a handful of clips without forking the graph use a Unity **Animator Override Controller** on top of it (states, tags, parameters and StateMachineBehaviours are kept).

**Duplicating** (Ctrl+D on the `.controller`): the copy keeps every state, tag, transition, parameter and behaviour, and still points to the original clips. Then replace motions. Never rename the parameters or the state tags unless you also rename them in MAnimal ▸ Advanced (parameters) / the StateID assets (tags).

## 2. The contract you must keep while editing

- **Base layer (layer 0) tags** = StateID names (`Idle`, `Locomotion`, `Jump`, `Fall`, `Swim`...). An untagged base-layer state logs `The Current Animation State does not have any animation Tag` and the state never finishes (see `creating-animal-states`).
- **Any State → state** transitions use `StateOn` (trigger) + `State Equals <id>`.
- **Mode states** carry a `ModeBehaviour` and are reached with `ModeOn` + `Mode Equals <ModeID*1000+ability>` on a non-base layer (see `malbers-ac-modes`). Without any `ModeBehaviour` MAnimal warns `Please check your Animator Controller. There's no Mode Behaviors Attached to it...`.
- **Required parameters** (defaults): `Vertical`, `Horizontal` (float), `State`, `LastState`, `StateEnterStatus`, `Mode`, `ModeStatus` (int), `StateFloat` (float), `StateOn`, `ModeOn` (trigger), `Grounded`, `Movement` (bool). A missing one ⇒ Unity logs `Parameter 'X' does not exist.` `SpeedMultiplier` (float) is optional but the shipped controllers use it for per-speed animation speed.

## 3. Setup tools

| Tool | Where | Does |
|---|---|---|
| **Required Animator Parameters ▸ `*`** | MAnimal ▸ Advanced tab | For each required name configured on this MAnimal: `Added to the Animator [<controller>] the  <Type> Parameter [<name>]` or `Animator [<controller>] already has the <Type> Parameter: [<name>]` |
| `+` per parameter row | MAnimal ▸ Advanced ▸ Required / Optional Animator Parameters | Creates that single parameter |
| **AC Animator Tools** window | `Tools ▸ Malbers Animations ▸ Animator Tools` | Tabs ` States`, ` Modes`, ` Stances`, ` Transitions`: batch-create transitions/conditions for the selected Animator states, `P` / `p` buttons add the required/optional parameters, using the names set on the window's Animal (MAnimal defaults when no Animal is assigned) |
| **Add Mode Animations** | Project right-click on FBX/clips ▸ `Assets ▸ Malbers Animations ▸ Add Mode Animations` | Adds the selected clips as states in a chosen layer / sub-state machine for a Mode, then opens Animator Tools on the Modes tab |
| **Copy / Paste Animator Layer** | `Assets ▸ Malbers Animations ▸ Copy Animator Layer` / `Paste Animator Layer` (also on the right-click menu of any AnimatorController field) | Move a whole layer (e.g. `Modes`) between controllers |
| **Copy / Paste Behaviors** | Animator window: right-click a state ▸ `Copy All Behaviors`, `Paste Behaviors`, `Paste Behaviors New-Only`, `Paste Behaviors Override`; also `Tools ▸ Malbers Animations ▸ Animator ▸ ...` | Move `ModeBehaviour`, messages, etc. between states |
| **Animator States Unhide Fix** | Select controller(s) ▸ `Tools ▸ Malbers Animations ▸ Tools ▸ Animator States Unhide Fix` | Resets the internal hide flags of every state and sub-state machine (`Fixing N states done!`) |
| **FBX Clip Overrider** | `Tools ▸ Malbers Animations ▸ Editor ▸ FBX Clip Overrider` or Project right-click `Assets ▸ Malbers Animations ▸ FBX Clip Overrider` | Batch-edit clip import settings (curves, events, time, loop, root-motion bake options, mask, mirror, additive pose) across FBX files |
| **Show All IDs** | `Tools ▸ Malbers Animations ▸ Show All IDs` | Lists State/Mode/Stance/Action ids for your transitions |

## 4. Import settings

| Setting | Humanoid clips (AC Human) | Generic creature clips |
|---|---|---|
| Rig ▸ Animation Type | Humanoid | Generic, **Root node** = hip/root bone, Avatar from the same model for every animation FBX (*Copy From Other Avatar*) |
| Loop Time | Idle/locomotion/swim/fly loops on | same |
| Root Transform Rotation | Bake Into Pose for straight moves; **off** for turn-in-place / turning clips | same |
| Root Transform Position (Y) | Bake Into Pose, Based Upon *Original* / *Feet* for ground clips; off for jumps if the jump height is in the clip | same |
| Root Transform Position (XZ) | **Not baked** for locomotion (AC reads root motion) | same |
| Model scale | Real-world size at transform scale 1 | same |

In-place clip packs: bake nothing special, set the Speed Set `Root Motion Pos` = 0 and use `MSpeed.Position` (see SKILL.md table).

## 5. FBX re-import pitfall

**Symptom:** after upgrading Unity, changing FBX import settings, re-exporting an FBX or re-importing the project, some states play nothing (character freezes in the previous pose or T-pose for that state), with **no console error**.

**Cause:** animation clips embedded in an FBX are sub-assets identified by a local file ID. A re-import under a newer model-importer version, or a renamed/reordered take, can give clips **new local IDs** while the FBX GUID stays the same. Every controller that referenced the old `{fileID, guid}` pair now resolves to a null motion. Unity only reports dangling *local* IDs inside the same file (`Broken text PPtr`); dangling references to another asset's sub-object are silent. The same stale ID is usually present in **several** controllers.

**Prevention:**
- Keep your own clips in FBX files you do not re-export after wiring them, or extract them to `.anim` assets (select clip in the FBX ▸ Ctrl+D) and wire the `.anim` files.
- After any FBX re-import or Unity upgrade, audit controllers with [../templates/AnimatorNullMotionAuditor.cs.txt](../templates/AnimatorNullMotionAuditor.cs.txt).
- Commit to version control before re-importing so you can diff `.controller` files.

**Fix:** open each flagged state and re-assign the clip from the FBX (the FBX shows the clips with their current IDs). For many states, compare the controller's `{fileID: N, guid: G}` references with `AssetDatabase.TryGetGUIDAndLocalFileIdentifier` of the clips now inside `G` and re-point through the Editor API (`AnimatorState.motion = clip`), never with text replacement unless you have a backup.

## 6. Controller cleanup (`Broken text PPtr`)

`Broken text PPtr in file(<controller>). Local file identifier (N) doesn't exist!` on a `.controller` almost always means **orphaned sub-assets** (deleted states/transitions/blend trees that Unity keeps re-serializing), not a broken live graph. Heavily edited or copied controllers accumulate them.

Safe procedure:
1. Back up the `.controller` (version control).
2. Collect everything **reachable** from the controller root: walk `SerializedObject`/`SerializedProperty` object references that point into the same asset path, starting at `AssetDatabase.LoadMainAssetAtPath`. Use reachability, not "is referenced by something" — orphaned subtrees reference each other.
3. Remove unreachable sub-assets (`AssetDatabase.RemoveObjectFromAsset` works for loadable ones; sub-assets with a missing script load as null and can only be removed from the YAML text, with the editor closed or followed by `AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`).
4. Verify layer/parameter/state/transition/behaviour counts are unchanged and play-test.

If unsure, rebuilding the damaged layer with **Copy / Paste Animator Layer** into a fresh controller is the low-risk alternative.
