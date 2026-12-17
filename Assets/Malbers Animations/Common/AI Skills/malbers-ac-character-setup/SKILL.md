---
name: malbers-ac-character-setup
description: Use when building a new playable Malbers Animal Controller (AC) character in Unity — a humanoid model on the shipped Human templates (Create Human window, Human Player (Super Item), Mixamo, Synty), a quadruped or creature from scratch (MAnimal, CapsuleCollider, Animator controller, pivots, Ground Layer, Speed Sets, State assets), or the prefab variant chain (Base → Player → AI, Player Core, Malbers Tag Player). Covers MInputLink + PlayerInput, Cinemachine cameras (Cameras CM3, Camera Target hook), mobile input, HumanoidParent, ScaleBonesFix, SwapCharacter, and the Performance Optimizer window for many animals. Symptoms: "There's no Avatar on the Animator", "The Animal must have at least one State added", "Player Input not found. MInputLink component disabled", floating or sinking, "Internal Collider [...] is on the Ground Layer Mask", mouse clicks ignored over UI, pink materials, clips empty after an FBX re-import, "Broken text PPtr", "Unsupported type" or "missing entry for Refid" on prefab save.
---

# Malbers AC — Character Setup

## Overview

A playable AC character is **one root GameObject** carrying `MAnimal` + `Animator` + `Rigidbody` + a main `CapsuleCollider` (all four on the same object; `MAnimal.Awake` warns otherwise), an **input source** (`MInputLink` talking to a Unity `PlayerInput` in the scene), a **camera** that follows a `Camera Target` hook, and optional modules (`Stats`, `MDamageable`, `Aim`, `IKManager`, `SuperItemManager`...). The skinned mesh and its bones are a **child** of that root.

Two ways to build one:

| Character | Fastest path |
|---|---|
| Humanoid (Avatar = Humanoid) | Right-click the model in the Hierarchy ▸ **Malbers Animations ▸ Create Human** ▸ pick a base prefab ▸ save the result as a **Prefab Variant**. All humanoid AC animations are retargeted through Mecanim, so no animation work is needed. |
| Quadruped / creature / any Generic rig | Copy the closest demo animal (`Wolf Lite`, a pack animal, a dragon) and swap the model, or add `MAnimal` to your root and assemble States, a duplicated Animator controller, pivots and Speed Sets yourself. There is **no creation wizard** for non-humans. |

**Core principle: never edit the shipped base prefabs.** Make variants (`Base → your Player variant → your AI variant`) so package updates keep flowing into your character.

## When to Use / When NOT

Use for: new character from a model, rig/collider/layer setup, Animator controller duplication, pivots/ground alignment, speed tuning at setup time, player vs AI prefab structure, camera + input hookup, mobile hookup, validating a character, FBX re-import breakage, prefab-override errors on character prefabs.

Not this skill:
- How MAnimal works, API, IDs, Animator parameter contract in depth → `malbers-ac-core`
- Writing a custom State → `creating-animal-states`
- Attacks, Modes, combos, Stances/Speed Sets in depth → `malbers-ac-modes`
- Turning the player into an AI/NPC (brain, NavMesh, `Convert To AI Character`) → `malbers-ac-ai`
- Weapons, holsters, per-character item offsets → `malbers-ac-super-item`
- Health, damage, death, respawn → `malbers-ac-damage-stats`
- IK, Aim, look-at, lock-on camera → `malbers-ac-ik-aim`
- Riders and mounts → `malbers-ac-riding`
- MEvents, Scriptable Variables, TransformHooks, Tags, Reactions → `malbers-ac-events-scriptables`

## Working in a customer project

1. **Inspect first.** If you have Unity Editor access (e.g. an MCP for Unity server), read the live prefab: components on the root, `MAnimal` pivots/Height/Ground Layer, Animator avatar + controller, `MInputLink` Player Input, layers of every child. Otherwise ask the user for inspector screenshots.
2. **Edit through Unity APIs** (`PrefabUtility`, `SerializedObject`) or the inspector, never by hand-editing `.prefab`/`.controller` YAML. MAnimal States, Modes and processors use `[SerializeReference]`/nested lists that break silently.
3. **Ask before entering Play Mode or modifying scenes.**
4. Run the validator in [templates/ACCharacterSetupValidator.cs.txt](templates/ACCharacterSetupValidator.cs.txt) (copy into an `Editor` folder) on the new prefab before play-testing.

## Workflow A — Humanoid from a new model

