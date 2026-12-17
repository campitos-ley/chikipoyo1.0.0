# UI binding, effects, death and respawn

## Stat → UI

### Player HUD through MEvents

The HUD never references the character. The character's Stat raises a global **MEvent** asset, and the HUD listens with an `MEventListener` (`Malbers/Events/Event Listener`).

| Asset (`Common/Assets/UI Update/`) | Raised by (on the player prefabs) |
|---|---|
| `UI Health Stat` | Health **On Value Change Normalized** (float 0–1) and **On Stat Full** |
| `UI Health MAX Stat` | Health **On Max Value Change** |
| `UI Stamina Stat`, `UI Mana Stat`, `UI Air Stat`, `UI Hunger Stat` | Same pattern |

HUD prefabs in `Common/Prefabs/Stats/UI/`: `Slider Health UI`, `Slider Stamina UI`, `Slider Stamina UI v2`, `Slider Mana UI`, `Slider Air`, `Stamina Bar (UI)`, `Hearts Bar (UI)` (+ `Heart Unit (UI)`), `Stamina Unit (UI)`. `Common/Prefabs/UI/Hurt UI.prefab` flashes on damage. Drop them under a Canvas.

Wiring a new player: Stats ▸ context menu `Connect/Health to UI Events` (adds `OnValueChangeNormalized → UI Health Stat.Invoke(float)` and `OnStatFull → Invoke()`).

**Ownership.** An MEvent reaches every listener in the scene. The shipped `Human Base` calls `UI Health Stat.SetSender(<own Transform>)` just before `Invoke`, so a listener can filter:
- `MEventListener.FilterMode` (`OwnerFilterMode`: `Ignore` default, `MustMatch`, `MustNotMatch`), `OwnerFilter` (TransformReference: scene Transform or `TransformVar`), `MatchHierarchy` (sender is the owner or any child of it, default on), runtime `SetOwner(Transform)`. With MustMatch and no owner resolved, the listener responds to nothing.
- Per response entry: `ignoreOwnerFilter`, **Sender** toggle (`useSender`) → `ResponseSender(Transform)`.
- Sender is sticky on the asset until the next `SetSender` / `ClearSender()`.

Simplest rule: **AI and NPC prefabs must not invoke UI / camera MEvents at all** (remove those persistent calls from their Stats, MDamageable and MAnimal events). Details on MEvents: `malbers-ac-events-scriptables`.

### World-space enemy bars and damage numbers

| Piece | Type | Role |
|---|---|---|
| `Enemy Health Set` (`Common/Assets/Stats/`) | `RuntimeStats` | Stats currently shown |
| `Enemy Damageable Set` (`Common/Scripts/Damage/`) | `RuntimeDamageableSet` | Damageables that show floating numbers. New sets: `Create ▸ Malbers Animations ▸ Collections ▸ Runtime Damageable Set` / `Runtime Stats Set` |
| `Enemy Search Health.prefab` | `TriggerProxy` (sphere) | Child of the **player**. On enter: `Item_Add` into both sets; on exit: `Item_Remove`. A big search sphere like this one can use the proxy's **Detection = Interval Query** (checks the area every *Query Interval*, 0.2 s, instead of physics trigger messages; Sphere / Box / Capsule only). Never use that mode on an attack trigger |
| `Enemy UI Stats Group.prefab` | `StatMonitorUI` + `MFloatingNumbers` | Under a Canvas; spawns a slider per Stats in the set, follows the `Head` bone |

`StatMonitorUI` (ns `MalbersAnimations.UI`): `Set` (RuntimeStats), `UIPrefab` (Slider), `statID`, `Camera`, `FollowTransform` ("Head"), `Normalized` (true), `RemoveOnEmpty` (true), `Offset`, `Scale`. It clears the set in `Awake`; a Stats whose stat is already empty or inactive is not added. Hidden off-screen.

`MFloatingNumbers` (ns `MalbersAnimations.UI`): `Set` (RuntimeDamageableSet), `DamageNumber`, `CriticalNumber` (`UIFollowTransform` prefabs `Common/Prefabs/UI/Damage Number` / `Damage Critical Number`), `MissedText` ("Missed!"), `Camera`, `FollowTransform`, `ignoreZero` (true), `CriticalScale`. Shows `OnReceivingDamage` values of the damageables in the set. The number prefabs need a **TextMeshPro** text (`TMP_Text`) in their children; a legacy UI `Text` is ignored and the number stays blank.

### Hearts / segmented bar

