# Zone2 (Reaction Zone)

Source: `Assets/Malbers Animations/Common/Scripts/Animal Controller/Zone2.cs` (`MalbersAnimations.Controller.Zone2`, implements `IZone`), `Reactions/ZoneForceReaction.cs`, migrator `Common/Scripts/Editor/Menu/ZoneToZone2Migrator.cs`.

`Zone2` is a trigger volume that only runs Reaction2 lists on the `MAnimal` that enters it. It has no zone type: a Mode / State / Stance / Force zone is built by putting the matching reaction (`Malbers/Animal/Mode`, `State`, `Stance`, `Zone Force`...) in the **Activation Reaction** and its opposite in the **Exit Reaction**. The older `Zone` component (preset `zoneType`: Mode, State, Stance, Force, ReactionsOnly) still exists; see `malbers-ac-core`.

Create: `GameObject ▸ Malbers Animations ▸ Create New Zone` (BoxCollider + `Zone2` + `GizmoVisualizer`), or `Add Component ▸ Malbers ▸ Animal Controller ▸ Zone2 (Reaction Zone)`. Adding the component moves the GameObject to the Ignore Raycast layer, adds a `BoxCollider` when there is no collider (`There's no Collider on the Zone, Adding a BoxCollider`) and forces the collider to trigger.

## Inspector (tabs `General` / `Events`)

| Label | Field | Default | Notes |
|---|---|---|---|
| Automatic | `BoolReference automatic` | true | Activate as soon as the animal enters. Off = wait for an activation call (below) |
| Trigger | `Collider ZoneCollider` | own collider | Forced to `isTrigger` and enabled in `OnEnable`, disabled in `OnDisable` |
| Zone ID | `IntReference zoneID` | -1 | Read by `Animal/In Zone` and the AI. With an Input Mode, `ZoneID` returns the Mode ID instead |
| Input Mode | `ModeID InputMode` | none | Makes it a Mode zone (`IsMode`): pressing that Mode's input inside the zone activates the zone instead of the Mode |
| Input Ability | `IntReference InputAbility` | -99 | Shown with an Input Mode. -99 = any ability |
| Prepare Mode Zone | `bool PrepareModeZone` | true | Non-automatic zone: on enter, set the Input Mode's Active Ability Index to Input Ability; it is reset on exit |
| Tags | `MTags m_Tags` | empty | The entering collider needs one of these Malbers Tags on itself or a parent |
| Layer | `LayerReference Layer` | Animal (layer 20) | |
| Bone Only + Bone Name | `BoneOnly`, `BoneName` ("Head") | off | Only colliders whose name contains Bone Name (case insensitive) count |
| Global Conditions | `Conditions2 conditions` | empty | Must be true to activate. Dynamic target = the animal |
| Limit | `IntReference Limit` | -1 | Max animals using the zone at once. Negative = no limit |
| Probability | `float Weight` | 1 | Rolled on every activation attempt |
| Angle (+ Double Side, Flip) | `Angle`, `DoubleSide`, `Flip` | 360 | Facing limit relative to the zone forward. 0 or 360 = ignored. The Scene view draws the valid arc |
| Disable After Used (+ Disable Delay) | `DisableAfterUsed`, `DisableDelay` | off, 0 | Disables the component after an activation |
| Remove Animal On Active | `RemoveAnimalOnActive` | off | The animal is dropped from the zone on activation; it must leave and re-enter to use it again |
| Activation Reaction | `Reaction2 ActivationReaction` | | Runs on the animal when the zone activates |
| Enter Reaction | `Reaction2 EnterReaction` | | Runs on the animal when it enters the trigger |
| Exit Reaction | `Reaction2 ExitReaction` | | Runs when the animal's last collider leaves, and for every animal inside when the zone is disabled |
| Failed Reaction | `Reaction2 FailedReaction` | | Runs when activation fails (see below) |
| On Animal Enter Zone / On Animal Exit Zone / On Zone Active / On Zone Failed | `OnEnter`, `OnExit`, `OnZoneActivation`, `OnZoneFailed` (`AnimalEvent`) | | Events tab |
| debug icon | `debug` | | Logs `[Enter Animal]`, `[Zone Activate]`, `[Zone Failed]`, `[Zone Failed to activate] -> Limit / Probability`, `[Exit Animal]`; in Play Mode the inspector lists Animals in Zone, Animals Using Zone and Colliders in Zone |

