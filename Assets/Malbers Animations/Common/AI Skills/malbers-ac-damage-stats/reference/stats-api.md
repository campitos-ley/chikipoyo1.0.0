# Stats API reference

Source: `Assets/Malbers Animations/Common/Scripts/Stats/` (asmdef `MalbersAnimations`, auto-referenced, so your own scripts can use it). Namespace `MalbersAnimations` unless noted.

## Stats (component)

`[AddComponentMenu("Malbers/Stats/Stats Manager")] public class Stats : MonoBehaviour, IAnimatorListener, IRestart`

| Member | Notes |
|---|---|
| `public List<Stat> stats` | Authored list (serialized). Only code that *authors* stats touches the concrete `Stat` |
| `Dictionary<int, IMStat> Stats_Dictionary()` | Runtime lookup by `StatID.ID`. Null until `Initialize()` |
| `IMStat PinnedStat` | `[NonSerialized]`. Overwritten by **every** `Stat_Get` call |
| `virtual void Initialize()` | Builds the dictionary through `WrapStat`. Called in `Awake`, and lazily by `Stat_Get` |
| `protected virtual IMStat WrapStat(Stat stat)` | Extension seam: subclass `Stats` and return your own `IMStat` wrapper (e.g. a network-synced stat). Default returns the Stat itself |
| `virtual void Restart()` | `IRestart`. Unlinks parent, sets every Stat `Active = true`, `ResetValue()`, relinks. Called by the respawners |
| `IMStat Stat_Get(StatID / int / string / IntVar)` | Also stores `PinnedStat`. Returns null when missing |
| `bool TryGetValue(int id, out IMStat)` | Does not touch `PinnedStat` |
| `Stat_SetValue(id, float)`, `Stat_ModifyValue(id, float)`, `Stat_ModifyValue(id, float, StatOption)` | StatID, int and string overloads (the StatOption one: StatID and string) |
| `Stat_Reset_to_Max(StatID)`, `Stat_Reset_to_Min(StatID)` | |
| `Stat_Enable(StatID)`, `Stat_Disable(StatID)` | Active on/off |
| `Stat_Regenerate_On/Off`, `Stat_Degenerate_On/Off` | StatID or int |
| `Stat_Can_Regenerate_On/Off`, `Stat_Can_Degenerate_On/Off` | StatID |
| `Stat_Immune_Activate(StatID)`, `Stat_Immune_Deactivate(StatID)` | |
| `Stats_Update()`, `Stats_Update(StatID/int)` | Re-apply value, restart regen/degen |
| Getters for conditions | `Stat_GetValue`, `Stat_GetMax`, `Stat_GetMin` (StatID or string name), `Stat_GetNormalized`, `Stat_GetMultiplier`, `Stat_Empty`, `Stat_Full`, `Stat_IsBelow(id, v)`, `Stat_IsAbove(id, v)`, `Stat_IsRegenerating`, `Stat_IsDegenerating` (StatID). A missing Stat returns 0 / false |
| Pinned (UnityEvent friendly) | `Stat_Pin(StatID/string/int)`, then `Stat_Pin_ModifyValue(float)` / `(FloatVar)`, `Stat_Pin_ModifyValue(float value, float time)`, `Stat_Pin_ModifyValue_1Sec`, `Stat_Pin_ModifyValue(float, int ticks, float timeBetweenTicks)`, `Stat_Pin_SetValue`, `Stat_Pin_SetMult(float)` / `(FloatVar)`, `Stat_Pin_ModifyMaxValue`, `Stat_Pin_SetMaxValue`, `Stat_Pin_Modify_RegenRate`, `Stat_Pin_Degenerate(bool)`, `Stat_Pin_Regenerate(bool)`, `Stat_Pin_DegenerateOn(rate)`, `Stat_Pin_RegenerateOn(rate)`, `Stat_Pin_SetInmune(bool)`, `Stat_Pin_Enable(bool)`, `Stat_Pin_CleanCoroutines()`. All are null-safe except `Stat_Pin_SetValue`, which throws when nothing is pinned |
| Parent Link | `Stats ParentStats`, `bool HasParentLinks`, `virtual void RefreshParentLink()`, `virtual void SetParentStats(Stats parent)` |