`StatUnitUI` (`Malbers/UI/Stat Unit UI`): `value`, `maxValue`, `Divider` (Max 100 / Divider 10 = 10 hearts), `Unit` (a `StatUnit` prefab with `Full` / `Background` images and optional `Scaler`), `FillTime`, `FillSequence`, `EmptyTime`, `EmptySequence`, `DefaultScale`. Drive it with `SetValue(float)`, `SetMaxValue(int)`, `ResetToMax()` (feed it raw values, not normalized).

### Direct binding in code

[../templates/StatBarBinder.cs.txt](../templates/StatBarBinder.cs.txt): `stats.Stat_Get(id)` → subscribe to `OnValueChangeNormalized` in `OnEnable`, unsubscribe in `OnDisable`. No MEvent, so only the Stats you point at drives it.

## Effects

| Tool | Use |
|---|---|
| `SurfaceEffects` asset (`Create ▸ Malbers Animations ▸ Effects ▸ Surface Effect`) | List of `EffectType { SurfaceID surface; GameObjectReference effect; }`. Entry **[0] is the default**. Damagers call `Get(damagee.Surface)` and play the pooled prefab at the hit point (`Play(position, rotation, parent, duration)`), released after the damager's *Effect Duration* |
| `SurfaceID` (`Common/Scriptable Assets/IDs/SurfaceID/`: Concrete, Flesh, Grass…) | Set on `MDamageable` (and per damageable profile), so metal armour can spark while flesh bleeds |
| `SurfaceTag` (`Malbers/Utilities/Tools/Surface Tag`) | Surface for objects **without** a damageable (walls, crates, props): field `surface`. A damager that hits no `IMDamage` reads it from the hit object or its parents to pick the hit effect; with neither, entry [0] plays |
| `EffectManager` (`Malbers/Utilities/Effects - Audio/Effect Manager`) | Named/ID'd effects on a character (`Effects` list of `Effect`: `Name`, `ID`, `root`, `isChild`, `effect` prefab, `Offset`, `audioSource`, `Clip`, `life`, `delay`, `scale`, `OnPlayReaction`, `OnStopReaction`, `OnPlay`, `OnStop`). Call `Effect_Play(int/string)`, `Effect_Stop(...)`, `Effect_Enable/Disable(...)` from animation events, Mode events or damage events (e.g. `MDamageable.events.OnCriticalDamage`). Each manager registers on the Animator above it and re-registers when re-parented, so the `EffectBehaviour` state behaviour also reaches the manager of an equipped weapon. From code: `EffectManager.GetAll(animator)` (null when none) |
| `MDamager` hit-stop | *Stop Animator* section: slows the attacker's Animator to `AnimatorSpeed` for `AnimatorStopTime` on every hit |
| Weapon trails, footsteps | `Effects/Weapon Trail`, `StepsManager` (not damage related) |

A pooled hit effect prefab that carries an `MDamager` (e.g. an explosion) receives the spawning damager's owner, Hit Layer and trigger interaction.

## Death

| State | Menu (MAnimal ▸ States ▸ +) | Key fields |
|---|---|---|
| `Death` | `Death/Death (Animation)` | `DisableAllComponents` (true), `DisableMainCollider` (true), `DisableInternalColliders` (false), `IsKinematic` (true), `DelayFrames` (2), `RigidbodyDrag` (5), `RigidbodyAngularDrag` (15), `disableAnimal` (true), `disableAnimalTime` (5) |
| `RagdollDeath` | `Death/Ragdoll Replace` | `ragdollPrefab`, `Drag`, `AngularDrag`, `EnablePreProcessing`, `collision`, `SolverIterations` (10), `SolverVelocityIterations` (5), `MaxAngularVelocity` (7), `HitForceMultiplier` (1), `DelayFrames` (3), `DestroyAnimal` (true: cannot be reused; false: hides and restores on enable) |

Both use StateID `Death` (`StateEnum.Death` = 10). Death is entered by `MAnimal.State_Activate(Death)`, usually from Health **On Stat Empty**. On `EnterCoreAnimation` the Death state interrupts and stops Modes, makes the Rigidbody kinematic, stops movement and disables the input source; `DelayFrames` later it disables what the toggles say.

- `DisableInternalColliders` only turns off the colliders listed in the MAnimal **Internal Colliders** list (`MAnimal.colliders`). That list is filled by hand (right-click the field ▸ *Find Internal Colliders*, then remove what is not part of the body); it is not collected at runtime, so an empty list means the toggle does nothing.
- `RagdollDeath` pushes the ragdoll with the last hit: it reads `HitDirection`, `HitPosition`, `HitCollider` and `LastForceMode` from the `IMDamage` on the animal's GameObject (the main `MDamageable`; hit boxes copy their hit data to it). Keep the main `MDamageable` on the same GameObject as `MAnimal`, otherwise the hit data is read as zero.