## Runtime rules

- **Who enters**: a collider that passes Tags, Layer and Bone Only and resolves to an enabled, non-sleeping `MAnimal` whose Rigidbody is not kinematic. An animal is in one zone at a time: entering a second zone removes it from the first (which fires that zone's exit). The animal gets `animal.Zone` / `InZone`, and every State receives `OnAnimalEnterZone` / `OnAnimalExitZone`.
- **Activation gates**, in order: animal has the Input Mode (when set) → Probability roll → Limit → Global Conditions → Angle. Then the Activation Reaction runs once; the zone counts as activated only when **every** row succeeded (an empty list always activates). On success: `OnZoneActivation`, the animal is added to `AnimalsUsingZone`, then Remove Animal On Active / Disable After Used apply.
- **Every row of the Activation Reaction runs**, even after one fails (Reaction2 rule). Put the reaction that decides the activation (Mode / State / Stance) in it and keep side effects in `On Zone Active` or the Enter Reaction.
- **Automatic zones retry every frame** while the animal stays inside and the activation has not succeeded (a condition, the angle or the reaction may become valid later). Each retry runs the whole Activation Reaction again, so rows that already succeeded repeat until the failing row passes. The Probability roll also repeats, so on an automatic zone a low Probability only delays the activation.
- **Failed Reaction / `OnZoneFailed`** fire only when the **Limit** is reached or the **Activation Reaction** failed. A false Global Condition, a wrong Angle, a lost Probability roll or a missing Input Mode fail silently. Automatic zones fire it once per entry (retries are silent); manual calls fire it on each failed call.
- **Non-automatic zones** activate through: the Input Mode's input (inside the zone the Mode asks the zone to activate), `MAnimal.Zone_Activate()` (ignored while the animal is Sleep or Lock Input; wire it to an Interact input), `Zone2.ActivateZone()` (every animal inside, UnityEvent friendly), `ActivateZone(MAnimal)`, `TargetArrived(GameObject)` (AI arrival) or the AI `InZoneTask`.
- **Enter and Exit reactions are notifications**: every row runs and nothing depends on the result. Use Exit to undo the activation (exit the State, reset the Stance, `Zone Force` Exit).
- After leaving an automatic zone the same animal is ignored for one frame.
- API: `AnimalsInZone`, `AnimalsUsingZone` (HashSets), `static List<Zone2> Zones`, `Type` (`ZoneType` deduced from the Input Mode or the first Activation row: Mode, State, Stance, Force, else ReactionsOnly; the AI Look decision filters by it), `IsMode` / `IsState` / `IsStance`, `CanActivateZone(MAnimal)`, `RemoveAnimal(MAnimal)`, `ResetStoredAnimal(...)`, `ResetAllAnimals()`.

## Recipes

| Zone | Set-up |
|---|---|
| Action by input (pull lever, open chest) | Automatic off, Input Mode = `Action`, Input Ability = the ability index, Activation = `Malbers/Animal/Mode` (Play, same Mode and ability). The component context menu `Connect to Align` adds an `Aligner.Align` call to `On Zone Active` when an `Aligner` exists on the zone, a parent or a child |
| State zone (enter Swim/Climb...) | Activation = `Malbers/Animal/State` (Activate or ForceActivate), Exit = `State` (AllowExit) |
| Stance zone (crouch tunnel) | Activation = `Malbers/Animal/Stance` (Set), Exit = `Stance` (ResetToDefault) |
| Wind / spring pad | Activation = `Malbers/Animal/Zone Force` with `action = Enter` (`Direction` = a Transform whose Up is the push direction, empty = world up; `Force`, `EnterAcceleration`, `LimitForce`, `ForceGrounded`, `ForceAirControl`), Exit = `Zone Force` with `action = Exit` (`ExitDrag`) |
| Heal / damage area | Enter and Exit reactions with `Malbers/Stats/Stat Modify` (see `malbers-ac-damage-stats`) |
| One-shot trigger | Disable After Used on |

## Migrating `Zone` to `Zone2`

`Tools ▸ Malbers Animations ▸ Editor ▸ Zone to Zone2 Migrator`.

| Control | What it does |
|---|---|
| Folder, Prefabs, Scenes | Scope of the batch |
| **Scan (Dry Run)** | Lists every Zone that would change, with warnings. Changes nothing |
| **Migrate** | Adds a `Zone2` to every Zone (base prefabs first so variants and scene instances inherit it), converts the values, re-points references, then removes the old Zones. Saves prefabs and scenes; **no Undo** - commit or back up first |
| **Scan Selected** / **Migrate Selected** | Same for the selected scene (or Prefab Mode) GameObjects and their children, as one Undo step |

Shortcuts: `GameObject ▸ Malbers Animations ▸ Migrate Zones to Zone2` (selection) and the `Zone` component context menu `Migrate to Zone2`.

What the conversion writes:

| Old Zone | Zone2 result |
|---|---|
| Shared settings (Automatic, Limit, Probability, Angle, Bone Only, Layer, Tags, Trigger, Disable After Used, Remove Animal On Active, the four events) | Copied as they are |
| Activation Conditions | Global Conditions |
| Mode zone | Activation: `Mode` reaction first (Play, or ForceActivate when Force Mode was on) with the ability, status, time and power; `Input Mode` / `Input Ability` / `Prepare Mode Zone` set |
| State zone | Activation: `State` reaction for the enter action; Exit: `State` reaction for the exit action |
| Stance zone | Activation: `Stance` Set (+ SetDefault when Set Stance As Default was on); Exit: `Stance` ResetToDefault |
| Force zone | Activation: `Zone Force` Enter (Direction = the zone); Exit: `Zone Force` Exit |
| Old Activation / Exit / Enter reactions | Kept: the type reaction goes first on Activation, last on Exit |
| Zone ID | The ID the old zone had at runtime (the Mode / State / Stance ID value, 100 for Force, its own ID for Reactions Only), so `Animal/In Zone` and AI filters keep working |
| Object references and UnityEvent calls that pointed to the Zone | Re-pointed to the Zone2 |

Report warnings to act on: `is typed [Zone]. Update the script to use Zone2 or IZone.` (a field of type `Zone` cannot hold a Zone2), `UnityEvent calls Zone.<Method> which does not exist on Zone2.`, `Zone is inherited from a prefab that was not migrated. Remove it manually.` (the base prefab is outside the chosen folder), `Mode Zone without a Mode ID. No Mode Reaction was created.`, `Force Mode → Mode Reaction [ForceActivate]: it always counts as activated.`

In your own scripts type zone fields as `IZone` (`ActivateZone(MAnimal)`, `RemoveAnimal(MAnimal)`, `IsMode`, `IsState`, `IsStance`, `ZCollider`, `ZoneID`, `transform`) so they accept both components.

## Common mistakes

| Symptom | Cause | Fix |
|---|---|---|
| A row of the Activation Reaction repeats every frame | Automatic zone retrying because another row keeps failing | Keep only the deciding reaction in Activation; move the rest to `On Zone Active` |
| Failed Reaction never runs | The failure was a Global Condition, the Angle, Probability or a missing Mode | Only Limit and a failed Activation Reaction raise it; check those cases with their own Conditions2 |
| Zone ignores the character | Layer is not the character's layer, Tags set but the character has no `Tags` component, Bone Only with a wrong name, the animal is Sleep or its Rigidbody is kinematic | Fix the filter; turn `debug` on and watch `[Enter Animal]` |
| Pressing the Mode input plays the normal Mode, not the zone | Input Mode empty or a different Mode | Assign the same `ModeID` the input drives |
| `Animal/In Zone` is true outside any zone | Its `ZoneID` is -1, which accepts anything | Set the Zone ID, or use `Animal/General` → `InZone` for "inside any zone" |