Every method above is `virtual`. `Stat_Get(string)` matches the StatID **asset name** and searches the runtime dictionary.

**Lifecycle:** `Awake` → `Initialize()`. `OnEnable` → `InitializeStat(this)` on each Stat (captures Default* values, applies Reset On Enable, starts regen/degen, fires `ValueEvents()` **two frames later**, fires `OnMaxValueChange`) → `RefreshParentLink()`. `OnDisable` → unlink parent, stop coroutines. A Stat with no ID logs `One of the Stats has an Empty ID` and `Initialize` stops there: **every Stat below that row is missing at runtime** (`Stat_Get` returns null for it). Two rows with the same StatID collapse into one (the last one wins).

**Component context menu (⋮):** `Create/Health`, `Create/Stamina`, `Create/Mana`, `Connect/Health to UI Events`, `Connect/Health Empty to Death State`, `Connect/Stamina to Animal Sprint`, `Connect/Stamina to UI Events`, `Connect/Mana to UI Events`. Assets are found by name: StatIDs `Health`/`Stamina`/`Mana`, StateID `Death`, MEvents `UI Health Stat`/`UI Stamina Stat`/`UI Mana Stat`.

## Stat (serializable class) — inspector

Row: active toggle · StatID · ID number · Value. Selecting a row opens `[<Name> Properties]` with a debug icon and two tabs.

**General tab**

| Label | Field | Default | Notes |
|---|---|---|---|
| Value | `value` (FloatReference) | 0 | Clamped into Min–Max by the inspector (unless Min = Max = 0) |
| Mult | `multiplier` (internal) | 1 | Multiplies every `Modify(float)` (damage *and* healing) |
| Min / Max | `minValue` / `maxValue` | 0 / 100 | Min = Max = 0 → `HasNoRange` (plain number, never Empty/Full) |
| Regeneration ▸ Can Regenerate / Regenerate / Rate / Wait | `can_Regenerate`, `regenerate`, `RegenRate`, `RegenWaitTime` | true / false / 0 / 0 | Wait = delay after a modification. Rate 0 = no regeneration even when Regenerate is on |
| Degeneration ▸ Can Degenerate / Degenerate / Rate / Wait | `can_Degenerate`, `degenerate`, `DegenRate`, `DegenWaitTime` | true / false / 0 / 0 | Regenerate and Degenerate are exclusive: turning one on turns the other off |
| Options ▸ Disable On Empty | `DisableOnEmpty` | false | At Min the Stat sets `Active = false` |
| Options ▸ Events On Enable | `InvokeEventsOnEnable` (internal) | true | Fire `ValueEvents()` (Value, Normalized, Empty, Full, Below, Above) two frames after the Stat is enabled. Off = no startup events |
| Options ▸ Round | `Round` | -1 | -1 = no rounding, 0 = integers |
| Options ▸ Reset On Enable | `resetOnEnable` (`Stat.ResetOnEnable`: None, ResetToMin, ResetToMax) | None | Also the target of `ResetValue()`, `Restart()`, `RestoreAll()` and the `Value/Reset` option (None → Max) |
| Options ▸ Immune Time | `ImmuneTime` | 0 | After each `Modify`, stat is immune for this many seconds |
| Options ▸ Immune | `immune` | false | |
| Options ▸ Parent Link ▸ Value / Max Value / Multiplier | `parentValue`, `parentMax`, `parentMultiplier` (`StatParentLink`: None, Additive, Override, Multiply) | None | See Parent Link |

