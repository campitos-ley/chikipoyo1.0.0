---
name: malbers-ac-riding
description: Use when making a character ride an animal with the Malbers Riding System (Horse AnimSet Pro / Animal Controller) — MRider, Mount, MountTriggers, RiderFPC, the "Mounted" Animator layer (Mount v2), MountSide IDs, Mount/Dismount/CallMount inputs on MInputLink (shared Interact action, Mount Inputs pairs), calling the horse (Call Mount, Stored Mount), rider feet IK, reins, Straight Spine, making any AC animal or dragon rideable, AI mounts (Set AI on Mount/Dismount, MAnimalAIControl), riding combat with SuperItemManager (rein hands, Riding Action Sets, C2_Rider "Rider is Riding"), driving a mounted horse from code (MInputLink.MoveAxis), wagons (WagonController, PullingHorses, wagon sounds). Also for symptoms: "Mount input does nothing", "rider floats / T-pose on the horse", "Dismount never works after first ride", "rider pushes the horse", "horse does not move when mounted", "Call Mount does nothing", "has no [Mounted] layer".
---

# Malbers Riding System (MRider + Mount)

## Overview

Riding is two components talking to each other; neither is an Animal Controller State.

| Side | Component (namespace `MalbersAnimations.HAP`) | Add Component menu | Lives on |
|---|---|---|---|
| Rider | `MRider` (or `RiderFPC` for first person) | `Malbers/Riding/Rider`, `Malbers/Riding/Rider FPS` | Rider root, with its `Animator`, `Rigidbody`, main `CapsuleCollider` |
| Animal | `Mount` | `Malbers/Riding/Mount` | Animal root, next to `MAnimal` |
| Animal | `MountTriggers` (one per side) | `Malbers/Riding/Mount Trigger` | Child trigger colliders of the Mount |
| Wagon | `WagonController`, `PullingHorses` | `Malbers/Riding/Wagon Controller`, `Malbers/Riding/Pulling Horses` | Wagon body / pulling horse(s) |

Mental model:

1. The rider walks into a **MountTriggers** collider → `MRider.CanMount` turns true.
2. **Mount input** → `MRider.MountAnimal()` sets the Animator parameters `Mount = true` (bool) and `MountSide = <trigger MountID>` (int). The rider's **`Mounted` Animator layer** plays the mount clip for that side.
3. `MountBehavior` (a StateMachineBehaviour on the mount clips) calls `Start_Mounting()` on enter and `End_Mounting()` on exit. `DismountBehavior` does the same for `Start_Dismounting()` / `End_Dismounting()`.
4. While riding, the rider's own `MAnimal` is put to **Sleep**, its Rigidbody is frozen and it is parented to `Mount.MountPoint`. The **Mount's** `MAnimal` receives the player's input, and every Animator parameter the Mount writes (State, Vertical, Horizontal, Grounded, Stance...) is **forwarded to the rider's Animator**, so the rider animations follow the animal.

The scripts ship in `Assets/Malbers Animations/Common/Scripts/Riding System/` (`Rider/`, `Mount/`, `Carriage/`). The rider animations, the `Mount v2` layer controller, the demo prefabs and scenes ship with **Horse AnimSet Pro** (`Assets/Malbers Animations/Horse AnimSet Pro/`). Rideable prefabs of other packs sit in folders named `4 - Rideable (Requires HAP)`.

Official docs: `https://malbersanimations.gitbook.io/animal-controller/riding/mrider` (the `MRider` HelpURL).

## When to Use / When NOT

Use for: setting up a rider or a mount, mount/dismount/call problems, rider animation sync, rider IK/reins/straight spine, riding combat hand-off, AI mounts, wagons, mounting dragons/flying mounts.

Not this skill:
- The animal's own States/Speeds/Animator → `malbers-ac-core`, `malbers-ac-character-setup`.
- Weapons, Item Actions, holsters in depth → `malbers-ac-super-item` (this skill only covers the riding hand-off).
- AI brains, NavMesh, targets → `malbers-ac-ai`.
- Aim/IK sets in depth → `malbers-ac-ik-aim`.
- MEvents, Reactions2, Conditions2 → `malbers-ac-events-scriptables`.

If you have live Editor access (e.g. an MCP for Unity server), inspect the actual prefab/scene values before changing anything. Edit prefabs through `SerializedObject` / `PrefabUtility`, never by hand-editing YAML.

