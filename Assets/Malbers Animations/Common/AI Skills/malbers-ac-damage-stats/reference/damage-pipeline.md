# Damage pipeline reference

Source: `Assets/Malbers Animations/Common/Scripts/Damage/`, `Stats/IMDamage.cs`, `Animal Controller/Behaviours/`, `Animal Controller/Modes/MDirectionalDamage.cs`.

## Interfaces (`Stats/IMDamage.cs`, namespace `MalbersAnimations`)

```csharp
public interface IMDamage : ISurface   // ISurface: SurfaceID Surface { get; }
{
    Vector3 HitDirection { get; set; }
    Vector3 HitPosition { get; }
    Transform Transform { get; }
    GameObject Damager { get; set; }      // last attacker
    GameObject Damagee { get; }
    IMDamage Root { get; }                // main damageable (itself when it is the main one)
    Collider HitCollider { get; set; }
    ForceMode LastForceMode { get; set; }
    void ReceiveDamage(Vector3 Direction, Vector3 Position, GameObject Damager, StatModifier stat,
                       bool IsCritical, Reaction2 custom, bool ignoreDamageeM, StatElement element, bool missed);
    void ReceiveDamage(StatID stat, float amount);   // SubstractValue, no attacker, default reaction
    bool CanReceiveDamage();
    void Profile_Set(string name);
    void Profile_Restore();
}
public interface IMDamager : IMLayer { int Index { get; } bool Active { get; set; } GameObject UserGo { get; set; } void DoDamage(bool value, int profile); }
public interface IMDamagerSet { void ActivateDamager(int ID, int profile); void DamagerAnimationStart(int hash); void DamagerAnimationEnd(int hash); }
```

`ignoreDamageeM` = *Pure Damage*. `Reaction2` (namespace `MalbersAnimations.Reactions`) is a struct; `new Reaction2()` = no custom reaction (a null `Reaction` converts to an empty one).
Implementers of `IMDamagerSet`: `MAnimal`, `SuperItemManager`, `MWeaponManager`.

## MDamageable

`[DisallowMultipleComponent] [AddComponentMenu("Malbers/Damage/MDamageable")] public class MDamageable : MonoBehaviour, IMDamage, IRestart`

Inspector tabs: **General · Profiles · Events** (Play Mode also shows *Current Profile*).

| General group | Field | Notes |
|---|---|---|
| — | `Stats stats` | Auto: `FindComponent<Stats>()` (self, parents, children) in OnEnable |
| — | `MDamageable Root` (only shown on a child) | Hit box: forwards events/damager to the main one; the Root's Can Receive Damage also gates it |
| — | `SurfaceID surface` | Picks the damager's Surface Effect. Default `Flesh` |
| Can Receive Damage | `Conditions2 canReceiveDamage` | Target = the character. Fail → `OnDamageIgnored` |
| Reactions | `Reaction2 damageReaction` | Default: Mode Reaction, ModeID `Damage`, Ability -99 (random) |
| Reactions | `Reaction2 criticalReaction` | Plays instead of the damage reaction on a critical |
| Reactions | `Reaction2 damagerReaction` | Played on the **attacker** GameObject (e.g. recoil on a shield hit) |
| Reactions | `BoolReference ignoreDamagerReaction` | Ignore the damager's Custom Reaction |
| Multipliers | `FloatReference multiplier` (1), `List<ElementMultiplier> elements` | Default profile values |
| Alignment | `AlignToDamage`, `OnlyOnMovementZero` (true), `AlignTime` (0.25), `AlignCurve`, `AlignOffset` | Turns the character toward the attacker |