**Events tab**: `On [X] change` (`OnValueChange`, FloatEvent), `On [X] change normalized` (`OnValueChangeNormalized`), `On [X] Max Value change` (`OnMaxValueChange`), `On [X] Active` (`OnActive`, BoolEvent), `On [X] full` (`OnStatFull`), `On [X] empty` (`OnStatEmpty`), `On [X] Regenerate` / `Degenerate` (BoolEvent), `Below` / `Above` values with a **%** toggle (`isPercent`, default on), `On [X] Below` / `On [X] Above` (fire once per crossing). `OnMinValueChange` and `OnStat` exist but are not drawn.

## IMStat (interface)

What `Stat_Get` returns. Properties: `ID`, `Name`, `Owner` (Stats; null before init), `Active`, `Value`, `MaxValue`, `MinValue`, `Multiplier`, `NormalizedValue`, `HasNoRange`, `IsFull`, `IsEmpty`, `IsImmune`, `Regenerate`, `Degenerate`, `CanRegenerate`, `CanDegenerate`, `IsRegenerating`, `IsDegenerating`, `RegenRate`, `DegenRate`, `RegenWaitTime`, `DegenWaitTime`, `ImmuneTime` (floats, read-only), `DefaultValue`, `DefaultMaxValue`, `DefaultMinValue`, `DefaultMultiplier`, `DefaultRegenRate`, `DefaultDegenRate`, all events above, `UsesParentLink`, `IsLinkedToParent`, `ParentStat`, `event Action<IMStat> OnStatChanged`.

Methods: `InitializeStat(Stats)`, `UpdateStat()`, `ValueEvents()`, `CleanRoutines()`, `SetActive(bool)`, `SetValue(float)`, `Modify(float)`, `Modify(float, StatOption)`, `Modify(float value, float time)` (smooth), `Modify(float value, int ticks, float timeBetweenTicks)`, `SetMAX`, `ModifyMAX`, `SetMIN`, `ModifyMIN`, `SetMultiplier`, `ResetValue`, `Reset_to_Max`, `Reset_to_Min`, `RestoreValue/Max/Min/Multiplier/RegenRate/DegenRate/All`, `SetRegeneration`, `SetDegeneration`, `SetCanRegenerate`, `SetCanDegenerate`, `SetRegenRate`, `SetRegenWait`, `ModifyRegenRate`, `SetDegenRate`, `SetDegenWait`, `ModifyDegenRate`, `SetImmune`, `SetImmuneTime`, `RegenerateOverTime(float)`, `Is_Above(float)`, `Is_Below(float)`, `LinkParent(IMStat)`.

Semantics worth knowing:
- `SetValue` ignores the call when `!Active`, clamps (unless no range), rounds, fires `ValueEvents()` + `OnStatChanged`. It does **not** check Immune.
- `Modify(float)`: only when `!IsImmune && Active`; `Value += v * Multiplier`; restarts regen (or degen); starts the Immune timer. On a Stat whose holder has not initialized it yet (`Owner == null`) only the value changes; `Modify(value, time)` and `Modify(value, ticks, …)` do nothing there.
- `Active = true` also runs `ResetValue()` when Reset On Enable is not None, then restarts regeneration.
- `ValueEvents()` (only while Active): normalized + value events; at ≤ Min snaps to Min, fires `OnStatEmpty`, and if Disable On Empty deactivates; at ≥ Max fires `OnStatFull`; Above/Below crossings.
- Regeneration coroutine stops as soon as the stat is modified (`JustModified`) and restarts after `RegenWaitTime`.
- `MaxValue = x` (and `SetMAX`, `ModifyMAX`, the `Max Value/…` options) never lowers the current Value: a Value above the new Max stays until the next `SetValue`. Use `Stat.SetMaxValue(newMax, clampValue: true)` to clamp.
- A `Stat` created in code (`new Stat { ID = …, value = new(100) }`) is usable as is: every reference field has a default (Regen/Degen Rate 0, Max 100, Mult 1). Add it to `stats.stats` before `Awake`, or call `stats.Initialize()` and then `InitializeStat(stats)` on it.

