# IDs, Input, Animator Parameters

## ID system

All IDs derive from `MalbersAnimations.IDs : ScriptableObject` with two fields: `DisplayName` (label in the ID picker) and `ID` (int). `implicit operator int(IDs)` returns `ID` (0 when null), so an ID asset can be passed anywhere an `int` is expected.

| Class | Create menu (`Assets ▸ Create ▸ Malbers Animations ▸ ...`) | Shipped folder (`Assets/Malbers Animations/Common/Scriptable Assets/IDs/`) | Used by |
|---|---|---|---|
| `StateID` | `ID ▸ State` | `StatesID` | States, Animator `State`/`LastState` |
| `ModeID` | `ID ▸ Mode` | `ModeID` | Modes, Animator `Mode` (×1000) |
| `StanceID` | `ID ▸ Stance` | `StanceID` | Stances, Animator `Stance`/`LastStance` |
| `MAction` | `ID ▸ Action` | `Actions` | Abilities of the **Action** mode (ModeID 4) |
| `StatID` | `ID ▸ Stat` | `StatID` | Stats (see `malbers-ac-damage-stats`) |
| `SurfaceID` | `ID ▸ Surface` | `SurfaceID` | Footsteps/surfaces |
| `HolsterID` | `ID ▸ Holster` | `Holsters` | Weapons/Super Item holsters |
| `Tag` | `Tag` | `Scriptable Assets/Tags` | Malbers Tags (`Player`, `Enemy`, `Animal`, `Mount`...) on a `Tags` component |

Context menu on an ID asset: `Get ID <Hash>` and `Set Name`. The ID asset inspector has two buttons: `Set Name` (Display Name = file name) and `Find ID` (next free value for that ID type). ID pickers on components are sorted by value and have a `Create New ...` entry that creates the asset. `Tools ▸ Malbers Animations ▸ Show All IDs` opens a window listing every ID in the project — use it to pick a free number.

**Shipped values**

- States: Idle 0, Locomotion 1, Jump 2, Fall 3, Swim 4, UnderWater 5, Fly 6, Climb 7, LedgeGrab 8, Slide 9, Death 10, Glide 11, WallRun 12, Ragdoll 13, Ladder 14, WallRunVertical 15. Add-on states (`Animal Controller/0 - Addons/`): ZipLine 16, RailGrind 17. `MalbersAnimations.StateEnum` has static ints for 0–12 plus `WallRunVertical` (15).
- Modes: Attack1 1, Attack2 2, Damage 3, Action 4, Dodge 5, Attack1Air 6, PickUp 7, Dash 8, Block 9, Knock Back 10, Magic Spells 12, Parry 13, Heavy Damage 30. (The `... (Ability Status)` assets in that folder are not IDs of modes.)
- Stances: Default 0, Sneak 1, Combat 2, Wounded 3, Stand 4, Guard 5, Roll 6, Crouch 7, Smell 8, Balance 9, Against Wall Left 10, Against Wall Right 11.
- Actions (`MAction`, file prefix = id): Stun 1, Eat 2, Pet 3, Level Up 4, Talk 5, Sleep 6, Drink 7, Seat 8, Crawl Under 9, Dig 10, Lie 11, Stand 12, Push 13, Born 14, Enter Hole 15, Smell 16, Bark 17, Open Chest 18, RoarCawHowl 20, Perching 21, Shake Hand 50. Unprefixed assets: Alert 19, Vault 22, Slide 23, Poop 24, Pee 25, Shake 26, PowerUp 27, Interact 28, Groom 29, Open Door 30, Close Door 31, Neigh 32, Yes 107, No 108, Random -99.

`Int_ID` statics: `Available = 0`, `Interrupted = -2`, `Loop = -1`, `OneTime = 1`, `AllowExit = 1`.

**Rules**
- IDs are compared by **int value**, not by asset reference. Two assets with the same int are the same ID; two different ints for the "same" name are different IDs.
- The **StateID asset name** is also the Animator tag the state waits for (`MainTagHash = Animator.StringToHash(ID.name)`). Renaming the asset breaks the state's tag match.
- Duplicate Mode IDs on one animal: `Mode [i] '<name>' uses a duplicate ID (<n>). Each Mode ID must be unique. Only the first entry will be used.` Duplicate State IDs: `State [<name>] uses a duplicate ID (<n>). Only the first one will be used on fast lookups.`
- Custom IDs: use 20+ for states/modes/stances and keep them unique per type (the `Find ID` button picks the next free value).

**Generic ID containers (public, serializable)**