## Respawn

### MRespawner (`Malbers/Animal Controller/Respawner`, ns `MalbersAnimations.Controller`)

| Field | Default | Notes |
|---|---|---|
| `player` | – | Prefab (instantiated each time; old one destroyed or stripped per `DestroyAfterRespawn`) or scene object (reset in place). Empty → first GameObject with `PlayerTag` that has an `MAnimal` in its parents |
| `PlayerTag` | `Player` Tag asset | The player needs a `Tags` component with it |
| `RespawnState` | – | `OverrideStartState` after respawn (e.g. Idle) |
| `RespawnTime` | 4 | Delay after death |
| `DestroyAfterRespawn` | true | |
| `m_DontDestroyOnLoad` | true | A second persistent respawner disables itself |
| `RestartScene` | false | Reload the active scene instead |
| `OnRespawned(GameObject)` | | Re-enable your own components here |

API: `SetPlayer`, `FindPlayer`, `ResetRespawner(GameObject)`, `IsPlayer(GameObject/MAnimal)`, `Respawn()`, `Respawn(float)`, `DelayRespawn()`, `ResetScene()`, `SetRespawnPoint(Vector3, Quaternion, StateID)`, `SetRespawnPoint(Transform)`, `SetCheckPoint`, `ClearCheckPoint`, `ActiveAnimal`, `ActivePlayer`, `LastCheckPoint`.

`ResetRespawner(newPlayer)` with a live scene character (active, with an `MAnimal` on it, e.g. after a character swap) adopts it where it stands: it only prepares its Death state and starts listening for its death, with no teleport and no Animator rebind. A prefab or an inactive object goes through `FindPlayer()` and is placed on the respawn point.

Scene-object path: forces the Death state's disable toggles off (so the character stays reusable), listens to `MAnimal.OnStateChange` for `StateEnum.Death`, then teleports, re-enables input and main collider, `Anim.Rebind()`, and calls `Restart()` on every `IRestart` child (`Stats`: Active = true, `ResetValue()`; `MDamageable`: enabled again, Default Profile, buffered damage cleared), then `ResetController()` or re-enables `MAnimal`.

Console messages (quote when diagnosing):
- `[Respawner] There's no Player assigned and no GameObject with the Tag [Player] was found in the scene. Add a <Tags> component with the Player Tag to your Player.`
- `[Respawner] The assigned Player [x] is inactive. Searching for the Player with the Tag [Player] instead.`
- `[Respawner] The Player [x] has no Animal Controller component`
- `[Respawner] The Player [x] uses a Ragdoll Death State with [Destroy Animal] enabled, so it cannot be reused after dying. ...`
- `[Respawner] The Player [x] was destroyed after dying, so it cannot be reused. ...`

### MCheckPoint (`Malbers/Animal Controller/Check Point`)

Needs a Collider (forced to trigger). `respawner` (empty = first active one), `OnEnter`, `OnReset`. On the player entering: `respawner.SetCheckPoint(this, animal.ActiveStateID)`, disables its collider; the previous checkpoint is reset. Messages: `[CheckPoint] <name> was disabled since there's no active Respawner on the scene`, `[CheckPoint] <name> needs a Collider`.

### MRespawnerNPC / SimpleRespawner

- `MRespawnerNPC` (`Malbers/Animal Controller/Respawner NPC`): `NPC` (MAnimal prefab or scene), `RespawnState`, `RespawnTime` (10), `DestroyAfterRespawn`, `OnRespawned`. Moves itself to DontDestroyOnLoad, re-enables the `MAnimalBrain` on respawn. A reused scene NPC also gets its main collider back and `Restart()` on every `IRestart` (Stats refilled, `MDamageable` enabled). Logs `[Respawner Removed]. There's no Character assigned` and destroys itself when empty.
- `SimpleRespawner` (`Malbers/Animal Controller/Simple Respawner`): `animal`, `DeathID` (Death), `RespawnState` (Idle), `RespawnTime` (4). On death: teleport to itself, enable input and animal, `ResetController()`, `Restart()` every `IRestart`.

### What a respawn does not undo

`Stats` and `MDamageable` implement `IRestart`, so the shipped `Human Base` wiring that disables the `MDamageable` on Health empty is undone by every respawner (a Damageable disabled in the Inspector stays disabled). A respawn restarts the controller, which runs the **On Exit** event of the state it leaves (Death). The `Human Base` Death row turns off the `IKManager` and the `Internal Components` child On Enter and turns them back on On Exit; mirror that pattern for anything your own Death On Enter disables. Anything else (dropped weapons, AI brains on players, cameras) can be restored from `OnRespawned` or a Stat event such as Health **On Stat Full**.