## Max Value modifiers (code only, on `Stat`)

Stackable, per-source bonuses to Max (level ups, buffs, equipment) that do not overwrite each other and survive disable/enable. They live on the concrete `Stat`, **not** on `IMStat`: `if (stats.Stat_Get(id) is Stat s) s.SetMaxModifier(this, 20);` (or `stats.stats.Find(x => x.ID == id)`).

| Member | Notes |
|---|---|
| `void SetMaxModifier(object source, float amount, bool clampValue = true)` | Adds or **replaces** the additive bonus of `source` (any object used as key). `amount` 0 removes it. Max changes by the delta; raising it restarts regeneration; `clampValue` lowers the Value when the Max drops below it |
| `void RemoveMaxModifier(object source, bool clampValue = true)` | Same as amount 0 |
| `float GetMaxModifier(object source)` | 0 when the source has none |
| `float MaxModifierTotal` | Sum of every active modifier |
| `float DefaultMaxValue` | Base Max, captured on the **first** initialize only (bonuses never fold into it) |
| `void SetDefaultMax(float baseMax, bool clampValue = false)` | New base Max; applies `baseMax + MaxModifierTotal` |
| `void SetMaxValue(float newMax, bool clampValue)` | Plain set with optional clamp of the Value |
| `RestoreMax()` / option `Max Value/Default` | Back to `DefaultMaxValue + MaxModifierTotal` |

Modifiers are runtime-only (not serialized) and are not cleared by `Stats.Restart()`: a respawn refills the Stat to the boosted Max. `Max Value/Set` and `Max Value/Modify` write the Max directly and ignore the modifier bookkeeping, so do not mix them with modifiers on the same Stat.

## StatOption (enum, inspector names)

`None`, `AddValue` "Value/Add[+]", `SetValue` "Value/Set", `SubstractValue` "Value/Substract[-]", `ModifyMaxValue` "Max Value/Modify", `SetMaxValue` "Max Value/Set", `Degenerate` "Degenerate/Value" (sets DegenRate and starts), `DegenerateOff` "Degenerate/Stop", `Regenerate` "Regenerate/Value", `RegenerateOff` "Regenerate/Stop", `Reset` "Value/Reset", `ReduceByPercent` "Value/Reduce by percent" (of Max), `IncreaseByPercent` "Value/Increase by percent", `Multiplier` "Multiplier/Set", `ResetToMax` "Value/Reset to Max", `ResetToMin` "Value/Reset to Min", `Enable`, `Inmune`, `RegenerateOn` "Regenerate/Start", `DegenerateOn` "Degenerate/Start", `RestoreRegeneration` "Regenerate/Default", `RestoreDegeneration` "Degenerate/Default", `RestoreValue` "Value/Default", `RestoreMax` "Max Value/Default", `RestoreMin` "Min Value/Default", `RestoreMultiplier` "Multiplier/Default", `MultiplierModify` "Multiplier/Modify".

Add/Substract/Percent options go through `Modify` (Multiplier, Immune, Active apply). `Enable`/`Inmune` read the modifier's `enable` bool instead of the value.

## StatModifier (struct) — "Target / Value / Sources"

The payload of every damager, reaction and processor.

| Field | Label | Notes |
|---|---|---|
| `StatID ID` | Target | Stat to change on the target |
| `StatOption modify` | (option popup) | |
| `StatValueFrom from` | Use Value / Use Sources | |
| `FloatReference MinValue, MaxValue` | Min / Max (or Value) | Random.Range(Min, Max) per hit |
| `BoolReference enable` | | For `Enable`/`Inmune` |
| `Stats SourceStats` | Stats slot next to *Source* | Empty = the caller's Stats (damager Owner, item wielder) |
| `List<StatSource> sources` | Source | Expression evaluated **top to bottom, no precedence**: each row has `op` (`+ - x / +% -% « »` = Add, Substract, Multiply, Divide, AddPercent, SubstractPercent, ClampMin, ClampMax), `from` (Value range or Stat), `Stat`, `part` (Value, Min Value, Max Value, Random [Min-Max], Normalized) |
| `StatID Base`, `StatValuePart part` | LEGACY | Single source stat from older assets; migrated into `sources` by the inspector |