| Type | Use |
|---|---|
| `IDList<T> where T : IDs` | Pill-style list: `items`, `Count`, `Length`, indexer `[i]`, `HasItems`, `Contains(T)`, `Contains(int)`, `HasID(T)`, `HasID(params T[])`, `HasID_All(params T[])` |
| `IDListCheck<T> where T : IDs` | Include/exclude list: `Check(T)`, `Check(T, bool TrueIfEmpty)`, `Check(int)`, `Contains(T)` (used by Mode/State limits) |
| `IDPair<T1, T2>` | `ID` + `Value` pair for inspector tables (`new IDPair<T1,T2>(id, value)`) |

## Input wiring

MAnimal never reads devices. It talks to one `IInputSource` found on the character (`Awake` / `UpdateInputSource`):

```
IInputSource: Enable(bool), MoveCharacter, GetInput(string), EnableInput(string), DisableInput(string),
              SetInput(string, bool), ConnectInput(string, UnityAction<bool>), DisconnectInput(...),
              ResetInput(string), OnMoveAxis, MoveAxis, PlayerInput(IInputSource), transform
```

1. **Movement**: the input component calls `ICharacterMove.SetInputAxis(Vector3)` on the character (x = horizontal, y = up/down, z = forward).
2. **Buttons**: on enable MAnimal calls `ConnectInput(State.Input, ...)`, `ConnectInput(Mode.Input, ...)` (plus each Ability's own input) and `ConnectInput(Stance.Input, ...)`. The input source matches rows **by name** (trimmed, case sensitive) and adds the listener to that row's `OnInputChanged`. States also connect `ExitInput`.
3. **Other buttons** (Sprint, SpeedUp, SpeedDown, Strafe, Interact → `Zone_Activate`) are plain UnityEvents on the input row calling MAnimal methods; `MInputLink` context menu `Auto Connect All` wires them (plus the LockOn / LockNextTarget rows; each row also has its own `Connect/'<row>' -> ...` item, and the Pause row only has that one).
4. After swapping/adding the input component at runtime call `animal.ResetInputSource()` (safe to call repeatedly: it disconnects before connecting).

Built-in state inputs: Jump / JumpBasic / LedgeGrab → `Jump`, Fly → `Fly`, Glide → `Glide`, WallRunVertical → `Sprint`. Modes use the names set in their `Input` field (demo prefabs: `Attack1`, `Attack2`, `Action`...).

| Component | Menu | Notes |
|---|---|---|
| `MInputLink` (`MalbersAnimations.InputSystem`, asmdef `MalbersAnimations.InputSystem`) | `Input/MInput Link [New Input System]` | Unity Input System (`ENABLE_INPUT_SYSTEM`). Needs a `PlayerInput` (`playerInput`, or found through `playerInputReference`) and an `InputActionAsset` (`InputActions`). Button rows live in `m_MapButtons` (one `MInputActionMap` per action map, `buttons` = `MInputAction` rows: `name`, `reference`, `interaction`). `MInputInteraction { Press, Down, Up, LongPress, DoubleTap, Toggle, Float, Vector2 }`. Press **Find Buttons** after assigning the asset. `SwitchActionMap(string)` changes map. Rows are resolved at runtime inside the **Player Input's** actions (by action id), so the rows must come from the same Input Actions asset the `PlayerInput` uses. Per row `Block Over UI` (`blockOverUI`, default on): Mouse/Touch/Pen presses that start over an interactable UI element are ignored (keyboard and gamepad never are); `MInputLink.IsPointerOverInteractableUI(InputControl)` is the public static test. `Reset Player Input On Enable` (`resetPlayerInputOnEnable`, default on) disables/re-enables the Player Input when the link is enabled — turn it off when handing a running Player Input to another character (character swap, local multiplayer) |
| `MInputPlayerManager` | `Malbers/Input/MInput Player Manager` | Local multiplayer helper next to Unity's `PlayerInputManager` (required): `players`, `SpawnPoints`, `OnPlayerJoined` / `OnPlayerLeft` |
| `MalbersInput` (`MalbersAnimations`) | `Malbers/Input/Malbers Input` | Legacy Input Manager: axes `Horizontal`, `Vertical`, `UpDown` + `InputRow` buttons (`name`, `type` Input/Key, `input`, `key`, `GetPressed` = `InputButton { Press, Down, Up, LongPress, DoubleTap, Toggle, Axis }`). Disabled with `Old Input System is Disabled. Malbers Input Component won't work...` when the legacy backend is off |
| `MInput` | `Malbers/Input/MInput` | Buttons-only legacy source (base of MalbersInput) |

Useful MInputLink logs: `Player Input not found. MInputLink component disabled. Make Sure you add a Player Input to the scene.` → add one with `GameObject ▸ Malbers Animations ▸ Add Player Input`. `MInputLink has no Action Maps configured...` → assign `Input Actions` and press Find Buttons. `[Connect Maps] is set to <None>...` → pick the action map.

**Gotchas**
- `IInputSource.SetInput(name, value)` on `MInputLink` sets the row value **without firing `OnInputChanged`**, so states/modes do not react. To simulate a press from code use the MAnimal API (`State_Activate_by_Input`, `Mode_TryActivate`) instead.
- Several rows can share one physical button (Press/Up/LongPress on the same action); design exits on the matching events.
- A mouse/touch input "does nothing" while the pointer is over a Button, Slider, Scroll View or any other interactable UI: that is `Block Over UI` on the row. Decorative UI (labels, panels, HUD images without click/drag handlers) does not block. Turn it off on the row only if the click must go through the UI.
- A row that never fires although the device works: its action belongs to a different Input Actions asset than the one on the `PlayerInput` (press **Find Buttons** again after changing the asset).
- `LockInput` on the animal blocks connected buttons even when the input component is enabled; `MoveCharacter = false` on the input stops movement only.
- Mounted animals receive input through the rider (`malbers-ac-riding`); AI characters have no input component (`malbers-ac-ai`).

## Animator parameter contract

Names are serialized string fields on MAnimal (Advanced tab). Hashes are built once in `Awake` (`GetHashIDs`). **Required** hashes are always written — a missing one logs Unity's `Parameter '<name>' does not exist.`; **optional** hashes become `0` when the controller lacks them and every write is skipped.

| Default name | Type | Req. | Written by / meaning |
|---|---|---|---|
| `Vertical` | float | ✔ | `VerticalSmooth` = forward input × current `MSpeed.Vertical` (1 walk, 2 trot, 3 run...) |
| `Horizontal` | float | ✔ | `HorizontalSmooth` (turn / strafe side) |
| `Movement` | bool | ✔ | `MovementDetected` |
| `Grounded` | bool | ✔ | `Grounded` |
| `State` | int | ✔ | Active `StateID.ID` |
| `StateOn` | trigger | ✔ | Fired on every state activation (also stance change and strafe toggle when the state has strafe animations) |
| `LastState` | int | ✔ | Previous state (or queued state) |
| `StateEnterStatus` | int | ✔ | `State_SetEnterStatus` — sub-variants on enter |
| `StateFloat` | float | ✔ | `State_SetFloat` — free float for states |
| `Mode` | int | ✔ | `ModeID * 1000 + AbilityIndex` (negative when mirrored); 0 = none |
| `ModeStatus` | int | ✔ | 0 Available, 1 Started, -1 Looping, -2 Interrupted |
| `ModeOn` | trigger | ✔ | Fired when a mode is prepared |
| `SpeedMultiplier` | float | opt | `MSpeed.animator` (animation speed per speed) |
| `VerticalRaw` | float | opt | Current `MSpeed.Vertical` without smoothing |
| `UpDown` | float | opt | Up/down input (fly, swim underwater) |
| `DeltaUpDown` | float | opt | Target − current up/down |
| `DeltaAngle` | float | opt | Angle to the desired direction (turn-in-place) |
| `Sprint` | bool | opt | Real sprint state |
| `StateProfile` | int | opt | Active state's profile |
| `StateExitStatus` | int | opt | `State_SetExitStatus` — exit variants |
| `StateTime` | float | opt | Normalized time of the base layer state |
| `Stance` | int | opt | Active `StanceID.ID` |
| `LastStance` | int | opt | Previous stance |
| `ModePower` | float | opt | `Mode_SetPower` (charge value) |
| `ModeLayer` | int | opt | Animator layer index where the active mode plays (0 = none) |
| `Slope` | float | opt | `SlopeNormalized` |
| `Random` | int | opt | `SetRandom` (random idle/variants) |
| `Strafe` | bool | opt | Strafe on |
| `Type` | int | opt | `animalType` (additive corrective pose), written once on enable |

Inspector helpers: **Advanced ▸ Required Animator Parameters ▸ `*`** (tooltip "Check Required Parameters") adds any missing required parameter to the controller and logs `Added to the Animator [<controller>] the <Type> Parameter [<name>]` or `Animator [<controller>] already has the <Type> Parameter: [<name>]`.

**Tags and behaviours**
- Each State's animations are tagged with the StateID asset name (plus optional Enter/Exit/TagModifier tags). A state stays `[Pending]` until its tag plays — see `creating-animal-states`.
- Mode animations live on Mode layers (never the base layer) and carry `ModeBehaviour`; at Awake MAnimal initializes every `ModeBehaviour` and warns `Please check your Animator Controller. There's no Mode Behaviors Attached to it. Re-import the Animator again` when modes exist but none are found — see `malbers-ac-modes`.
- Base-layer transitions typically use `Any State → [State == id && StateOn]`; exits use `State != id`.