1. **Import the model**: Rig ▸ Animation Type **Humanoid**, Avatar Definition *Create From This Model*, fix the avatar mapping (Configure) until no bone is red. Keep scale so the character is ~real size with transform scale 1 (Model ▸ Scale Factor / Convert Units).
2. **Drop the model in a scene** at the origin (it must have an `Animator` with that Avatar — importing as Humanoid gives it one).
3. **Right-click it ▸ Malbers Animations ▸ Create Human** (menu is enabled only for a scene GameObject). The window lists the prefabs of the `Create Human` GameObjectList asset (`Animal Controller/Human/Create Human Super Item.asset`):
   `Human Player (Super Item)`, `Human AI (Super Item)`, `Synty Player / AI (Super Item)`, `Synty Sidekick Player / AI (Super Item)`, `Mixamo Player (Super Item)`, `Mixamo IA (Super Item)`, `Rider Base (Super Item)`. Pick the one closest to your rig family (Mixamo/Synty variants carry rig-specific tuning). Press **Create [name]**.
   - What it does (`MenuCreateHuman.DoHuman`): resets the model's local transform, instantiates the base prefab, copies the model Animator's **Avatar** onto the base's Animator, parents the model under it, sets `MAnimal.RootBone` = the avatar root, renames the new root to the model's name and **deletes the model's own Animator**.
   - Console: `[<prefab>] Created!. Please save the new Created Character as a Prefab Variant on your project`.
4. **Save as a Prefab Variant**: drag the new root into your own folder ▸ *Prefab Variant*.
5. **Fix the body fit** (open the variant):
   - General ▸ **Pivots**: move the `Chest` pivot (humans ship with Chest + Water only) to chest height, press **C** (*Calculate Height and Animal Center*). Height must equal the pivot's Y above the feet.
   - General ▸ **Colliders**: size the main capsule. The shipped human uses Center Y 1.25, Height 1.25, Radius 0.35 — the capsule bottom sits **above** the feet on purpose so steps and slopes are handled by the pivot rays, not by the capsule.
   - Internal Colliders (optional ragdoll/hitbox colliders): right-click the field ▸ *Find Internal Colliders*, then remove anything that is not body.
6. **Attachments**: the base's attack triggers, holsters, equip points, IK goals, foot tracks use `HumanoidParent` (re-parents to a `HumanBodyBones` bone on `OnEnable`). On a new rig use its **Align** button / *Copy Local* context item to adjust `PosOffset`/`RotOffset`. Weapon/holster offsets live on the per-character Super Item offsets asset → `malbers-ac-super-item`.
7. **Tag it as a player** (the `Human Player` bases already carry it): a `Tags` component containing `Common/Scriptable Assets/Tags/Player.asset`.
8. **Scene**: add a Player Input (`GameObject ▸ Malbers Animations ▸ Add Player Input`) and a camera rig (`Common/Cinemachine/Cameras CM3.prefab`). Or run `Tools ▸ Malbers Animations ▸ Create Test Scene` (ground plane, Cameras CM3, Global Volume Post Effects, Player Input, Main UI) and drop your variant in.
9. **Validate** with the checklist below, then play-test (ask first).

Details of every shipped prefab and module: [reference/prefab-templates.md](reference/prefab-templates.md).

## Workflow B — Quadruped / creature from scratch