## Workflow A — New rider from a shipped prefab (fastest)

1. Pick a base in `Horse AnimSet Pro/4 - Prefabs/Rider/`:
   - `Rider Base (Super Item).prefab` — Super Item rider (variant of `Animal Controller/Human/Human Player (Super Item).prefab`). Used by `1 - HAP Riding Only` and `2 - HAP TopDown`.
   - `Cowboy (Super Item).prefab` — the same with the cowboy model and weapons (Riding Combat 1/3, AI Sample, AI Pegasus Travel).
   - `Rider Base Mobile (Super Item).prefab` — mobile UI via MEvents, no `MInputLink` (`4 - HAP Mobile`).
   - `Rider FPC.prefab` — `RiderFPC`, first person, no mount animations (`3 - HAP Basic FPS`).
   - `Rider Base.prefab` / `Cowboy (Combat)` / `Cowboy (Fast Weapons)` / `Cowboy (Mobile)` — older Weapon Manager riders (still used by `7 - HAP Wagon`, `8 - HAP Call Horse` and the dragon demo scenes).
2. Create a **prefab variant**, swap the model, keep `MRider` values.
3. Keep a `PlayerInput` in the scene (the demo scenes have a `Player Input` object); the rider's `MInputLink` needs it.
4. Place a rideable animal (e.g. `Horse AnimSet Pro/4 - Prefabs/Horses/Horse Realistic.prefab`). Press Play, walk into a side trigger, press **Interact** (Mount), long-press it to dismount.

## Workflow B — Make an existing AC humanoid a rider

