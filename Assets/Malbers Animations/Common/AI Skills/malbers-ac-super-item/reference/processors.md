# Item Processors catalogue

Every Item Action owns a `[SerializeReference] ItemProcessor[] processors` list. Add one with the red **Processor** dropdown on the Action's **Processors** tab (the menu path is the class's `[AddTypeMenu]`). Base class: `MalbersAnimations.Items.ItemProcessor` in `Common/Scripts/Super Item/Item Processor/ItemProcessor.cs`.

The dropdown is built with `UnityEditor.TypeCache`, so it lists processors from **any assembly** (your own asmdef, Assembly-CSharp, add-ons). A type is listed when it is public (or nested public), non-abstract, non-generic, `[System.Serializable]` and not a `UnityEngine.Object`. Picking one sets `execute = InitialExecute`, calls `Reset()` and then the editor-only `OnCreated`.

## The processor row (shared by every processor)

| Row control | Field | Meaning |
|---|---|---|
| Checkbox (left) | `Active` (bool, default true) | Disabled processors never execute and are skipped by the Prev Completed/Interrupted chain |
| Clock + number | `executeDelay` (float, seconds) | Delay before `Execute`. Applies to every execute path. A pending delay is cancelled when the Action is **forcefully** ended (another Action takes over, Set swap, unequip, disable), NOT on a normal release/end |
| Flags dropdown | `execute` (`ExecuteProcessor` flags) | WHEN `Execute` runs (combinable) |
| `?` | reads the class `[HelpURL]` | Opens the docs page |
| Trash | | Removes the processor |

### `ExecuteProcessor` flags (inspector names)

| Flag | Value | Runs `Execute` when |
|---|---|---|
| On Action Start | 1 | The Action starts (after every veto passed) |
| On Action Updated | 2 | Every frame while playing (or every `Update Rate (Repeat)` seconds); receives the delta |
| On Action Released | 4 | The Action's input is released (one release pass per activation) |
| On Trigger Enter | 8 | The Action's Trigger Proxy touches something (first hit per target per activation) |
| On Trigger Exit | 16 | The Trigger Proxy stops touching something |
| On Animation | 32 | A `SuperItemProcessorByAnimation` state behaviour reaches its Normalized Time for this Set/Action |
| On Prev Completed | 64 | A processor ABOVE called `ProcessorCompleted()` (Charge full, Wait elapsed, Projectile fired) |
| On Prev Interrupted | 128 | A processor ABOVE called `ProcessorInterrupted()` (Charge released early) |
| On Action End | 256 | The Action FINISHED, whatever ended it (release, duration, Mode end, takeover, interruption). Use it for teardown that must wait for the animation |

`InitialExecute` is the default flag a processor gets when created (listed per processor below as *Default*).

## Built-in processors

### Animal

| Menu | Class | Default | Key fields (inspector name = field) | Notes |
|---|---|---|---|---|
| Animal/Play Mode | `ItemProcessorMode` | On Action Start | `mode` (ModeID), `AbilityIndex` (IntReference, **-99 = random**), `AbilityStatus` (PlayOnce/Charged/ActiveByTime/Forever…), `Duration` (FloatReference 0.5), `Charge` (FloatReference), `Forced` (bool, default **false**) | Caches the Mode on Set Enter; logs `The Mode Processor cannot find the Mode X in the Animal Modes` when the character lacks it. With PlayOnce/ActiveByTime/Charged the Action does NOT stop on release — it ends on that Mode's Mode End. `Forced` uses `Mode.ForceActivate` (interrupts the playing Mode) instead of `TryActivate`. A held input re-arms the Action one frame after an unrelated Mode End. Tip: a `SuperItemID` IS a `ModeID` subclass, so the demo items plug their own Item Type asset (e.g. `Bow` = 200) in as the Mode |
| Animal/Strafe | `ItemProcessorStrafe` | On Action Start | `strafe` (bool) | Sets `Animal.Strafe`. Demo items pair one ON (start) with one OFF (end/release) |
| Animal/Align To Target | `ItemProcessorAlign` | On Action Start | `Distance` (0 = no check), `AlignTime` 0.15, `CharacterOffset`, `AlignCurve`, `AlignTarget`, `TargetOffset` 180 | Rotates the owner to face `item.Target` (executions: also rotate the target) |

### Action (flow control)

