# Malbers Animations Editor Menus

Only the menus useful to a project using Animal Controller are listed. Items under `Tools ▸ Malbers Animations ▸ Tools ▸` that scan/clean or migrate data **modify scenes/prefabs** — ask the user before running them.

## Tools ▸ Malbers Animations

| Menu | What it does |
|---|---|
| `Create Test Scene (Steve)` | Adds to the open scene a ground plane, camera rig, volume, UI and the `Steve Player` prefab (no separate Player Input object is added) |
| `Create Test Scene (Wolf)` | Same with `Wolf Lite`, plus a Player Input object |
| `Create Test Scene` | Ground, camera, volume, Player Input and UI with no character (drop your own) |
| `Create ▸ Custom State` | Creates a new State script from the template plus its `StateID` (see `creating-animal-states`) |
| `Animator Tools` | "AC Animator Tools" window for building/editing AC Animator controllers (states, transitions) |
| `Animator ▸ Copy All Behaviors` / `Paste Behaviors` / `Paste Behaviors New-Only` / `Paste Behaviors Override` | Copy StateMachineBehaviours between Animator states (also on the Animator state context menu) |
| `Show All IDs` | Window listing every ID asset (States, Modes, Stances, Actions...) and its int — use it to find free numbers |
| `Editor ▸ Convert To AI Character` | Converts the selected player prefab(s)/scene object(s) into an AI character (see `malbers-ac-ai`) |
| `Editor ▸ Albedo Exporter` / `Editor ▸ FBX Clip Overrider` | Asset utilities (also under `Assets ▸ Malbers Animations`) |
| `Editor ▸ Zone to Zone2 Migrator` | Window (`Folder`, `Scan (Dry Run)`, `Migrate`, `Scan Selected`, `Migrate Selected`) that converts legacy `Zone` components into `Zone2`. **Modifies scenes/prefabs** — run the dry run first |
| `Editor ▸ Coat Flow Map Baker` | Bakes the hair flow map used by the Coat Sheen of the fur shaders |
| `Performance Optimizer` | "Animal Performance" window. `Project Settings` rows with `Fix` / `Revert` / `Apply Recommended`; then scan `Selection` or `Project Prefabs` (`Scan`, `Only Issues`, `Fix`, `Fix All`) for per-character costs: bone trigger colliders, Debug Gizmos, Animator culling, offscreen skinning, Trigger Proxy detection. **Modifies prefabs/settings** |
| `Debug Gizmos [On]` / `Debug Gizmos [Off]` | Adds/removes the `MALBERS_DEBUG` scripting define for the current build target |
| `Fix Materials for Built-in Render Pipeline` | Only for projects with **no** Scriptable Render Pipeline: switches the URP materials under `Assets/Malbers Animations` to their Built-in shaders and validates the Shader Graph ones (fixes pink materials on Built-in). With URP/HDRP active it only shows a dialog |
| `Migrate Projectiles To Movements` | Migration helper for projectile assets/prefabs from older versions |
| `Integrations` / `What's New` / `Check for Updates` | Opens the online docs pages / the update checker |

Integrations add their own entries when imported (e.g. `Inventory V3 ▸ ...`). There are no shader-package import items in this menu.

## Tools ▸ Malbers Animations ▸ Tools (maintenance / migration)

| Menu | What it does |
|---|---|
| `Add Player Tag to Players (Open Scenes)` | Adds the Malbers `Player` Tag to characters driven by an enabled input source with no active AI Brain in the open scenes |
| `Add Player Tag to Players (Selected)` | Adds the `Player` Tag to the selected characters (trusts the selection) |
| `Convert Obsolete Look Decisions to Malbers Tag [Player]` | Updates AI Look decisions that used the removed "main player" option |
| `Animator States Unhide Fix` | Un-hides Animator states/sub-state machines hidden in the controller asset |
| `Remove All MonoBehaviours from Selected` | Strips every MonoBehaviour from the selection (destructive) |
| `Missing Managed References ▸ Scan Open Scene(s)` / `Scan Selection` / `Scan Project (Prefabs + Assets)` / `Clean Open Scene(s)` / `Clean Selection` | Finds/removes `[SerializeReference]` entries whose class no longer exists |
| `Stale Prefab Overrides ▸ Scan Open Scene(s)` / `Scan Selection` / `Scan Project (Scenes + Prefabs)` / `Clean Open Scene(s)` / `Clean Selection` / `Clean Project (Scenes + Prefabs)` | Fixes `Unsupported type <X>` spam caused by leftover whole-field prefab overrides |

