# Shipped character templates, modules and scenes

All paths are relative to `Assets/Malbers Animations/`. Inspect the live prefab before relying on a value; demo prefabs change between versions.

## Human prefab families

### Super Item family (current, recommended)

| Prefab (`Animal Controller/Human/`) | Variant of | Adds |
|---|---|---|
| `Human Base (Super Item).prefab` | — (root prefab, **no mesh**) | `MAnimal`, `Animator` (`Animal Controller/Super Item/AC Human v6.controller`, no Avatar), `Rigidbody`, main `CapsuleCollider`, `Aim`, `Stats`, `MDamageable`, `IKManager`, `SuperItemManager`, `PouchManager`, `ComboManager`, `EffectManager`, `StepsManager`, `MInteractor`, `MPickUp`, `ModeAligner2`, `MPathConstraint`, `Tags`, `AITarget`, `ComponentSelector`, attack triggers, holsters/equip points, IK goals, foot tracks, sounds, effects — most attachments carry `HumanoidParent` |
| `Human Player (Super Item).prefab` | Human Base (Super Item) | nested `Core Modules/Player Core.prefab`, `MInputLink`, `LockOnTarget`, `Tags` = `[Player]` (plus a few player-only listeners: `MConditions2`, `BoolVarListener`, `MReactions2`) |
| `Human AI (Super Item).prefab` | Human Base (Super Item) | `MAnimalAIControl`, `MAnimalBrain`, `HumanoidParent` Eyes — no input |
| `Steve Player (Super Item).prefab` | Human Player (Super Item) | the Steve model (`Human/Model/Steve_Appareance.fbx` + cloth), `ActiveMeshes` |
| `Steve AI (Super Item).prefab` | Steve Player (Super Item) | AI stack + brain |
| `Steve Player Mobile (Super Item).prefab` | Steve Player (Super Item) | no `MInputLink`; driven by mobile UI MEvents (see Mobile in components-layers.md) |
| `Mixamo Player (Super Item).prefab` / `Mixamo IA (Super Item).prefab` | Human Player (SI) / Mixamo Player | Mixamo-rig tuning (e.g. `Aim` overrides); no model inside |
| `Synty Player (Super Item).prefab` / `Synty AI (Super Item).prefab` | Human Player (SI) / Synty Player | Synty Polygon tuning; no model inside |
| `Synty Sidekick Player (Super Item).prefab` / `Synty Sidekick AI (Super Item).prefab` | Human Player (SI) / Sidekick Player | Synty Sidekick tuning; no model inside |
| `Horse AnimSet Pro/4 - Prefabs/Rider/Rider Base (Super Item).prefab` | — | Rider-ready human (see `malbers-ac-riding`) |

### Weapon Manager family (legacy)

`Human Base.prefab` (controller `Common/Human Anims/AC Human v5.controller`) → `Human Player (Weapon Manager).prefab` (contains its own Unity `PlayerInput`) → `Steve Player.prefab` → `Steve Player (Fast Weapons)`, `Steve Player (External Weapons)`, `Steve Player Mobile`. `Human Base` → `Human AI (Weapon Manager)` → `Steve AI` → `Steve AI Enemy`. `Old Prefabs/` holds obsolete versions — do not build on them.

### `Local Human Player.prefab` (package root)

A root prefab for local split-screen: a Unity `PlayerInput` (actions `Malbers Inputs`, default map `Gameplay`, its own camera) with **child** instances of `Steve Player (Fast Weapons)`, `Cameras CM3` and `Main UI`. `MInputLink` finds the `PlayerInput` in its parents, so each player bundle owns its input, camera and UI. Pair it with Unity's `PlayerInputManager` (and optionally `MInputPlayerManager`, `Common/Input System/Scripts/MInputPlayerManager.cs`: spawn points, `OnPlayerJoined`/`OnPlayerLeft`). Per-player UI filtering of MEvents → `malbers-ac-events-scriptables`.

## Core modules (`Animal Controller/Human/Core Modules/`)

| Module | Contents | Belongs on |
|---|---|---|
| `Player Core.prefab` | `Trasform Hooks` (TransformHook → `Common/Scriptable Assets/Hooks/Player.asset` and `Player Head.asset`), nested `Common/Cinemachine/Set Camera States/CM Main Target.prefab` (TransformHook → `Camera Target` hook the Cinemachine cameras follow), `State UI Objects` | Player variants only |
| `AI Core.prefab` | `AI Control and Brain` (`MAnimalAIControl`, `MAnimalBrain`), `Eyes` (`HumanoidParent`), `Point Click` (`PointClick`) | AI variants (see `malbers-ac-ai`) |

## The Create Human window