| Menu | Class | Default | Key fields | Notes |
|---|---|---|---|---|
| Action/Charge | `ItemProcessorCharge` | On Action Updated | `ChargeTime` 1, `ChargeAnimParam` "Charge", `ChargeStat` (StatID on the **item's** Stats), `ResetOn` (Action End / Action Released), `ResetOnFailed` true, events `OnChargeStart/Completed/Interrupted/Released` | Fills the Stat from Min→Max; calls `ProcessorCompleted` when full, `ProcessorInterrupted` if released early. Creating it auto-adds a `Stats` component with a `Charge` Stat to the item |
| Action/Wait | `ItemProcessorWait` | On Action Start | `Wait` (FloatReference, seconds, default 1) | Needs **On Action Updated** in its flags to count time; signals `ProcessorCompleted` when elapsed |
| Action/Combo | `ItemProcessorCombo` | On Action Start | `comboType` (Local / Asset), `Mode` (Local), `comboSet` (Asset: a `ComboSet`), `Branch` | Drives the character's `ComboManager` (`SuperItemManager.ComboManager`). Sets `StopActionOnRelease = false`; exits the Action if the combo cannot start. The Combo Manager and Mode are re-cached from the current user on every equip and released on unequip, so a dropped item works for its next owner. Errors on Awake: `[ItemProcessorCombo] The Item Processor Combo in the Item: X is missing the Mode ID reference.` |
| Action/Block Actions | `ItemProcessorBlockAction` | On Action Start | `actions` (`IDListCheck<ItemActionID>` Include ✓ / Exclude ✕), `block` (true = block, false = unblock), `release` (None / OnRelease / OnEnd, default **OnEnd**) | The ONLY cross-item suppression tool: pushes Action IDs into the OTHER equipped items' `BlockedActions`. Blocks are owner-counted: an ID stays blocked until every owner releases it. IDs match by asset reference (`Attack` ≠ `Attack Light`) |

### Damager (need a Trigger Proxy on the Action)

All inherit `ItemProcessorDamagerMaster`: default **On Trigger Enter**, field `profile` (IntReference, -1 = any profile). A hit only counts when the Action's `Trigger` is the proxy that fired, `profile` matches `SuperItemManager.CurrentDamagerProfile`, and (if the proxy `ID` > 0) the proxy ID matches `CurrentDamagerID`. Those two values are sent by the `AttackTriggerBehaviour` (Animator state behaviour, fields `AttackTrigger` -1 all / 0 none / N by ID, `Profile`, `AttackActivation` range) through `SuperItemManager.ActivateDamager(ID, profile)`. Missing trigger → `[Item: X] The Damager Trigger is not set. Please assign a Trigger Proxy to the Set[..] Action[..]` and the processor disables itself.

| Menu | Class | Key fields | Effect on the hit |
|---|---|---|---|
| Damager/Do Damage (Attack Stat) | `ItemProcessorDamagerStat` | `damage` (`StatModifier`: target Stat `ID` default Health, `modify` default SubstractValue, `from` Use Value / **Use Sources**, `sources` expression default `[Attack]`, `SourceStats`) | Resolves the modifier and calls `PrepareDamage` on the hit `MDamageable`. `SourceStats` empty → the wielder's `Stats` while equipped. Creating it fills the target Stat (`Health`) and seeds the Sources expression with `[Attack]`; it does **not** add a `Stats` component to the item — add one and assign it as `Source Stats` to use the item's own Attack |
| Damager/Critical | `ItemProcessorDamagerCritical` | `criticalChance` (0-1), `criticalMult` 2 | Critical roll |
| Damager/Can Miss | `ItemProcessorDamagerCanMiss` | `MissChance` (0-1) | Miss roll |
| Damager/Add Element | `ItemProcessorElement` | `element` (StatElement) | Adds an element |
| Damager/Override Hit Reaction | `ItemProcessorHitReaction` | `HitReaction` (Reaction2) | Replaces the damageable's reaction |
| Damager/Override Target Damageable Profile | `ItemProcessorTargetDamageProfile` | `source` (TargetDamageProfile by name / Local / Asset), `profileName` "Guard Break", `localProfile`, `ProfileVar`, `scope` (ThisHitOnly / UntilRestored), `onlyWhenNotDefault` | Guard breaks: forces a profile on the victim |
| Damager/Physics Force | `ItemProcessorDamagerPhysics` | `minForce` 200, `maxForce` 300, `forceMode`, `attackDirection` (sample the trigger's motion), `ignoreKinematic` true | Pushes the hit Rigidbody and sets the hit direction/point |

### Projectile

| Menu | Class | Default | Key fields | Notes |
|---|---|---|---|---|
| Projectile/Fire | `ItemProcessorProjectile` | On Action Start | `projectileFrom` (**ProjectileID** via Pouch / **Prefab** pooled locally), `projectileID`, `projectilePrefab`, `poolInitialSize` 10, `poolMaxSize` 50, `ProjectileParent` (TransformReference; empty → `Aim.AimOrigin`), `fireAmount` 1, `AmmoCost` 1 (0 = free), `UseChamber` + `ChamberStat`, `useAimerDirection` true, `MinForce`/`MaxForce` 10, `powerStat` (e.g. the Charge Stat → force lerp), spread (`spreadProjectile`, `spreadAngle`, `spreadDirection`, `spreadEvenly`), `movementOverride` / `rotationOverride` / `impactOverride` (SerializeReference `ProjectileMovement` / `ProjectileRotationBehaviour` / `ProjectileImpactBehaviour`), `UseCharacterRotation`, `AlignWithAim` true, `PassAttackStat` false + `damage` (StatModifier), `Predict` (TrajectoryEvent) | Velocity: toward `item.Target`, else the Aim `RawPoint`, else `ProjectileParent.forward`; launch angle/gravity come from the projectile's Flying movement. Calls `ProcessorCompleted` after each shot. `PassAttackStat` replaces ONLY the damage value on the projectile (keeps its Stat/Critical/Element; a projectile with **Keep Values** ignores it). Every frame while playing it recomputes the velocity and pushes `Predict` (hook `MDisplayTrajectory.DisplayTrajectory` for arcs); a zero velocity is sent when the Action ends/fails so the line hides. `AmmoCost` is paid **once per shot**, whatever `fireAmount` spawns (from the Chamber with `UseChamber`, else from the Pouch reserve; a Prefab without a Chamber fires for free). Force: with `powerStat` it is lerped Min→Max by the Stat's normalized value sampled when the processor executes; without it, random between Min and Max. Spread is `spreadAngle` × per-axis `spreadDirection` (no Stat drives it); `spreadEvenly` needs `fireAmount` > 1. The processor disables itself with a warning when: no Pouch (`The Projectile Processor requires a Pouch Manager fire the projectiles, Disabling Projectile Processor`), no Pouch row for the Projectile ID (`…requires a Pouch Manager component in the Animal to fire the projectiles`), or `UseChamber` with no such Stat on the item (`…uses a Chamber but the Chamber Stat [X] was not found…`) |
| Projectile/Reload | `ItemProcessorReload` | On Action Start | `projectileID` (reserve), `ChamberStat` | Moves rounds from the Pouch reserve into the item's Chamber Stat. The reload time is the row **delay** (Reset sets 1 s). Creating it auto-fills `ChamberStat`, copies the Projectile ID from a `Projectile/Fire` processor of the same Set (Projectile ID mode only), adds a `Chamber` Stat (6/6) to the item's `Stats` (adding the component if missing) and a *Chamber NOT Full* owner condition on its Action |

### Item / Interaction / General

| Menu | Class | Default | Key fields | Notes |
|---|---|---|---|---|
| Item/Damageable | `ItemProcessorDamageable` | On Action Start | `useScriptable`, `ProfileVar` / `Profile` (MDamageableProfile), `Restore` (None/OnRelease/OnEnd, default OnRelease) | Sets a damage profile (block, parry) on every `MDamageable` of the wielder, restores it on release/end |
| Item/Holster Items | `ItemProcessorHolster` | On Action Start | `set` (AllButSelf / All / Include / Exclude), `items` | Calls `Item_HolsterAllBut` / `Item_HolsterAll` |
| Interaction/Owner Interactor | `ItemProcessorInteractor` | On Action Start | `StopOnInteract` true | Calls the wielder's `MInteractor.Interact()`; needs a Trigger Proxy and an Interactor |
| Interaction/Trigger Interact | `ItemProcessorInteractTrigger` | On Trigger Enter | – | Interacts with any `IInteractable` the trigger touches |
| General/Reactions | `ItemProcessorReaction` | On Action Start | `UseTarget`, `reaction` (Reaction2) | Reacts on the wielder (or `item.Target`) |
| General/Unity Event | `ItemProcessorEvent` | On Action Start | `useTarget`, `m_event` (GameObjectEvent) | Persistent calls are Runtime-Only: they never fire at edit time |
| General/GameObject [Set Active] | `ItemProcessorGameObjectSetActive` | On Action Start | `Targets` (`IDPair<GameObject,bool>[]`) | Toggles objects (muzzle flash, arrow in hand) |
| General/Sound [Audio] | `ItemProcessorSound` | On Action Start | `audio` (auto-found/added), `resource`, `volume`/`pitch` ranges, `spatialBlend`, `loop` | |
| General/Surface Hit | `ItemProcessorSurfaceEffect` | On Trigger Enter | `HitEffect` (SurfaceEffects, default "Hit Default"), `duration`, `OnHit` | Plays a surface-dependent effect at the hit point (skips terrain and non-convex mesh colliders) |

## Processor lifecycle hooks (all `public virtual` unless noted)

Order for one activation: `Awake` (item Awake) → `ItemEquipped` → `SetEnter` → `ActionStart` + `Execute` (flag) → `ActionUpdatedInternal` / `Execute(delta)` each frame → `ActionReleased` + `Execute` (flag) → `ActionEnd` (+ `Execute` if On Action End) → … → `SetExit` → `ItemUnequipped`.

| Hook | Signature | When |
|---|---|---|
| `DynamicName` | `public abstract string DynamicName { get; }` | Row title in the inspector |
| `Validation` | `public abstract string Validation(SuperItem item, ItemActionSet set, ItemAction action)` | Shown by the item inspector; return empty when valid |
| `InitialExecute` | `public virtual ExecuteProcessor InitialExecute` | Default flags on creation |
| `Reset()` | `public virtual void Reset()` | Right after creation from the dropdown |
| `OnCreated(item,set,action)` | `public virtual`, editor only (wrap the override in `#if UNITY_EDITOR`) | Once, right after the type is picked in the Item inspector, with context: auto-fill fields, add a Stat/component to the item, add a condition to the Action. Call `EditorUtility.SetDirty` on what you change. Not called for processors created from script |
| `Awake(item,set,action)` | | Item Awake |
| `ItemEquipped` / `ItemUnequipped` | | Resolve/release per-owner references (Stats, Pouch, Animator) |
| `SetEnter` / `SetExit` | | Action Set entered / swapped away |
| `ActionStart` | | Every start (reset per-activation state here) |
| `Execute(item,set,action)` | | Main work, per the flags |
| `Execute(item,set,action,float delta)` | | Updated path; default calls the 3-arg version |
| `ActionUpdatedInternal(...,delta)` | | Every playing frame regardless of flags |
| `ActionReleased` | | Input released |
| `ActionOnAnimation` | | Animation message |
| `ActionEnd` | | Finished by ANY path (normal teardown point) |
| `ActionExit` | | Forced exit only (takeover / interruption) — pending delay already cancelled |
| `ActionFailed` | | Conditions/PreRequisites failed mid-play |
| `EnterTrigger` / `ExitTrigger` | `(GameObject go, Collider collider, TriggerProxy proxy, SuperItem item, ItemActionSet set, ItemAction action, SuperItemManager user)` | Trigger flags |
| `ModeStart` / `ModeEnd` | `(item,set,action,int Mode,int Ability)` | Character Mode events |
| `StateChanged` / `StanceChanged` | `(item,set,action,int)` | Character State/Stance events |
| `OnEnable` / `OnDisable` | | Item enable/disable |
| `OnDrawGizmos` / `OnDrawGizmosSelected` | | Gizmos |
| `OnValidate` | | Item OnValidate (editor) |
| `ProcessorCompleted(...)` / `ProcessorInterrupted(...)` | call these | Fire every following processor flagged On Prev Completed / On Prev Interrupted |
| `CancelDelayedExecute(SuperItem)`, `HasPendingDelay` | public | Drop / query a pending delayed Execute |

`_ActionStart`, `_ActionReleased` etc. are `internal` wrappers — do not call them; override the public virtual hooks. See [../templates/ItemProcessorDurability.cs.txt](../templates/ItemProcessorDurability.cs.txt).