Hidden: `Component character` (Reaction target; auto = the component of the Damage Reaction's type on the Stats object, else the Stats transform).

**Events** (`events`, class `DamagerEvents`): `OnReceivingDamage(float)` final value, `OnCriticalDamage`, `OnDamager(GameObject)`, `OnElementDamage(int elementID)`, `OnStatEmpty(int statID)`, `OnDamageIgnored(GameObject)`, `OnDamageMissed(GameObject)`, `OnProfileDefaultEnter`, `OnProfileDefaultExit`. Hit boxes fire them on themselves **and** on the Root.

**C# events** (code subscribers, no inspector wiring): `event DamageDelegate DamageReceiving` (before the Stat is modified) and `DamageReceived` (after it), with `delegate void DamageDelegate(MDamageable damageable, in DamageData damageData)`. Raised on the hit box and on its Root (there `damageable` is the Root). Not raised for ignored or missed hits. `damageData.Damage` is the final value (element and profile multipliers applied, before the Stat's own Mult).

```csharp
void OnEnable()  => damageable.DamageReceived += OnDamaged;
void OnDisable() => damageable.DamageReceived -= OnDamaged;
void OnDamaged(MDamageable d, in DamageData data) { /* data.Damager, data.Damage, data.critical, data.Element */ }
```

**Runtime data:** `DamageData LastDamage` (Damager, Damagee, `stat`, `Damage` final value, `Direction`, `HitPosition`, `critical`, `Pure`, `Missed`, `Element`, `reaction`), `MDamageableProfile Default`, `CurrentProfile`, `bool IsOnDefaultProfile`, `bool TryGetProfile(string name, out MDamageableProfile profile)`.

`Restart()` (`IRestart`, called by the respawners): clears buffered damage, restores the Default profile and sets `enabled = true`. Skipped when the component was disabled in the Inspector before `Awake`.

### ReceiveDamage order (the 9-argument method)

1. `!enabled` → return silently (a disabled MDamageable is immortal).
2. `!CanReceiveDamage()` → `OnDamageIgnored(damager)` → return.
3. Store `HitDirection`, `HitPosition`, `Damager`. A hit box also copies them, plus its `HitCollider` and `LastForceMode`, to the Root, so components that read the main damageable (Ragdoll Death, Directional Damage) see this hit.
4. `missed` → `LastDamage` (Missed = true), `OnDamageMissed` → return (no reaction, no stat change).
5. **Reactions:** `damagerReaction` on the attacker; critical → `criticalReaction`; else damager Custom Reaction (if valid and not ignored); else `damageReaction`.
6. Element: if not pure and the element is in the current profile's list, `value *= M` and `OnElementDamage(elementID)`.
7. If not pure: `value *= CurrentProfile.Multiplier`.
8. `LastDamage` stored with the final value (also on the Root); `OnCriticalDamage` if critical.
9. `OnReceivingDamage(value)`, `OnDamager(attacker)`, C# `DamageReceiving`.
10. `damage.ModifyStat(stats)` → `Stat.Modify(value, option)` (Stat Mult, Immune, Active). Then `Stat_Get(ID).IsEmpty` → `OnStatEmpty(statID)`. A missing Stat (or no `Stats`) modifies nothing and logs a warning once per Stat ID.
11. C# `DamageReceived`.
12. Align to damage.

Simplified overloads: `ReceiveDamage(StatID, float)`, `ReceiveDamage(StatID, float, StatOption)`, `ReceiveDamage(Vector3 dir, GameObject damager, StatID, float, StatOption = SubstractValue, bool isCritical = false, Reaction customReaction = null, bool pureDamage = false, StatElement element = null)`, `ReceiveDamage(Vector3, GameObject, StatID, float, bool, Reaction, bool)`, `ReceiveDamage(Vector3, GameObject, StatModifier, bool, Reaction, bool)`.

### Buffered hits (PrepareDamage)

Used by Super Item processors so several processors combine into one hit. Each call fills `PreDamage` and schedules `ApplyPreparedDamage()` for the **next frame** (call it yourself to apply now).

| Overload | Adds |
|---|---|
| `PrepareDamage(Vector3 dir, Vector3 hitPos)` | Direction / point |
| `PrepareDamage(GameObject damager)` | Attacker |
| `PrepareDamage(Reaction2 custom)` | Custom reaction |
| `PrepareDamage(StatModifier, bool pure)` | Damage; same Target+Option sums, other Stats applied as extra hits |
| `PrepareDamage(bool critical, float mult)` | Critical (scales everything accumulated) |
| `PrepareDamage(bool missed)` | Miss |
| `PrepareDamage(ElementMultiplier)` | Element |
| `PrepareDamage(MDamageableProfile)` / `PrepareDamage(string profileName)` | Resolve **this hit only** with another profile (e.g. Guard Break vs Block); the previous profile returns afterwards |

### Profiles (`MDamageableProfile`)

Fields: `name`, `surface`, `multiplier`, `AlignToDamage`, `ignoreDamagerReaction`, `damageReaction`, `criticalReaction`, `damagerReaction`, `elements`, `canReceiveDamage`, `Events` toggle → `OnProfileEnter` / `OnProfileExit`. New rows are seeded as "New Damage Profile" (Multiplier 1, Align on). The Default profile is built in `Start()` from the General tab.

A profile can also live in an asset: `MDamageableProfileVar` (`Create ▸ Malbers Animations ▸ Damageable Profile`; field `value`, method `Apply(MDamageable)`), handy to share one Block or Armored profile between characters.

Switch with: `Profile_Set(string)` (empty or `"default"` restores), `Profile_Set(MDamageableProfile)`, `Profile_Restore()`, the reaction `Malbers/Damage/Damageable Set Profile` (`MDamageableReaction`: `RestoreDefault`, `Profile`), or the StateMachineBehaviour `DamageableBehaviour` (list of `Profile` name + `ProfileActivation` normalized range; restores Default at the end). Profile names are matched exactly.

## MDamager (abstract base, namespace `MalbersAnimations.Controller`)

`public abstract class MDamager : MonoBehaviour, IMDamager, IInteractor`. Shared inspector sections:

| Label | Field | Default / notes |
|---|---|---|
| Active (+ debug icon) | `m_Active` | Attack Triggers reset it to false |
| Index | `index` | 1. Matched by `ActivateDamager(ID)` |
| Hit Layer | `m_hitLayer` (LayerReference) | New damagers use the shared `Hit Layer` LayerVar. Context item *Get Layer from Root* copies Layer + Trigger Interaction from the `IMLayer` component (e.g. `Aim`) on the Owner or root, as a constant |
| Tags | `Tags` (MTags) | Only hit objects with these Malbers Tags |
| Prevent Duplicate Damage | `preventDuplicateDamage` | Used by `MAttackTrigger` (each character, keyed on its Root Damageable, is hit once per trigger activation) and `MMelee`. Projectiles and explosions ignore it |
| Trigger Interaction | `triggerInteraction` | Ignore |
| Attack Direction | `AttackDirection` | false = owner forward; true = from the centre of the attack trigger to the centre of the collider it hit |
| Don't hit Owner / Owner | `dontHitOwner` (true), `owner` | `UserGo`. Context item *Find Owner* |
| Don't hit Allies | `dontHitAllies` (false) | Skips targets that share **any** Malbers Tag with the Owner. Reads the Owner's `Tags` component and the closest `Tags` up the target's hierarchy; an Owner without Tags has no allies. Used by attack triggers (enter and exit), projectiles and explosions |
| Stat Modifier | `statModifier` | Target stat, option, value or sources. Context item *Set Default Damage* = Subtract 10 Health |
| Pure Damage | `pureDamage` | Skip victim's profile + element multipliers |
| Element | `element` (StatElement) | |
| Critical Damage ▸ Chance [0-1] / Mult | `m_cChance` (0), `cMultiplier` (2) | |
| Miss Chance | `m_MissChance` (0) | 1 = always misses |
| Physics Force ▸ Min Force / Max Force / Force Mode | `minForce` (20), `m_Force` (50), `forceMode` (VelocityChange) | On hit rigidbodies |
| Interactions ▸ Custom Reaction / Interact / Interactor ID | `CustomReaction`, `interact` (true), `interactorID` | Custom Reaction overrides the victim's damage reaction |
| Effects ▸ Audio Source / Hit Effects / Effect Duration | `m_audio`, `hitEffects` (SurfaceEffects), `HitEffectDuration` (5) | Surface = the damageable's; with no damageable, the `ISurface` on the hit object (a `SurfaceTag` component on a prop or wall); else entry [0] of the asset |
| Stop Animator | `animator`, `AnimatorSpeed` (0.05), `AnimatorStopTime` (0.1) | Hit-stop on the attacker |
| Profiles | `List<DamagerProfile> Profiles` | Index 0 = Default (captured at Awake), 1..n = list rows |
| Events | `OnHit(Transform)`, `OnHitPosition(Vector3)`, `OnHitInteractable(int)`, `OnProfileChanged(int)`, `OnAttackMissed(GameObject)`, `OnCritical` | |

API: `Active`, `CanCauseDamage`, `Layer`, `UserGo`, `OwnerStats` (the owner's Stats, used for Source expressions), `OwnerTags`, `IsAlly(GameObject)`, `SetOwner(GameObject/Transform)`, `SetDamageMultiplier(float)` (next hit only), `CriticalChance`, `CriticalMultiplier`, `CriticalChanceReference`, `CriticalMultiplierReference`, `MissChance`, `MinForce`, `MaxForce`, `DoDamage(bool, int profile)`, `GetProfile()`, `SetDefaultProfile()`, `IsCritical`, `DamageIgnored`, `HitPosition`, `Stat_SetMaxValue/MinValue(float)`.

Critical is rolled per hit (`m_cChance > Random.value`), the Source expression is resolved against `OwnerStats`, then × `CriticalMultiplier` and × the one-shot `SetDamageMultiplier` value.

**Critical from code.** `CriticalChance` / `CriticalMultiplier` write through the underlying `FloatReference`. When the field points to a `FloatVar` asset the write lands on the asset, so every damager sharing it changes (and the asset keeps the value in the Editor). Check first:

```csharp
var chance = damager.CriticalChanceReference;      // FloatReference
if (chance.UseConstant) damager.CriticalChance = 0.5f;          // local to this damager
else { chance.UseConstant = true; chance.ConstantValue = 0.5f; } // detach from the shared asset first
```

**DamagerProfile** (`Name`, `modify` flags: Damage, Interact, Reaction, CriticalChance, Force, ElementalDamage, MissChance): `Modify(MDamager)` copies only the flagged groups. Selected by the `profile` argument of `ActivateDamager` / `AttackTriggerBehaviour.Profile`. The profile's Miss Chance value is drawn with the *CriticalChance* flag and is **not** applied by `Modify` (the `MissChance` flag has no effect): change `damager.MissChance` from code or an event when an attack needs its own miss chance.

## MAttackTrigger

`[AddComponentMenu("Malbers/Damage/Attack Trigger")] public class MAttackTrigger : MDamager`. Tabs **General · Damage · Extras · Profiles · Events**.

Extra fields: `Collider Trigger` (required), `StatModifier EnemyStatExit` (*Target Stat On Exit*), `OnAttackBegin`, `OnAttackEnd` (component enable/disable), `DebugColor`.

- `Awake`: finds Owner (`IObjectCore` parent or itself), wraps the collider in a `TriggerProxy` using the **current** Hit Layer and Tags, disables itself if not Active, stores the Default damager profile. Warning `Attack trigger <name> need a Collider`.
- `OnEnable` / `OnDisable`: turn the collider + proxy on/off, fire `OnAttackBegin` / `OnAttackEnd`, restore animator speed.
- Enter: skip owner hierarchy → skip allies (*Don't hit Allies*) → direction → `GetComponentInParent<IMDamage>()` → duplicate check (debug `Ignoring duplicate hit on [x]`) → store `HitCollider` on the damageable **before** the damage (a killing hit reads this hit's collider) → roll miss → `TryDamage` → (unless missed/ignored) interact, push rigidbody, hit-stop, Surface hit effect.
- Exit: applies *Target Stat On Exit* (e.g. remove a burn buff); owner and allies are skipped here too.
- The `TriggerProxy` of an attack trigger must stay on **Detection = Physics Trigger** (the default). *Interval Query* is for large sensor areas (lock-on, enemy search): Enter/Exit can arrive up to one interval late, so fast swings would pass through targets.

### Who switches Attack Triggers on

| Caller | Rule |
|---|---|
| `AttackTriggerBehaviour` (SMB on the attack state) | `AttackTrigger` (1 = trigger Index 1; -1 all; 0 all off), `Profile`, `AttackActivation` (0.3–0.6). Sends to every `IMDamagerSet` on the Animator GameObject |
| `AttackTriggers_Behaviour` | Same, list of windows |
| `MAnimal.ActivateDamager(ID, profile)` | Turning triggers on is ignored while the animal is asleep or disabled; `0` (all off) always runs. -1 all, 0 all off, else every trigger with that Index. Triggers collected once (`UpdateDamagerSet()`) |
| Code | `trigger.DoDamage(true, profile)` / `trigger.Active = true` |

## Other damagers

| Component | Menu | Notes |
|---|---|---|
| `MProjectile` (ns `MalbersAnimations.Weapons`) | `Malbers/Damage/Projectile` | Tabs General · Damage · Physics · Events. **Keep Values** (`m_KeepDamageValues`) off = the launcher (bow, thrower, Super Item) sets its Stat Modifier, critical and element through `PrepareDamage(StatModifier, float, float, StatElement)`; on = uses its own. Three pluggable strategies picked from a type dropdown: **On Impact** (`onImpact`: Stop In Place, Stick On Surface, Destroy, Activate RigidBody, Disable (Pool), Ricochet), **Movement** (`movement`: Flying, Rolling, Homing) and **Rotation** (`rotationBehaviour`: Follow Trajectory, Random, Axis). `Life` (10), `LifeImpact` (0). Damage goes through `TryDamage` on the `IMDamage` found in the hit collider's parents; owner and allies are skipped. A projectile without a pool is destroyed instead of disabled. Stuck projectiles are parented under a runtime `Link` marked with `HierarchyLink`; if you write code that walks a character's bones (closest bone, tag search, IK target discovery), skip `HierarchyLink` subtrees or you will pick up stuck arrows. Sticking destroys the projectile's Rigidbody (a Rigidbody would keep the arrow pinned in world space instead of following a moving parent) and it is rebuilt on fire, pool return or when the surface is lost |
| `MExplosion` | `Malbers/Damage/Explosion Force` | Tabs General · Damage · Extras · Events. `Explode()` (or `ExplodeOnStart`, label *On Start*), `radius` 10, `upwardsModifier`, `life` 10 (the GameObject is destroyed that long after exploding), `blockingLayer` (must not include the hit layer), `DamageCurve` (damage and force scaled by distance / radius), `OnExplode`. One hit per character; honours *Don't hit Owner* and *Don't hit Allies*; checks at most `ColliderSize` (50) colliders. A hit effect that carries an `MDamager` inherits the owner, layer (as a local constant) and trigger interaction of the damager that spawned it |
| `MProjectileThrower` | `Malbers/Damage/Projectile Thrower` | Fires and pools projectiles. C# events `OnProjectileGetFromPool` / `OnProjectileReturnToPool` (`PooledProjectileDelegate(MProjectileThrower sender, GameObject projectile)`) to reset your own per-projectile state |
| `MMelee` / `MShootable` (Weapons) | `Malbers/Weapons/Melee Weapon (Legacy)`, `Malbers/Weapons/Shootable (Legacy)` | Legacy weapon system on `MDamager` (new work: Super Item) |
| `MMagicParticleTriggers` | `Malbers/Damage/Magic Particle Triggers` | Particle collisions as damage |
| Super Item processors | Item Action ▸ processors `Damager/...` | Buffer the hit with `PrepareDamage` on the concrete `MDamageable`. See [stats-api.md](stats-api.md) (Attack Stat) and `malbers-ac-super-item` |

## Elements and criticals

- `StatElement : IDs` (`Create ▸ Malbers Animations ▸ ID ▸ Element`, has a `color`). Shipped: Air, Electric, Fire, Ice, Magic, Nature, Poison, Rock, Water.
- `ElementMultiplier { StatElement element; FloatReference multiplier; }` inspector shows *element* + **M**. >1 weak, <1 resistant, 0 no stat change.
- Elements live per profile, so a Block profile can resist Fire differently.

## Directional hit reactions

`MDirectionalDamage : ModeModifier` (`Create ▸ Malbers Animations ▸ Modifier ▸ Mode ▸ Directional Damage`; shipped `Common/Assets/Modifiers/Damage 2 Sides`, `Damage 4 Sides`, `Damage 6 Sides`). Assign it as the **Damage** Mode's modifier; on Mode enter it reads `animal.GetComponent<IMDamage>().HitDirection` and sets `mode.AbilityIndex`:

| `hitDirection` | Ability fields (defaults) |
|---|---|
| TwoSides | Left 1, Right 2 |
| FourSides | Front 3, Back 4, Left 1, Right 2 |
| SixSides (default) | FrontRight 4, Right 2, BackRight 5, FrontLeft 3, Left 1, BackLeft 6 |

`debug` draws the sectors. HitDirection zero → the modifier leaves the ability alone. Mode setup: `malbers-ac-modes`.

## Layers

Layers created by the asset on import: **Animal 20**, **BodyPart 15**, **Enemy 23**, **Item 30**. The shared `Hit Layer` LayerVar (`Common/Scriptable Assets/IDs/Layers/Hit Layer.asset`) = Default | Animal | Enemy | Item. Attack Trigger objects are forced to *Ignore Raycast* (2).

- Characters (player and most demo animals) sit on **Animal**; triggers and projectiles use the damager's Hit Layer as the mask.
- AI: attack triggers and `SuperItemManager.m_OverrideItemLayer` / `MWeaponManager.OverrideWeaponLayer` must include **Default + Item + Animal**. At Awake both managers copy a non-zero override onto every `IMLayer` child that is not a Super Item / weapon and not the root; `MDamager` children receive a fresh constant `LayerReference` so the shared LayerVar is never written.
- Zone2 detects Animal by default (`Layer = 1048576`).