Methods: `Resolve(Stats sourceStats)` (bakes the expression into Min = Max), `ModifyStat(Stats target, Stats source = null)` (false when target null/disabled or ID null), `ModifyStat(IMStat, float baseValue)`, `GetValue()`, `GetValue(float normalized)`, `GetValue(Stats)`, `GetSourceValue(Stats)`, `ValidateSourceStats(Stats)`, `SourceExpression`, `IsNull`, `Valid`, `HasSources`, `SourceStat`. Constructors: `StatModifier(StatModifier)`, `StatModifier(StatID id, float value)` (SubstractValue). Setting `.Value` sets Min = Max and switches `from` to Use Value.

`ModifyStat(IMStat, …)` refuses Add/Set/Substract when the target is Immune.

## Parent Link

A Stat can follow the **same StatID** on the closest `Stats` *above* it in the hierarchy (never itself), e.g. a sword with its own `[Attack 20]` held by a character with `[Attack 30]`:

| Link | Result while parented |
|---|---|
| Additive | own + parent (50) |
| Override | parent (30) |
| Multiply | own × parent |

- Relinks on `OnTransformParentChanged` and `OnEnable`, unlinks on `OnDisable`, so equip / holster / drop update it; `Instantiate(prefab, parent)` is covered by OnEnable.
- Set per number in the Stat's **Options ▸ Parent Link (On Parent Change)**: *Value*, *Max Value*, *Multiplier*. The parent Stats needs a Stat with the same ID, otherwise nothing links.
- Live: the child listens to `OnStatChanged` of the parent. Apply order Multiplier → Max → Value; removal reversed. The contribution is tracked, so local changes made while linked (wear, upgrades) survive unlinking.
- The linked Value is still clamped into the child's Min–Max and rounded (unless the Stat has no range), and what is remembered is the amount really applied: `[Attack 20]` + parent 10 with Max 25 reads 25 and returns to 20 on unlink. Link *Max Value* too, or use a no-range Stat (Min = Max = 0), when the sum must not be clipped.
- The link is applied even when the child Stat is inactive.
- `Stats.Restart()` unlinks, resets the own values and links again.
- Do not also add the character's value in a damage Source expression: it would count twice.
- From code: `stats.RefreshParentLink()` after changing the hierarchy in a way Unity does not report, `stats.SetParentStats(other)` to link to a Stats that is not a parent, `SetParentStats(null)` to unlink. Read `IMStat.IsLinkedToParent` / `ParentStat`.
- Debug message on the child Stat: `Linked to Parent [<owner>]` / `Unlinked from Parent`.

## Other Stat tools