- Menu: **GameObject ▸ Malbers Animations ▸ Create Human** (Hierarchy right-click; enabled only when the active selection is a scene object). Source: `Common/Scripts/Editor/Animal/Menu Create/MenuCreateHuman.cs`.
- Options come from the `GameObjectList` asset `Animal Controller/Human/Create Human Super Item.asset` (found by GUID, falling back to the first GameObjectList matching `Create Human`). Edit that list (or assign your own in the window's **Prefab List** field) to offer your own bases. `Create Human Weapon Manager.asset` lists the legacy bases.
- Multiple selected models → one character per model.
- Result must be saved as a Prefab Variant; the window does **not** create assets.

## Animal templates

| Prefab | Rig / controller | Use as template for |
|---|---|---|
| `Animal Controller/Wolf Lite/Wolf Lite.prefab` | Generic, `Wolf Lite/Animations/Wolf Lite Animal v2.controller`; own `PlayerInput`, `MInputLink`, also AI + brain components | Any quadruped player |
| `Wolf Lite AI.prefab`, `Wolf Lite AI Enemy.prefab`, `Wolf  (Pet).prefab`, `Wolf Lite Mobile.prefab`, `Wolf Lite Jump Basic.prefab`, `Wolf Lite (Legacy Input).prefab`, `Wolf Lite Ragdoll.prefab` | Variants/copies of Wolf Lite | AI, pet, mobile, legacy input, ragdoll setups |
| `Animal Controller/Empty Controller/Empty Controller.prefab` | 1-layer `Empty Controller.controller`, state assets `Empty Idle/Locomotion/Jump/Fall/Fly/Swim/LedgeGrab/Death.asset` | Understanding the minimum; capsule-only prototypes |
| `Animals Packs/**/3 - Prefabs*/<Animal> Player.prefab` (+ `AI` variants), Dragons, Horse AnimSet Pro, Monsters | Per-pack controllers | Same species family |

State asset folders to duplicate: `Animal Controller/Human/States/` (Human Idle, Locomotion, Fall, Jump v2, Slide, WallRun, WallRunVertical, Glide Glider / Umbrella / Wings, Fly, Swim, Underwater, Free Climb v2, LedgeGrab, Ladder, Death, Death Ragdoll), `Animal Controller/Wolf Lite/States/`.

There is no shipped wizard that builds a non-human character or its Animator controller from a model: copy a template above and use the Animator tools in `animator-and-import.md`.

## Scene helpers

| Menu | Creates |
|---|---|
| `Tools ▸ Malbers Animations ▸ Create Test Scene (Steve)` | Removes `Main Camera`, ground plane (`Ground 20.mat`), `Steve Player.prefab`, `Cameras CM3`, `Global Volume Post Effects`, `Main UI` (no extra Player Input: that Steve carries one) |
| `Tools ▸ Malbers Animations ▸ Create Test Scene (Wolf)` | Same with `Wolf Lite.prefab` + `Player Input` |
| `Tools ▸ Malbers Animations ▸ Create Test Scene` | Same without a character + `Player Input` |
| `GameObject ▸ Malbers Animations ▸ Add Player Input` | `Common/Prefabs/Game Logic/Player Input.prefab` (`PlayerInput` with `Malbers Inputs`, map `Gameplay`, TransformHook → `Hooks/Player Input.asset`) |
| `Tools ▸ Malbers Animations ▸ Debug Gizmos [On]/[Off]` | Adds/removes the `MALBERS_DEBUG` define |
| `Tools ▸ Malbers Animations ▸ Performance Optimizer` | Window that checks project Physics/Time settings and scans animals for costly setups → `performance-optimizer.md` |
| `Tools ▸ Malbers Animations ▸ Fix Materials for Built-in Render Pipeline` | Only for projects on the Built-in pipeline (it refuses to run under a Scriptable Render Pipeline): switches every material under `Assets/Malbers Animations` from URP shaders to Built-in equivalents (`Lit` → `Standard`, `Unlit` → `Unlit/Texture`, `Particles/Unlit` → `Particles/Standard Unlit`, `Terrain/Lit` → `Nature/Terrain/Standard`) and re-validates Shader Graph materials for the Built-in target. Log: `[Malbers] Built-in material fix: N URP materials switched..., M Shader Graph materials validated...` |
| `Tools ▸ Malbers Animations ▸ Editor ▸ Convert To AI Character` (prefab assets or scene objects) / Hierarchy right-click ▸ `Malbers Animations ▸ Convert To AI Character` (scene object, with Undo) | Turns a player character into an AI → `malbers-ac-ai` |
| `Tools ▸ Malbers Animations ▸ Check for Updates` | Compares the installed AC version with the latest published one |

## Demo scenes worth copying from (`Animal Controller/1 - Demos/-- 01 Main Demos --/`)

`1 - PlayGround Human (1 - Holsters) (SUPER ITEM)`, `1 - PlayGround Human (3 - Assasin Creed) (SUPER ITEM)`, `1 - PlayGround Wolf Lite`, `1 - PlayGround Empty Controller`, `2 - Mobile Human`, `2 - Mobile` (wolf), `4 - Top Down`, `4 - Point Click`, `5 - 2.5 Platformer`, `7 - TimeLine`, `9 - Replace States At Runtime`, `10 - Swap Characters`, `12 - Ragdoll Death`, `16 - Ground Aligner Playable`. AI demos: `-- 02 AI Demos (Super Item) --`.