## GameObject ▸ Malbers Animations (Hierarchy right-click)

| Menu | What it does |
|---|---|
| `Create Human` | Window that builds a human character from the base prefabs and your model |
| `Add Player Input` | Adds the Unity `PlayerInput` object required by `MInputLink` |
| `Create New Zone` | Adds a "New Zone" object with a trigger `BoxCollider`, a `Zone2` and a `GizmoVisualizer` |
| `Migrate Zones to Zone2` | Converts the legacy `Zone` components on the selected scene (or Prefab Mode) objects and their children into `Zone2`; enabled only when the selection has one |
| `Create Trigger Proxy` | Adds a `TriggerProxy` |
| `Create WayPoint` / `Create WanderArea` | AI navigation helpers (`malbers-ac-ai`) |
| `Convert To AI Character` | Same as the Tools entry, in place with Undo |

`GameObject ▸ -Incremental Name Suffix-` renames the selected objects with incremental suffixes.

## Assets ▸ Malbers Animations (Project right-click)

| Menu | What it does |
|---|---|
| `Add Mode Animations` | Window that adds Mode animation states, transitions and abilities to an AC Animator controller |
| `Copy Animator Layer` / `Paste Animator Layer` | Copy a whole layer between Animator controllers |
| `Export Albedo PNG` | Texture utility |
| `FBX Clip Overrider` | Clip utility for FBX files |

## Assets ▸ Create ▸ Malbers Animations

`ID ▸ State`, `ID ▸ Mode`, `ID ▸ Stance`, `ID ▸ Action`, `ID ▸ Stat`, `ID ▸ Element`, `ID ▸ Surface`, `ID ▸ Holster`, `ID ▸ Super Item ID`, `ID ▸ Projectile`, `ID ▸ Weapon`, `Tag`, `Modifier ▸ Speeds ▸ New Speed Modifier` and many more (Scriptable Variables, MEvents, Reactions...; see `malbers-ac-events-scriptables`).

## Component context menus worth knowing

| Where | Item |
|---|---|
| MAnimal component | `Create Default Stance`, `Create Event Listeners`, `Events/Damage Event`, `Set Pivots` |
| MAnimal `Main Collider` field | `Find Main Collider` |
| MAnimal `Internal Colliders` field | `Find Internal Colliders` (then remove anything that is not part of the body) |
| MAnimal `Camera Input` field | `--Debug AdditivePos--` |
| `MInputLink` component | `Auto Connect All` (wires the Sprint, SpeedUp, SpeedDown, Strafe, Interact, LockOn and LockNextTarget rows), one `Connect/'<row>' -> ...` item per row (the Pause row is only here: `Connect/'Pause' -> Pause Event.Invoke`), `Update Action Maps Values`, `Set Device Sprint Events` |
| ID asset | `Get ID <Hash>`, `Set Name`; its inspector also has `Set Name` (display name = file name) and `Find ID` (next free value) buttons |
| Any `int` / `IntReference` field | `Find Mode Ability Index` — pick an MAnimal, a Mode and an Ability, and the Ability Index is written into the field |
| Legacy `Zone` component | `Migrate to Zone2`, `Connect to Align`, `Add On Focused Prefab` |
| `Zone2` component | `Connect to Align`, `Add On Focused Prefab` |
| Animator state (Animator window) | `Copy All Behaviors`, `Paste Behaviors`, `Paste Behaviors New-Only`, `Paste Behaviors Override` |
| A `StateMachineBehaviour` on an Animator state | `Copy Behavior` (only that one) plus the four items above |
