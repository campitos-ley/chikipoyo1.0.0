# Mode Modifiers, Aligners and Mode Sequence

## ModeModifier base

```csharp
namespace MalbersAnimations.Controller
{
    public abstract class ModeModifier : ScriptableObject
    {
        public virtual void OnModeEnter(Mode mode) { }
        public virtual void OnModeMove(Mode mode) { }
        public virtual void OnModeExit(Mode mode) { }
    }
}
```

All three are `public virtual` — a custom modifier compiles from any assembly (the `MalbersAnimations` asmdef is auto-referenced). Template: [../templates/ModifierIndexByStance.cs.txt](../templates/ModifierIndexByStance.cs.txt).

### Where a modifier can go, and when each hook runs

| Slot | `OnModeEnter` | `OnModeMove` | `OnModeExit` |
|---|---|---|---|
| Mode ▸ General ▸ **Modifier** (`Mode.modifier`) | In `GetTryAbility`, on **every activation attempt**, *before* the ability is looked up — even attempts that later fail. Can change `mode.AbilityIndex` | Each `OnAnimatorMove` while the Mode is playing **and** the state's `ModeBehaviour.OnModeUpdate` is on | In `Mode.Reset()` (exit, interrupt, force, cooldown restart) |
| Ability ▸ General ▸ modifier (`Ability.modifier`) | In `PreActivate`, only after every check passed; the ability is already chosen (changing the index here does nothing useful) | same | same |

Consequences:
- **Index pickers** (Dodge, Input Axis, Index by State, Index by Condition, Directional Damage) belong in the **Mode** slot.
- **Side-effect modifiers** (Force, Attack Aligner) belong in the **Ability** slot, otherwise they also fire on rejected attempts (e.g. `ModifierForce` pushes the character even when the ability could not play).
- Modifier assets are **shared** by every character that references them (not instantiated). Several shipped modifiers keep scratch values in fields (`ModifierDodge.DodgeDirection`/`Distance`); two characters using the same asset on the same frame overwrite each other. Duplicate the asset per character type if that matters, and never store per-character state in fields of your own modifiers.