1. **Import**: Animation Type **Generic**, Avatar *Create From This Model*, **Root node** = the hip/root bone (needed for root motion). Clips: keep the root motion curves (do not bake XZ into pose for locomotion clips).
2. **Root object**: the root holds `MAnimal`, `Animator`, `Rigidbody`, `CapsuleCollider`; the model is a child. Adding `MAnimal` runs its `Reset()`: sets every child to layer **Animal (20)**, tag **Animal**, adds a Rigidbody (no gravity, freeze rotation, Continuous Dynamic, Interpolate) and an Animator if missing, sets the Animator to **Animate Physics**, `Animal Material` = `Flesh`, creates a `Default` Stance, a `Ground` Speed Set (Idle + Locomotion; Walk/Trot/Run, start 1, top 3) and pivots `Hip (0,0.7,-0.7)`, `Chest (0,0.7,0.7)`, `Water (0,1,0)`. **It adds no States.**
3. **Animator controller**: duplicate the closest shipped controller (Wolf: `Animal Controller/Wolf Lite/Animations/Wolf Lite Animal v2.controller` with layers `States | Modes | Additive | UpperBody`; minimal: `Animal Controller/Empty Controller/Empty Controller.controller`) and replace clips with yours. Keep parameter names, state **tags** (= StateID names) and every `ModeBehaviour`. Then MAnimal ▸ Advanced ▸ **Required Animator Parameters ▸ `*`** logs/creates missing ones. See [reference/animator-and-import.md](reference/animator-and-import.md).
4. **States**: States tab ▸ `+` creates new State assets (in the folder of the first state, or `Assets/` if the list is empty). Faster: **duplicate a demo's State asset folder** (`Animal Controller/Wolf Lite/States/` or a pack animal's) and drag the copies into the list's object fields. The `+` menu lists every `State` class in the project (any assembly). Order = priority; the **bottom row (Idle) is the start state** unless **Override Start State** names a State the animal has. No States ⇒ `The Animal must have at least one State added` on enable and nothing starts; an empty Stances list gets a `Default` Stance.
5. **Pivots**: `Hip` above the hips, `Chest` above the shoulders (both at their bone height, Z at the bone), `Water` where the body should float. Press **C**. Capsule usually along **Z** (Direction = Z-Axis) for quadrupeds; Wolf Lite ships Radius 0.27, Height 0.95, Direction Z, Height 0.7, Ground Layer `Default + Ground`.
6. **Ground Layer** (General ▸ Ground): every layer your floor uses (the new-component default is `Default` only). **Orient To Ground** on for quadrupeds, off for bipeds.
7. **Speeds tab**: add every State that moves to a Speed Set (Idle/Locomotion in `Ground`, Swim in `Swim`, Fly in `Fly`...). Tune `Vertical Speed` (Animator Vertical value per gear), `Position` (m/s added on top of root motion), `Rotation`, lerps. See the root-motion table below.
8. **Input, camera, tags** exactly as humans (step 8 of Workflow A); add `MInputLink` on the root (its `Reset()` links the scene's `PlayerInput`, keeps its Input Actions, finds the buttons, and adds the Player Input prefab if the scene has no `PlayerInput`).
9. **Modes** (attacks, actions): copy Mode entries from a similar demo animal; details in `malbers-ac-modes`.

## Workflow C — Prefab variant structure

```
Human Base (Super Item)            ← body: MAnimal, Animator (AC Human v6), RB, capsule, States, Modes,
 │                                    Stats, MDamageable, Aim, IKManager, SuperItemManager, attachments
 ├─ Human Player (Super Item)      ← + nested "Player Core" (Player / Player Head / Camera Target hooks),
 │   │                                MInputLink, LockOnTarget, Tags = [Player]
 │   ├─ Steve Player (Super Item)  ← + model  ├─ Steve AI (Super Item)   ├─ Steve Player Mobile (Super Item)
 │   ├─ Mixamo / Synty / Synty Sidekick Player (Super Item) ─ their AI variants
 └─ Human AI (Super Item)          ← + MAnimalAIControl, MAnimalBrain, no input
```
Your character: `Your Base` (variant of `Human Player (Super Item)` made by Create Human) → `Your AI` (variant of Your Base, converted with `malbers-ac-ai`). The legacy Weapon Manager tree (`Human Base.prefab` → `Human Player (Weapon Manager)` → `Steve Player` → `Steve Player (Fast Weapons)` → `Local Human Player.prefab`) follows the same pattern.

## Cheat sheet — required pieces

| Piece | Where | Shipped human value | Notes |
|---|---|---|---|
| `MAnimal` | root | — | Menu `Malbers/Animal Controller/Animal Controller` |
| `Animator` | root | Update Mode **Animate Physics**, Apply Root Motion on, Culling *Cull Update Transforms*, controller `Animal Controller/Super Item/AC Human v6.controller` | Avatar assigned by Create Human |
| `Rigidbody` | root | Mass 90, Interpolate None, Collision Continuous Dynamic | At runtime MAnimal forces `useGravity = false`, `FreezeRotation`, damping 0 |
| Main `CapsuleCollider` | root | Center (0,1.25,0), Height 1.25, Radius 0.35, `Flesh` material | Not a trigger |
| Layer | root + body | **Animal (20)** | Internal trigger nodes on **Ignore Raycast (2)** |
| Tag (Unity) | root | `Animal` | Set by `MAnimal.Reset()` |
| Malbers Tag | `Tags` component | `Player` (player variants) | How every system finds "the player" |
| Input | `MInputLink` on root (+ `PlayerInput` in scene) | `Malbers Inputs.inputactions`, map `Gameplay` | Row names = State/Mode `Input` names |
| Camera | `Cameras CM3.prefab` in scene | Follows `Camera Target` hook set by `CM Main Target` in Player Core | Main Camera hook `Camera Main` feeds `MAnimal` ▸ Advanced ▸ Main Camera |
| Ground Layer | General ▸ Ground | `Default` | Add your terrain/ground layers |

Full field list, layers/tags table and physics notes: [reference/components-layers.md](reference/components-layers.md).

## Root motion vs in-place animations

| Your clips | Settings |
|---|---|
| Root motion (AC default) | General ▸ Movement **Global Root Motion** on; Speed Set `Root Motion Pos`/`Root Motion Rot` = 1; `MSpeed.Position` = 0 or small extra |
| In place | Speed Set `Root Motion Pos` = 0 (and `Root Motion Rot` = 0 if turns are in place); give each `MSpeed` a `Position` (m/s) and `Rotation`; match `Vertical Speed` to the blend-tree thresholds so feet do not slide |
| Mixed | Leave root motion on; set `Position` only on the gears whose clips are in place |

`ScaleFactor` = `transform.localScale.y`; Height, pivot rays and speeds scale with it. Scale the **root uniformly**; a parent with non-(1,1,1) scale makes MAnimal log `The Character is parented to an Object with an Uneven Scale. Unparenting` and unparent itself.

## Rules the code enforces

- `MAnimal.Awake` warns if the Rigidbody or Main Collider is not on the MAnimal's GameObject, if the Animator has no Avatar (`There's no Avatar on the Animator`), and if the controller has no `ModeBehaviour` while Modes exist (`Please check your Animator Controller. There's no Mode Behaviors Attached to it. Re-import the Animator again`). These `MDebug` warnings print in the Editor only.
- Animator not in Animate Physics + Rigidbody interpolation ≠ None ⇒ MAnimal sets interpolation to None and logs `[<name>] Rigidbody Interpolation was set to [None]. Interpolation causes jitter when the Animator Update Mode is [Normal] (transform-driven movement)`.
- `RootBone` empty at runtime: humanoids use `Hips.parent`, generic rigs `Animator.avatarRoot`; if both fail: `Make sure the Root Bone is Set on the Advanced Tab -> Misc -> RootBone...`. The `Rotator` child (free-movement pitch/bank) re-parents the RootBone under itself at runtime.
- `height` left at 1 is recalculated from the pivots at startup (`CalculateCenter(true)`); only `Hip`/`Chest` pivots (case-insensitive names) are ground pivots; `Water` is read by Swim.
- A collider of the character hit by the pivot rays logs `The Internal Collider [<name>] is on the Ground Layer Mask. Please change the Layer of the gameobject` (Editor only, once per collider). The MAnimal inspector shows it before Play as a yellow row, `⚠ Collider [<name>] is on the same layer as the [Ground Layer]` (every child collider, triggers included). More inspector and start-up warnings → [reference/components-layers.md](reference/components-layers.md).
- `Internal Colliders` are **not collected at runtime** — fill them in the editor. Main and internal colliders without a material get `Animal Material`.
- `MInputLink` needs an enabled `PlayerInput` in its hierarchy, via the `Player Input` hook, or from a child link; otherwise it disables itself (`Player Input not found. MInputLink component disabled...`). It forces `PlayerInput.notificationBehavior = Invoke C# Events`. Unity 6: only **one** `PlayerInput` per single-player scene.
- Every `MInputLink` row has **Block Over UI** (on by default): a Mouse / Touch / Pen press that starts over interactable UI is swallowed; keyboard and gamepad never are.
- `ThirdPersonFollowTarget` ▸ **Match Target Animator** (on by default) sets the Cinemachine Brain Update Method from the followed Animator (Animate Physics → Fixed Update, else Late Update).
- There is no `isPlayer` flag or static main animal: players are found by the **Player** Malbers Tag (Respawners, brains, check points). Older projects: `Tools ▸ Malbers Animations ▸ Tools ▸ Add Player Tag to Players (Open Scenes / Selected)`.
- State assets are cloned per character at runtime (`Clone States` on), so sharing demo State assets between characters is safe; edit a **duplicate** if you want different values.
- `HumanoidParent` needs an Avatar (`Avatar is missing in the animator. [<name>]`, then disables itself).
- `MInputLink.SetInput(name, value)` sets a value **without** firing events; to simulate a button in tests invoke the row's `OnInputChanged` (rows are in the public `m_MapButtons[i].buttons`).

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Create Human is greyed out | A prefab asset (Project window) is selected | Select the model **in the scene** |
| T-pose / not animating after Create Human | Model imported as Generic, or its Animator had no Avatar | Re-import Humanoid, redo Create Human |
| Floats above / sinks into ground | Height or pivot wrong; Ground Layer missing the floor | Move pivots, press **C**; add the layer |
| Jitters up and down on stairs | Capsule bottom touches the steps | Raise capsule Center / shorten Height; tag steps `Stair` (Debris Tag) |
| Character falls through the floor | Floor not in Ground Layer and capsule too high | Add the layer |
| Walks in place | Root-motion clips baked into pose, or `Root Motion Pos` 0 with no `Position` | Fix import or speeds |
| Slides without moving legs | `Position` too high vs animation | Lower `Position`, rely on root motion |
| Nothing responds to keys | No `PlayerInput` in scene / wrong action map / input row names differ | `Add Player Input`; `Connect Maps` = `Gameplay`; **Find Buttons** |
| Two characters move together | Two players in scene sharing one Player Input | One PlayerInput per player (`Local Human Player.prefab` pattern) |
| Click / tap ignored while the pointer is over a button or panel | Row **Block Over UI** is on | Intended; turn it off in that row's `[<name> Properties]` foldout if needed |
| Device re-pairs or Join/Leave fires when a character is enabled | `MInputLink` restarts the `PlayerInput` on enable | Turn off **Reset Player Input On Enable** on characters handed a running `PlayerInput` (Swap Character, local multiplayer) |
| Everything is pink | Package materials are authored for URP; project uses the Built-in pipeline | `Tools ▸ Malbers Animations ▸ Fix Materials for Built-in Render Pipeline` |
| Frame rate collapses with dozens of animals | Triggers riding the main Rigidbody; project physics settings | `Tools ▸ Malbers Animations ▸ Performance Optimizer` → [reference/performance-optimizer.md](reference/performance-optimizer.md) |
| Camera does not follow | No `CM Main Target` (Camera Target hook) on the character | Keep the nested `Player Core`, or add a `TransformHook` to the `Camera Target` asset |
| AI moves the player's camera/UI | AI variant still has Player Core / player MEvents | Convert with `malbers-ac-ai` |
| Clips play nothing after re-importing an FBX | Clip local IDs renumbered; controller motions now null | [reference/animator-and-import.md](reference/animator-and-import.md#fbx-re-import-pitfall) |
| `Unsupported type <X>` / `missing entry for Refid` / `Could not update a managed instance value` on prefab edits | Stale prefab overrides | [reference/prefab-troubleshooting.md](reference/prefab-troubleshooting.md) |

## Validation checklist

1. Root: `MAnimal`, `Animator` (Avatar set, controller set, Animate Physics), `Rigidbody` (not kinematic), non-trigger `CapsuleCollider` — all on the same GameObject.
2. Root layer Animal; trigger children Ignore Raycast; no collider of the character on a Ground layer (no `⚠` rows at the top of the MAnimal inspector); Ground Layer contains your floor.
3. ≥1 State (Idle at the bottom), ≥1 Stance, Idle/Locomotion listed in a Speed Set.
4. Advanced ▸ Required Animator Parameters ▸ `*` logs only `already has` lines.
5. Pivots at the right height, gizmo rays touch the floor (Debug tab ▸ ` Pivots`, ` Gizmos`).
6. Player: `Tags` has `Player`; `MInputLink` Input Actions = `Malbers Inputs`, Connect Maps = `Gameplay`; scene has exactly one Player Input; camera rig present.
7. AI variant: no `MInputLink`, no Player Core, no global MEvent calls (`malbers-ac-ai`).
8. Play (after asking): Debug tab ▸ ` States` — expect `Idle` active, walking switches to `Locomotion`; no warnings from the list above (**Freeze** on that tab holds the pose for inspection).

## Reference files

- [reference/prefab-templates.md](reference/prefab-templates.md) — every shipped human/animal prefab, core modules, demo scenes, test-scene menus
- [reference/components-layers.md](reference/components-layers.md) — component settings, MAnimal setup fields by tab, layers & tags, cameras, input, mobile, SwapCharacter, ScaleBonesFix
- [reference/animator-and-import.md](reference/animator-and-import.md) — controller duplication, parameter tools, Animator Tools window, import settings, FBX re-import pitfall, controller cleanup
- [reference/prefab-troubleshooting.md](reference/prefab-troubleshooting.md) — prefab override errors and the cleaner menus
- [reference/performance-optimizer.md](reference/performance-optimizer.md) — Performance Optimizer window: project settings and per-animal fixes
- [templates/ACCharacterSetupValidator.cs.txt](templates/ACCharacterSetupValidator.cs.txt) — editor menu that checks a selected character against this checklist
- [templates/AnimatorNullMotionAuditor.cs.txt](templates/AnimatorNullMotionAuditor.cs.txt) — editor menu that lists Animator states / blend-tree slots whose motion is missing