1. **Animator**: the controller needs a layer named exactly `Mounted` (field `MountLayer`, default `"Mounted"`) plus the parameters `Mount` (bool), `MountSide` (int), `IKLeftFoot`, `IKRightFoot` (float). Copy them from `Horse AnimSet Pro/Resources/Layers/Mount v2.controller`: right-click it in the Project window ▸ `Malbers Animations/Copy Animator Layer` ▸ pick `Mounted`; then right-click your controller ▸ `Malbers Animations/Paste Animator Layer`. Paste also adds missing parameters. Or start from `Horse AnimSet Pro/2 - Animations/AC Human v6 Rider.controller` (layers: States, Mounted, arm-pose and Mode layers). The MRider inspector shows a warning while the layer is missing.
2. **Add `MRider`** (`Malbers/Riding/Rider`). `Reset()` fills Animator, Rigidbody, Rider's Root, Main Collider and wires the HAP BoolVars (`Can Mount`, `Can Dismount`, `Can Call Mount`) and MEvents (`Rider Can Mount`, `Rider Mount UI`, `Rider is Riding`, `Set Camera Settings`...) if those assets exist.
3. **Main Collider** must be the rider's main `CapsuleCollider`. Only that collider is accepted by the mount triggers (body-part colliders are ignored). Right-click `Internal Colliders` ▸ `Find Internal Colliders` to collect the other non-trigger colliders that must be disabled while mounted (otherwise the rider pushes the horse).
4. **Inputs**: right-click the MRider header ▸ **`Create Mount Inputs`** (MInputLink) or **`Create Mount Inputs (Legacy MInput)`**. See [Inputs](#inputs-mount--dismount--callmount-share-one-button).
5. **Hands**: `Rider Hands` foldout — Left/Right Hand (context menu `Find Left Hand`/`Find Right Hand` on humanoids) and the rein offsets (edit-handle toggle next to each offset).
6. **ComboManager** on the rider: turn **`Disable On Lock Input` OFF** (and check `Disable On Sleep`) — mounting puts the rider's MAnimal to Sleep, which also sets LockInput and vetoes every combo.
7. Test with the MRider **Debug** tab (Play Mode): `Mount` / `Dismount` / `Call Mount` buttons, flags and current Mount/Trigger.

## Workflow C — Make any AC animal rideable

Copy the structure of `Horse AnimSet Pro/4 - Prefabs/Montura.prefab` (base of the new-input HAP horses) or of a pack's rideable prefab (e.g. `Animals Packs/.../Wolf AC/4 - Rideable (Requires HAP)/Wolf Mount V2.prefab`, dragons in `Dragons/<n>/1 - <X> AC/4 - Rideable (Requires HAP)/`).

1. **Mount Points** (children of a bone that carries the saddle; shipped mounts use a `Mount Base`/`MountBase` transform under that bone):
   - `MountPoint` (**required** — the rider root snaps to it every frame; the inspector warns when empty).
   - `Left/Right Foot IK`, `Left/Right Knee IK` (feet and knee hints; `MRider` reads their transforms every IK pass while mounted, so fill them in when `Use IK Feet` is on).
   - Optional `Left/Right Rein Point` (Links tab ▸ Reins).
2. **Add `Mount`** (`Malbers/Riding/Mount`) on the animal root. `Animal` auto-fills. Set `ID` (0 = animal/horse; 100 = wagon — it becomes the rider's `Stance` Animator parameter).
3. **Mount Triggers**: one child per side with a **trigger** collider + `MountTriggers` (`Montura` auto-fills from the parent). Set `MountID` (animation to play, see [MountSide table](reference/mount-api.md#mountside-ids)), optionally `m_DismountID` (0 = same as MountID) and `Direction` (local direction used by Dismount Type = Input). Reuse the HAP IntVars in `Horse AnimSet Pro/3 - Assets/Variables/` (`Mount Left`, `Mount Right`, `Dismount Dragon Left`...).
4. **Non-horse mounts** (Custom Mount tab): turn on **`Straight Spine`** (rider looks at `Point Offset` in front of the animal; Unka uses z = 9) and **`Animator Speeds`** with `Speed Mult` entries per animal speed name (Unka: Walk/Trot/Run = 0.666) so the horse-timed rider clips match the gait.
5. **M/D States** tab: `Mount Only` / `Dismount Only` lists (e.g. Idle, Locomotion) and `Force Dismount` states (e.g. Death, UnderWater). The dragons ship with all three.
6. Per-trigger tuning: `Adjustment` (a `TransformAnimation` asset, `Assets ▸ Create ▸ Malbers Animations ▸ Extras ▸ Anim Transform`, `Used for = MountTriggerAdjustment`) scales root motion (`Mount`/`Dismount` fields) and curves the rider onto the Mount Point.
7. Input on the animal: for player riding it needs an `MInputLink` with the same Input Actions asset; the Mount hands it the rider's `PlayerInput` on End Mounting (`EnableInput`).

## Inputs: Mount / Dismount / CallMount share one button

`Create Mount Inputs` builds three rows on the rider's `MInputLink`, all on the **`Interact`** action:

| Row | Interaction | Calls | Starts |
|---|---|---|---|
| `Mount` | Press | `MRider.MountAnimal` | Active |
| `Dismount` | LongPress, 0.15 s | `MRider.DismountAnimal` (+ `Rider Dismount UI` MEvent) | **Inactive** |
| `CallMount` | LongPress, 0.15 s | `MRider.CallAnimalToggle` | Active |

and adds the MRider **`Mount Inputs`** pairs `Mount = off`, `CallMount = off`, `Dismount = on`. `Mount Inputs` is applied at **Start Mounting** (checked = enable, unchecked = disable) and **inverted at End Dismounting**. The shipped Super Item rider uses `Mount, Jump, Crouch, Dodge, CallMount = off` and `Dismount = on` (one pair accepts a comma list).

Rules:
- Rows are gated per row by `MInputAction.Active` (`EnableInput`/`DisableInput`). **Never** `Enable()`/`Disable()` the underlying Unity `InputAction` from your code: all three rows share it, and whichever row you toggle last would kill the other two (Mount dead after the first ride).
- Disabling a row resets its pressed state; if you gate rows yourself with custom code, do the same or the row stays "pressed" and never fires again.
- One physical press produces separate events at different moments (Press now, LongPress later). Anything arbitrating "one press" must account for that; `IInputPhysicalID.PhysicalInputID(name)` (implemented by `MInputLink` and `MInput`) tells you whether two rows are the same control.
- Legacy `MInput` splits comma lists **without trimming**: write `Mount,Jump,Crouch` (no spaces) there.
- Mobile / UI buttons: MRider context menu **`Create Event Listeners`** adds `Rider Set Mount → MountAnimal` and `Rider Set Dismount → DismountAnimal` on an `MEventListener`. On mobile mounts turn **Set Values on Mounted ▸ Mount Input** off (its tooltip: "Disable this for Mobile").

## Riding combat (Super Item)

- `SuperItemManager` finds the `IRider` on its GameObject and listens to `RiderStatus`. On every rider notification it re-applies the **rein hands** (`UpdateReinHands`: a hand holding an Item releases its rein, a free hand takes it back), and re-checks Item Action Sets flagged **Auto Activation = Riding**.
- Pattern shipped on `Axe (SI)` / `Spear (SI)`: an Action Set named `Riding` with Auto Activation `Riding`, **On** = `Riding/Rider is Riding` (`C2_Rider`, state `IsRiding`), **Off** = the same condition inverted.
- `C2_Rider` states: `IsRiding`, `IsMounting`, `IsDismounting`, `AnimalInMountTrigger`. It targets any `IRider` component.
- Rein API polarity: `ReinLeftHand(true)` / `ReinRightHand(true)` put the rein **in** that hand; one false = both reins go to the other hand; both false = reins back to their default spot on the Mount. `GrabReinsBothHands()` / `FreeBothHands()` = both true, `ReleaseReinsBothHands()` / `WeaponInHands()` = both false.
- The `SuperItemManager` does not set `MRider.IsAiming`: an Aim Action is an ordinary Item Action. To pause Straight Spine while aiming, wire the Aim Action's events/reactions to `Mount.PauseStraightSpine(true/false)`.
- On End Mounting the rider sends `SetIgnoreTransform(mount root)` (and `ClearIgnoreTransform` on dismount) via `SendMessage`; the legacy `MWeaponManager` uses it so melee cannot hit your own horse. For Super Item, keep the mount's layer out of your weapon hit layers or filter it in your damager.
- MAnimal attack triggers driven by `MAnimal.ActivateDamager` are not switched on while the rider's MAnimal sleeps (mounted); switching them off (`ActivateDamager(0)`) always works, so a trigger left on when mounting is closed. This is by design: mounted combat goes through the weapon/item damagers, which receive the same Attack Trigger behaviour calls. Use item damagers.

Details: `malbers-ac-super-item`.

## Driving a mounted animal from code

`MInputLink.Update()` re-sends its `MoveAxis` to its character **every frame**, so a one-off `MAnimal.SetInputAxis()` on the horse is overwritten next frame. While a player rider is mounted, write `MoveAxis` every frame on **both** input sources: the rider's (`MRider.RiderInput`) and the mount's (`Mount.MountInput`). Template: [templates/MountedMoveDriver.cs.txt](templates/MountedMoveDriver.cs.txt). With an AI-driven mount, use `MAnimalAIControl` targets instead (`malbers-ac-ai`).

## Rules the code enforces

- `MountAnimal()` silently returns unless `CanMount && enabled && Montura != null`, the `Mount Conditions` pass, and nobody else is on that Mount. `CanMount = Montura && !Mounted && !IsOnHorse && Montura.CanBeMountedByState`.
- Mount Triggers react only to the rider's **Main Collider**, only when the collider is not a trigger, and only while `Mount.Active` is on and the Mount is not already mounted. `Auto Mount` mounts on enter, once per trigger (reset by leaving).
- Mount Triggers are **deactivated while mounted** (`Set Values on Mounted ▸ Mount Triggers` off) and re-enabled on End Dismounting.
- `Stance` on the rider Animator = `Mount.ID`. Locomotion re-sync (`ReSync`, `Resync Threshold`) runs only for `Mount.ID == 0`, mount Stance 0, and States Locomotion / Fly / Swim.
- With `Sync Modes` off, the mount's `Mode`, `ModeStatus` and `ModeOn` are **not** forwarded to the rider Animator (the Super Item rider ships with it on).
- **Disable Components** with an empty **Disable List** disables every other MonoBehaviour on the rider's GameObject while mounted (MAnimal, Stats, SuperItemManager...), restoring only the ones that were enabled. That is rarely what you want: list the components explicitly.
- `Start Mounted` / `Call Mount` use the **Stored Mount**. If it is a prefab asset it is instantiated behind the rider.
- `Call Mount` only works when the Stored Mount has an `IAIControl` (e.g. `MAnimalAIControl`) that is **enabled**. Beyond `Call Radius` the animal is teleported (`Teleport Distance`/`Teleport Height`, `Ground` layer) first. `CanCallAnimal` is false while standing in a Mount Trigger or riding.
- `Force Dismount` (Mount) calls `MRider.ForceDismount()` — instant, no animation — when the animal enters a listed State.
- After dismount the rider's up vector is realigned to `-Gravity` (MRider `Gravity`, default down).
- `Mount.AI` is looked up once in `Awake` with `GetComponentInChildren<IAIControl>(true)`.
- Both MRider and Mount invoke `IAnimatorListener` messages from Animator behaviours.

## Common Mistakes

| Symptom | Cause | Fix |
|---|---|---|
| Mount input does nothing | Not in a trigger with the Main Collider; trigger collider not `isTrigger`; `Mount.Active` off; Mount Only states exclude the current State | Check MRider Debug tab `Can Mount`; fix collider; check M/D States |
| Mount works once, never again | Custom code enabling/disabling the shared `Interact` InputAction, or a row left "pressed" | Toggle rows only (`EnableInput`/`DisableInput`); let `Mount Inputs` do it |
| Dismount never fires | `Dismount` row inactive and missing from `Mount Inputs`; or Dismount Only states exclude the State | Add `Dismount = on` pair; check M/D States |
| Rider T-poses / stands on the saddle | No `Mounted` layer or `Mount`/`MountSide` parameters | Paste the layer from `Mount v2.controller` |
| Rider pushes/launches the horse | Extra rider colliders still enabled | Fill `Internal Colliders`, set `Collider Modifier` |
| Horse will not move after mounting | Mount has no `MInputLink`, `Set Values on Mounted ▸ Mount Input` off, or no scene `PlayerInput` | Add input, enable it, keep a Player Input |
| Rider out of step on a non-horse | Rider clips are timed for the horse | Custom Mount ▸ `Animator Speeds` multipliers |
| Rider leans with a dragon's spine | Straight Spine off | Custom Mount ▸ `Straight Spine`, tune `Point Offset` |
| Call Mount does nothing | No/disabled AI on the stored mount; `Set Values on Dismounted ▸ Mount AI` off | Enable AI after dismount |
| Combos do not play while mounted | ComboManager `Disable On Lock Input` on | Turn it off on riders |
| AI rider fires player UI/camera | MRider `Reset` wired global MEvents | Strip MEvent calls from AI prefabs |
| Log "Dismounting: Hit X detected on the same hierarchy as the rider..." | Mount's `GroundLayer` includes the rider's layer | Remove the rider layer from the animal's Ground Layer |

## Verification

- MRider **Debug** icon on (General tab header) → console lines like `<Rider>: [Mount Animal]`, `[Start Mounting]`, `[End Mounting]`, `[Dismount Animal]`, `[Start Dismounting]`, `[End Dismounting]`, `[Mount conditions failed. Ignore mounting]`, `[Calling Animal: ToggleCall = <True>]`.
- MRider **Debug** tab in Play Mode: Can Mount / Can Dismount / Can Call Animal, Mounted, Is on Horse, Is Mounting, Is Riding, Is Dismounting, Current Mount, Stored Mount, Mount Trigger, and test buttons.
- Mount **Debug** tab: Current Rider, Nearby Rider, Mounted, Can Be Mounted. Its debug toggle draws the Straight Spine target sphere.
- Messages the code prints: `The Rider needs a Main Collider on the component`, `There's no stored Mount or the Stored Mount GameObject has no Mount component`, `No Mount Script Found... please add one`, `Player Input is Null or Disabled. Disabling MInputLink.` (normal on an unmounted horse).
- UnityEvent persistent listeners never run at edit time. Test mount flows in Play Mode, with the user's permission.

## Reference

- [reference/mrider-api.md](reference/mrider-api.md) — MRider inspector by tab, public API, events/reactions, RiderAction, full mount/dismount lifecycle.
- [reference/mount-api.md](reference/mount-api.md) — Mount fields/API, MountTriggers, MountSide IDs, TransformAnimation adjustment, AI mounts, dragons.
- [reference/animator-demos.md](reference/animator-demos.md) — Mounted layer, parameters, rider controllers, demo scenes and prefabs to copy.
- [reference/wagons.md](reference/wagons.md) — WagonController, PullingHorses, wagon audio.
- [templates/MountedMoveDriver.cs.txt](templates/MountedMoveDriver.cs.txt) — mount/dismount/call and steer a mounted animal from code.