Create shipped modifiers with `Assets ▸ Create ▸ Malbers Animations ▸ Modifier ▸ Mode ▸ ...`. Ready-made assets: `Assets/Malbers Animations/Common/Assets/Modifiers/` (`Dir Dodge 2/4/8 Sides`, `Damage 2/4/6 Sides`); `Animal Controller/Human/Variables/Force Up.asset` (used on the human's aerial attacks as an **Ability** modifier).

## Shipped modifiers

### ModifierDodge — "Directional Dodge" (`Modifier/Mode/Directional Dodge`)

| Field | Default | Notes |
|---|---|---|
| `direction` | `EightSides` | `TwoSides`, `FourSides`, `EightSides` |
| `MoveDodge` | true | Adds `DeltaTime * distance` along the dodge direction to `transform.position` every move frame |
| `dodgeDistance` (`List<DodgeDistance>`: `state`, `distance`) | empty | Distance per **active State**. If no row matches, the previous value is kept (initially 0 ⇒ no extra movement) |
| `Desc` | | Auto help text (see note) |

Direction source: camera/`Move_Direction` relative angle when the animal uses move-with-direction, otherwise the raw `MovementAxisRaw`. Ability indices returned by the code:

| Mode | Indices |
|---|---|
| TwoSides | 1 Left, 2 Right |
| FourSides | 1 Front, 2 Right, 3 Back, 4 Left |
| EightSides | 1 Front, 2 Front-Right, 3 Right, 4 Back-Right, 5 Back, 6 Back-Left, 7 Left, 8 Front-Left (clockwise) |

The help text on the modifier asset lists the same order (both input paths). With no input: on the world-axis path TwoSides returns 2 (Right) and Four/EightSides return 0 (no dodge plays); on the camera-direction path the angle is 0, so the result is Front (1) — or Right (2) for TwoSides.

### ModifierForce — "Force" (`Modifier/Mode/Force`)

Enter: `animal.Force_Add(TransformDirection(Direction or RawInputAxis), Force * stateMultiplier, EnterAceleration, ResetGravity)`, clears up-inertia, optionally cuts the jump height. Move: removes the force after `m_Time` (0 = whole animation), otherwise resets gravity each frame (`ResetGravityDuring`) and zeroes Y (`NoY`). Exit: `Force_Remove(ExitAceleration)`.

Fields: `Direction` (Vector3Reference, forward), `UseInputAxis`, `Force` (2), `m_Time` (0), `EnterAceleration` (5), `ExitAceleration` (5), `ResetGravity` (true), `ResetGravityDuring` (true), `InterruptJumpHeight` (true), `NoY`, `stateMultipliers` (`StateMultiplier`: `ID`, `Multiplier`).

### ModifierIndexByState — "Mode Index by State"
`stateMultipliers` array of (`state`, `Index`): first row matching the active State sets `AbilityIndex`. Use for "same button, different attack when swimming/flying".

### ModifierInputAxis — "Input Axis"
`axisAbilities` list of `AxisAbility` (`Name`, `Direction` Vector3, `Ability`): picks the entry whose `Direction` is closest (squared distance) to `animal.RawInputAxis` (x = right, z = forward). Default: one entry `(0,0,0) → 1` (= neutral). Logs "Input Axis Mode Modifier Set Index to [Name - n]".

### ModifierByCondition — "Mode Index by Condition"
`conditions` array of `IndexByConditions` (`condition` Conditions2, `UseModifier`, `Index` or nested `modifier`). First true condition either sets the index or delegates `OnModeEnter` (and, on exit, `OnModeExit`) to the nested modifier.

### MAttackAligner — "Attack Aligner"
Enter: `Physics.OverlapSphere(animal.Center, FindRadius, Layer)`, ignores its own hierarchy, picks the collider whose **transform position** is nearest, and rotates to look at it over `AlignTime`. Fields: `FindRadius` (5), `AlignTime` (0.15), `Layer` (LayerReference, **-1 = Everything**). Set `Layer` to your character/enemy layer; with Everything the ground or props can be "nearest". For target-aware alignment with distance keeping, use `ModeAligner2`.

### MDirectionalDamage — "Directional Damage"
Enter: reads `IMDamage.HitDirection` from `animal.GetComponent<IMDamage>()` (the `MDamageable` **must be on the same GameObject as MAnimal**), projects it on the ground plane and sets the hit-reaction ability index. Zero direction ⇒ index untouched.

| Field | Default | Used by |
|---|---|---|
| `hitDirection` | `SixSides` | `TwoSides`, `FourSides`, `SixSides` |
| `Left` / `Right` | 1 / 2 | all |
| `FrontLeft` / `FrontRight` / `BackRight` / `BackLeft` | 3 / 4 / 5 / 6 | SixSides (60° sectors) |
| `Front` / `Back` | 3 / 4 | FourSides (90° sectors) |
| `debug` | false | Draws the sector rays and the hit ray for 3 s |

Put it on the **Damage** Mode (ID 3) whose abilities are the hit reactions; `MDamageable`'s default reaction is a `ModeReaction` playing Mode `Damage`. All three modes map a hit from the left to `Left` and from the right to `Right`. Verify sides with `debug` on; if reactions play mirrored, swap the `Left`/`Right` values on the asset.

## ModeAligner2 (component, `Malbers/Animal Controller/Mode Aligner2`)

Aligns (rotate + optionally move to a distance) toward the closest valid target when a listed Mode starts. Listens to `animal.OnModeStart`; any new Mode stops a running alignment.

| Field | Default | Notes |
|---|---|---|
| `animal` | | Required |
| `Tags` (`MTags`) | | Targets are GameObjects carrying these Malbers `Tag`s |
| `selfRadius` | 0.5 | Own radius used to keep distance |
| `searchDistance` | 10 | |
| `GlobalConditions` (Conditions2) | | Evaluated on each candidate target |
| `aligners` (`List<AlignData>`) | | Per Mode rules |
| `AlignCurve`, `debugColor`, `debug` | | |

`AlignData`: `name`, `mode` (ModeID), `active`, `include` + `specificAbilities` (List<IntReference>; empty = any ability), `conditions` (Conditions2 on the target), `additiveRadius`, `PriorityAngle` (90), `delay`, `angleOffset`, `AlignTime` (0.3), `UseRadius` (true: move to stop distance), `IgnoreClose` (true: only rotate when already close — good for quadrupeds), `AlignCurve`, `debugColor`.

If the target implements `IStopDistance` (every `IAITarget` does, e.g. an AI Target component, and the `Aligner` utility), its `StopDistance()` and center replace the radius. Public: `Align()`, `StopAlign()`.

`MModeAlign` (`Mode Align [Obsolete]`) is the older version (`modes`, `ExcludeAbilities`, `ignoreStates`, `KeepCurrentTarget`, `Tags`, `Layer`, `SearchRadius`, `Distance`, `AlignTime`, `Delay`) — use `ModeAligner2` for new work.

## ModeSequence (component, `Malbers/Animal Controller/Mode Sequence`)

Plays a list of Modes back to back (cutscene-like).

| Field | Notes |
|---|---|
| `animal` | Required |
| `disableControl` (true) | `animal.Lock(true)` while playing |
| `PlayOnStart` | Otherwise call `PlaySequence()` |
| `sequence` (`List<int>`) | Combined values `ModeID*1000 + Ability`; a value under 1000 is a bare Mode ID (random ability) |

Each step uses `Mode_TryActivate`; the next step plays one frame after `OnModeEnd` (starting a Mode inside the Mode End callback is not safe). A failed step logs `The current Mode sequence {n} cannot be played.` and ends the sequence. The ability part is `value % 1000` (e.g. `4030` → Mode 4 ability 30, `1105` → Mode 1 ability 105).
