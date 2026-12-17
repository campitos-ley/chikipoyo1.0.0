# Performance Optimizer (many animals in one scene)

Window: **Tools ▸ Malbers Animations ▸ Performance Optimizer** (title `Animal Performance`). Source: `Assets/Malbers Animations/Common/Scripts/Editor/Menu/AnimalPerformanceWindow.cs` (`AnimalPerformance` static class + `AnimalPerformanceWindow`). Use it when a herd, a crowd or a wave of enemies drops the frame rate; a single player character does not need it. Console logs are tagged `[Animal Performance]`.

It has two sections. Every row has a status icon (pass / warning).

## 1. Project Settings

Each row has **Fix** and **Revert** (Revert restores the value the Fix replaced, or Unity's default).

| Row | Recommended | Why |
|---|---|---|
| Auto Sync Transforms | Off | Physics ▸ Auto Sync Transforms. When on, every raycast first syncs every moved Transform into physics |
| Reuse Collision Callbacks | On | Physics ▸ Reuse Collision Callbacks. No `Collision` allocation per callback (scripts must not keep the object after the callback) |
| Maximum Allowed Timestep | ≤ 0.1 | Time ▸ Maximum Allowed Timestep. Limits how many physics steps a slow frame may run (Unity default 0.333) |
| Step Trigger Layer [BodyPart] | `Ground` (shows `Shared` when not isolated, `Missing` when the project has no `BodyPart` layer) | Layer Collision Matrix row of `BodyPart`: it should collide only with `Default`, `Ground`, `Terrain`, so feet stop overlapping the large search / lock-on triggers of nearby animals |
| OnTriggerStay Events (optional) | Off | Physics ▸ Generate OnTriggerStay Events. Faster, but scripts using `OnTriggerStay` stop receiving it |
| MALBERS_DEBUG Define (optional) | Off | Removes the Malbers debug drawing from the Editor (no cost in builds). Changing it recompiles |

**Apply Recommended** sets the first four rows (`Project settings: Auto Sync Transforms [Off], Reuse Collision Callbacks [On], Maximum Allowed Timestep [...], Step Trigger layer collides only with the ground layers`). The two optional rows are never part of it.

## 2. Animals

1. Pick the scope: **Selection** (prefab assets and folders selected in the Project window are fixed at the source; animals selected in the open scene are fixed in place, with Undo) or **Project Prefabs** (every prefab under `Assets/` with an `MAnimal`; bases are fixed before their variants).
2. Tick the fixes to apply (table below).
3. **Scan**. Each animal row shows a summary such as `Bone Triggers 4 · Step Triggers 2 · Proxy Sensors 1`, or `Optimized`. **Only Issues** hides the clean ones.
4. **Fix** on a row or **Fix All (N)**. Fixes are disabled in Play Mode. Prefab assets are saved directly after a confirmation dialog and **cannot be undone** — back up or commit first.

| Toggle | What it changes on the animal | Notes |
|---|---|---|
| Bone Triggers → Kinematic Bodies | Adds a kinematic `Rigidbody` (no gravity, no interpolation, Discrete) to every GameObject that holds **only trigger** colliders and follows an animated bone (also through `ReParent` or a `StepTrigger` parent) | Solid bone colliders stay on the main Rigidbody on purpose: as separate bodies they would push the animal's own capsule and launch it |
| Step Triggers → Own Layer | Moves `StepTrigger` colliders that touch the animal's own layer (or miss one of its Ground layers) to another layer | **Auto Layer** picks, per animal, a layer that hits all its Ground layers but not its own layer (`BodyPart` when possible). If none exists: `No layer avoids the Animal layer while hitting its Ground layers. Set the Step Trigger Layer manually.` |
| Debug Gizmos → Off | Turns off the MAnimal Debug tab ` Gizmos` toggle | |
| Animator → Cull Update Transforms | Animator Culling Mode `Always Animate` → `Cull Update Transforms` | Off-screen animals keep root motion, skip bone writes and IK |
| Skinned Mesh → No Offscreen Update | `Update When Offscreen` off on the animal's skinned meshes | |
| Proxy Triggers → Kinematic Bodies | Kinematic `Rigidbody` on `TriggerProxy` trigger objects that hang from the main Rigidbody (interaction areas, sensors left on Physics Trigger) | Attack triggers are skipped |
| Proxy Sensors → Interval Query | `TriggerProxy` ▸ **Detection** `Physics Trigger` → `Interval Query` on large sensors (world radius ≥ 3 m: enemy search, lock-on) | The collider is turned off and the area is polled every **Query Interval** (0.2 s default); Enter/Exit can arrive one interval late. Skipped for attack triggers, anything under a `SuperItem`, shapes other than Sphere / Box / Capsule, and GameObjects where another script uses `OnTriggerEnter/Stay/Exit` |
| Animator → Normal Update (optional, off by default) | Animator Update Mode `Animate Physics` → `Normal` | Runs the Animator and the animal logic once per frame instead of once per physics step. It changes how the animal moves (transform-driven; MAnimal then forces Rigidbody interpolation to None) — test before applying to a whole project |

## Rules and gotchas

- Fixes on a prefab asset run on every `MAnimal` inside it; nested animals (a rider on a mount) are analysed separately, each with its own colliders.
- `Could not save [<path>] (missing scripts?). Nothing changed on it.` — the prefab contains a missing script; remove it first (`prefab-troubleshooting.md`).
- With **Fix All**, prefabs are processed so that variant bases and nested prefabs come before the prefabs that use them: each fix lands at its source first.
- A GameObject that also holds a solid collider (its own or on a child without a body) never gets a body, even if it has triggers.
- If your own scripts need a project setting back (for example `OnTriggerStay`), use that row's **Revert**.
- The static API can be called from your own editor code: `AnimalPerformance.ScanSelection()`, `ScanProject()`, `ScanAsset(path)`, `Analyze(MAnimal)`, `Fix(reports, options)`, `FixAsset(path, options)`, `FixInScene(animal, options)`, `ApplyRecommendedSettings()`.