| Tool | Menu | Use |
|---|---|---|
| `ModifyStat` | `Malbers/Stats/Stats Modifier` | `List<StatModifier> modifiers`; `Modify()`, `Modify(GameObject/Component target)`, `Modify(int index)`, `SetStats(...)` |
| `ModifyStatSO` (ns `MalbersAnimations.Controller.Reactions`) | `Create ▸ Malbers Animations ▸ Modifier ▸ Stat` | Asset with modifiers; `Modify(Stats / Component / GameObject / Transform / GameObjectVar / TransformVar)` finds Stats in the root. Samples in `Common/Assets/Stats/` |
| `StatRandomizer` (same ns) | `Create ▸ Malbers Animations ▸ Modifier ▸ Stat Randomizer` | `Randomize(Stats)`; flags Value, Multiplier, MinValue, MaxValue, RegenerationRate… |
| `StatReaction` (ns `MalbersAnimations.Reactions`) | Reaction `Malbers/Stats/Stat Modify` | `List<StatModifier> modifiers`, ReactionType `Stats` |
| `StatEnableReaction` | Reaction `Malbers/Stats/Stat (Enable-Disable)` | `IDPair<StatID,bool>[] stats` |
| `C_Stats2` | Condition `General/Stats` | `StatCondition`: HasStat, Enabled, Full, Empty, Regenerating, Degenerating, Inmune, Value, ValueNormalized, MaxValue, MinValue + comparer + value |
| `RuntimeStats` (ns `MalbersAnimations.Scriptables`) | `Create ▸ Malbers Animations ▸ Collections ▸ Runtime Stats Set` | Set of `Stats`; `Item_Add/Item_Remove(GameObject)`, `ItemAdd/ItemRemove(Component)`, `Item_GetClosest`, `OnItemAdded/OnItemRemoved` |
| `SetStatTask` | `Create ▸ Malbers Animations ▸ Pluggable AI ▸ Tasks ▸ Set Stat` | AI brain task on self or target |
| `CheckStatDecision` | `Create ▸ Malbers Animations ▸ Pluggable AI ▸ Decision ▸ Check Stat` | AI brain decision on self or target: Compare, CompareNormalized, IsInmune, Regenerating, Degenerating, IsEmpty, IsFull, IsActive, ValueChanged, ValueReduced, ValueIncreased (the last three compare with the value the Stat had when the decision started, stored per AI). See `malbers-ac-ai` |
| `StatID` | `Create ▸ Malbers Animations ▸ ID ▸ Stat` | Shipped: Air, Attack, Burn, Chamber, Charge, Defense, Durability, Health (1), Hunger, Mana, Noise, Spread, Stamina (2), Thirst in `Common/Scriptable Assets/IDs/StatID/` |

## Super Item damage stats (summary)

The Super Item `Damager/Do Damage (Attack Stat)` processor builds its damage from a `StatModifier` (`damage`) whose default is Target `Health`, `Value/Substract[-]`, *Use Sources* = `[Attack]`. Upgrades and buffs therefore work by changing an `[Attack]` Stat (Stat Modify reactions, Parent Link, Max modifiers) instead of editing processor numbers.

| Where the `[Attack]` lives | Setup |
|---|---|
| On the character | Leave the modifier's Stats slot (**Source Stats**) empty: on equip the processor takes the wielder's `Stats`, and releases it on unequip. The character needs an `[Attack]` Stat, otherwise the term reads 0 |
| On the item | Add a `Stats` component next to the `SuperItem` with an `[Attack]` Stat (Min = Max = 0 for a plain number) and assign it as Source Stats |
| Both | Item `[Attack]` with Parent Link *Value* = Additive (item + character while held), read from the item's Stats. Do not also add the character's Stat in the expression |

- Several Do Damage processors on one Action stack into a single hit (same Target + Option are summed; another Target Stat becomes an extra hit).
- Item hits are never *Pure Damage*; critical, miss, element, hit reaction and the victim's profile come from their own processors (`Damager/Critical`, `Damager/Can Miss`, `Damager/Add Element`, `Damager/Override Hit Reaction`, `Damager/Override Target Damageable Profile`), not from `MDamager` fields.
- Item processors look for the concrete `MDamageable` on what they hit; a custom `IMDamage` implementation is only hit by `MDamager` components.
- The optional `Stats` next to a `SuperItem` (`SuperItem.Stats`, `SuperItem.Stat_Get(StatID)`) also holds the item's `Chamber` and `Charge` Stats.
- Projectile items: *Pass Attack Stat* on the Projectile Fire processor sends the resolved value to the projectile, which keeps its own Target Stat when the processor's Target is empty. A projectile prefab with **Keep Values** on ignores it.

Details: `malbers-ac-super-item`.
