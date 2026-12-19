using System.Collections.Generic;
using MalbersAnimations.Controller;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Integrations
{
    /// <summary>
    /// Applies status effects to a Malbers character or damageable. Speed changes use the animal's Time Multiplier (movement
    /// and animation together); Root and Stun lock movement and input; damage taken uses the damageable's multiplier; damage
    /// dealt goes through the inventory stat receiver; regeneration scales the Malbers stat's regen rate; and damage over
    /// time lowers the stat and raises the damageable's damage event with the effect's Element, so Malbers floating
    /// numbers show it in that colour. On the player it also bends movement input (Dizzy reverses it, Drunk makes it
    /// drift) by writing the animal's input each frame from the input source's own value, and tells the receiver about
    /// hits so Lose Grip effects can work. Everything it changes is put back exactly when the effects end.
    /// It also reports real hits (with the attacker) and deaths to the receiver, says how full a stat is, scales stat
    /// maximums and healing, and, while a shield, evasion, Damage To Stat or a cheat-death trigger is active, takes over
    /// the damage of each hit (the damageable's multiplier is held near 0 and the hit is applied here, after the guards).
    /// Added automatically with the status receiver; no setup is needed.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10000)] // After the input has written this frame's movement, before the animal reads it.
    [AddComponentMenu("Malbers/Inventory V3/Malbers Status Target")]
    public sealed class MalbersStatusTarget : MonoBehaviour, IInventoryStatusTarget, IInventoryStatusVitals, IInventoryStatusActivity
    {
        [Tooltip("Tick to switch off the states an Allow State effect grants (Can Fly grants Fly) when the game starts, so only the " +
                 "effect unlocks them. Off by default: the character keeps its own states (effects can still block them). The " +
                 "demo's Steve has it on.")]
        [SerializeField] private bool lockGrantedStates = false;

        private MAnimal animal;
        private Stats stats;
        private MDamageable damageable;
        private MalbersInventoryStatReceiver combat;
        private MalbersInventoryPlayerBridge playerBridge;
        private InventoryStatusReceiver receiver;
        private IInputSource input;
        private bool found;
        private bool listening;
        private bool inTick;

        private bool reverseInput;
        private float inputDrift;
        private bool steering;
        // Drunk: now and then a stagger shoves movement sideways for a moment.
        private float nextStagger = -1f;
        private float staggerEnds;
        private float staggerSide;

        private float appliedMove = 1f;
        private float appliedTaken = 1f;
        private bool lockedMovement;
        private bool lockedInput;
        private readonly Dictionary<Stat, float> regenOriginal = new Dictionary<Stat, float>();
        private readonly Dictionary<Stat, float> maxOriginal = new Dictionary<Stat, float>();
        // Guarding: the damageables' own multipliers (without status changes) while they are held at GuardScale.
        private readonly Dictionary<MDamageable, float> guardBase = new Dictionary<MDamageable, float>();

        // While guarding, the damageables' multipliers are held at this tiny value rather than 0, which would erase the hit:
        // the damage Malbers announces divided by this is the hit's own, while Malbers itself applies a negligible amount.
        public const float GuardScale = 1e-6f;
        private Stat shieldedStat;
        private MalbersAnimations.Scriptables.BoolReference shieldedImmune;
        private readonly List<MDamageable> hitBoxes = new List<MDamageable>();
        private bool guarding;
        private float healingMultiplier = 1f;
        // Can Fly: states locked until an effect allows them, and every state this target has switched (with how it was).
        private readonly HashSet<State> gatedStates = new HashSet<State>();
        private readonly Dictionary<State, bool> stateOriginal = new Dictionary<State, bool>();
        private bool gatesBuilt;
        private State leaving;
        private float leavingCheckAt;

        /// <summary>Lock states that effects grant at start (Can Fly's Fly).</summary>
        public bool LockGrantedStates
        {
            get => lockGrantedStates;
            set => lockGrantedStates = value;
        }

        /// <summary>The names of the states locked until an effect allows them.</summary>
        public IEnumerable<string> GatedStateNames
        {
            get { foreach (State state in gatedStates) if (state != null && state.ID != null) yield return state.ID.name; }
        }

        /// <summary>True when this target is holding <paramref name="stateName"/> switched off (locked or blocked).</summary>
        public bool HoldsStateOff(string stateName)
        {
            foreach (KeyValuePair<State, bool> pair in stateOriginal)
                if (pair.Key != null && SameState(pair.Key, stateName) && !pair.Key.Active) return true;
            return false;
        }

        /// <summary>True while it is taking over each hit's damage for the guards.</summary>
        public bool Guarding => guarding;

        public float AppliedMoveMultiplier => appliedMove;
        public bool HoldsMovementLock => lockedMovement;
        public bool HoldsInputLock => lockedInput;
        /// <summary>True while it is bending the player's movement input (Dizzy, Drunk).</summary>
        public bool SteeringInput => steering;

        private void Find()
        {
            if (found) return;
            found = true;
            animal = GetComponentInParent<MAnimal>();
            stats = GetComponentInChildren<Stats>(true);
            if (stats == null) stats = GetComponentInParent<Stats>();
            damageable = GetComponent<MDamageable>();
            if (damageable == null) damageable = GetComponentInChildren<MDamageable>(true);
            combat = GetComponentInChildren<MalbersInventoryStatReceiver>(true);
            playerBridge = GetComponentInParent<MalbersInventoryPlayerBridge>();
            receiver = GetComponent<InventoryStatusReceiver>();
            input = animal != null ? animal.GetComponent<IInputSource>() : null;
            Listen(true);
            ApplyStates(receiver != null ? receiver.Totals : null);
        }

        private void OnEnable()
        {
            if (!found) return;
            Listen(true);
            ApplyStates(receiver != null ? receiver.Totals : null);
        }

        // ─── Can Fly: movement states ───────────────────────────────────────────────────────────────────────────

        private static bool SameState(State state, string name) =>
            state != null && state.ID != null && string.Equals(state.ID.name, name, System.StringComparison.OrdinalIgnoreCase);

        private State FindState(string name)
        {
            if (animal == null || animal.states == null || string.IsNullOrWhiteSpace(name)) return null;
            foreach (State state in animal.states) if (SameState(state, name)) return state;
            return null;
        }

        private static readonly HashSet<string> warnedMissing = new HashSet<string>();

        // An effect names a state this character doesn't have (a custom character with no Fly state): say so once.
        private State FindNamedState(string name)
        {
            State state = FindState(name);
            if (state == null && animal != null && receiver != null && receiver.IsPlayer && warnedMissing.Add(animal.name + "/" + name))
                Debug.LogWarning($"[Inventory V3] A status effect allows or blocks the \"{name}\" state, but {animal.name} has no state with that ID, " +
                                 "so it does nothing on this character. Add the state to the Animal Controller, or change the effect's State.", animal);
            return state;
        }

        // Only the animal's own runtime copies are switched, never a state asset (that would change the project).
        private bool CanSwitch(State state)
        {
            if (state == null || !Application.isPlaying) return false;
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.Contains(state)) return false;
#endif
            return true;
        }

        // The states an Allow State effect in the receiver's catalog grants are locked from the start.
        private void BuildGates()
        {
            if (gatesBuilt || animal == null || !Application.isPlaying) return;
            gatesBuilt = true;
            if (!lockGrantedStates || receiver == null || receiver.Catalog == null) return;
            foreach (InventoryStatusEffectDefinition effect in receiver.Catalog.Effects)
            {
                if (effect == null || !effect.LocksState) continue;
                foreach (string name in effect.AllowedStates())
                {
                    State state = FindNamedState(name);
                    if (CanSwitch(state)) gatedStates.Add(state);
                }
            }
        }

        /// <summary>
        /// Switches each state this target looks after: blocked states off, allowed states on, locked states off until
        /// allowed, and every other state back to how the character had it.
        /// </summary>
        private void ApplyStates(InventoryStatusTotals totals)
        {
            if (animal == null || !Application.isPlaying) return;
            BuildGates();
            var touch = new HashSet<State>(gatedStates);
            foreach (State state in stateOriginal.Keys) touch.Add(state);
            if (totals != null)
            {
                foreach (string name in totals.AllowedStates) { State state = FindNamedState(name); if (CanSwitch(state)) touch.Add(state); }
                foreach (string name in totals.BlockedStates) { State state = FindNamedState(name); if (CanSwitch(state)) touch.Add(state); }
            }
            foreach (State state in touch)
            {
                if (state == null) continue;
                string name = state.ID != null ? state.ID.name : state.name;
                if (!stateOriginal.TryGetValue(state, out bool original)) original = state.Active;
                bool blocked = totals != null && totals.BlockedStates.Contains(name);
                bool allowed = totals != null && totals.AllowedStates.Contains(name);
                bool want = !blocked && (allowed || (!gatedStates.Contains(state) && original));
                if (!gatedStates.Contains(state) && want == original && state.Active == original) { stateOriginal.Remove(state); continue; }
                stateOriginal[state] = original;
                SetState(state, want);
            }
        }

        private void SetState(State state, bool on)
        {
            if (state.Active == on) return;
            bool wasActive = state.IsActiveState;
            if (on) animal.State_Enable(state.ID);
            else animal.State_Disable(state.ID); // AC ends the state if the character is in it (mid-air: it falls)
            if (!on && wasActive)
            {
                leaving = state;
                leavingCheckAt = Time.time + 0.15f;
            }
        }

        // Puts every state this target switched back exactly as the character had it.
        private void RestoreStates()
        {
            foreach (KeyValuePair<State, bool> pair in stateOriginal)
                if (pair.Key != null && animal != null && pair.Key.Active != pair.Value) SetState(pair.Key, pair.Value);
            stateOriginal.Clear();
            leaving = null;
        }

        // A state that refused to end (some flying modes hold on): fall instead.
        private void CheckLeaving()
        {
            if (leaving == null || Time.time < leavingCheckAt) return;
            State state = leaving;
            leaving = null;
            if (animal == null || state.Active || animal.ActiveState != state) return;
            State fall = FindState("Fall");
            if (fall != null) animal.State_Force(fall.ID);
        }

        /// <summary>True while the character is in <paramref name="state"/> (for example Fly).</summary>
        public bool IsInState(string state)
        {
            Find();
            return animal != null && SameState(animal.ActiveState, state);
        }

        // Listen from the start, so the first hit is already seen (hits matter before any effect lands).
        private void Start() => Find();

        private void Listen(bool on)
        {
            if (damageable == null || damageable.events == null || damageable.events.OnReceivingDamage == null || listening == on) return;
            if (on)
            {
                damageable.events.OnReceivingDamage.AddListener(HandleDamage);
                damageable.events.OnDamager?.AddListener(HandleDamager);
                damageable.events.OnStatEmpty?.AddListener(HandleStatEmpty);
            }
            else
            {
                damageable.events.OnReceivingDamage.RemoveListener(HandleDamage);
                damageable.events.OnDamager?.RemoveListener(HandleDamager);
                damageable.events.OnStatEmpty?.RemoveListener(HandleStatEmpty);
            }
            listening = on;
            if (receiver != null) receiver.ReportsOwnHits = on;
        }

        // A real hit (not this target's own damage over time). Malbers raises this before it changes the stat, so while
        // guarding (the multiplier held at 0) the hit's damage is worked out and applied here, after the guards.
        private void HandleDamage(float amount)
        {
            if (inTick || receiver == null) return;
            LetMalbersBack();
            if (guarding) GuardHit(amount);
            else if (amount > 0f && receiver.IsPlayer) receiver.NotifyHitTaken();
        }

        private void GuardHit(float dealt)
        {
            MDamageable owner = damageable.Root != null ? damageable.Root : damageable;
            DamageData last = owner.LastDamage;
            if (last.Missed || last.stat.ID == null || stats == null) return;
            var target = stats.Stat_Get(last.stat.ID) as Stat;
            if (target == null || !target.Active) return;

            // The multiplier Malbers used is the one of the hit box's profile at this moment. A heavy attack can bring its own
            // (Guard Break), a block or parry has its own, and pure damage uses none: only the one held here is tiny.
            MDamageable box = last.Damagee != null ? last.Damagee.GetComponent<MDamageable>() : null;
            if (box == null) box = damageable;
            dealt = Mathf.Abs(dealt);
            bool held = guardBase.ContainsKey(box) && Mathf.Approximately(box.CurrentProfile.Multiplier, GuardScale);
            bool pure = last.Pure || (held && IsUnmarkedPure(last, dealt));
            held &= !pure;
            float full = held ? dealt / GuardScale * guardBase[box] : dealt;
            if (full <= 0f) return;
            switch (last.stat.modify)
            {
                case StatOption.SubstractValue: break;
                case StatOption.ReduceByPercent: full *= target.MaxValue / 100f; break;
                case StatOption.AddValue:
                    if (held) target.Modify(full - dealt); // healing isn't a hit: give back what the held multiplier took off
                    return;
                case StatOption.IncreaseByPercent:
                    if (held) target.Modify((full - dealt) * target.MaxValue / 100f);
                    return;
                default: return;
            }

            float amount = pure ? full : full * appliedTaken;
            string type = last.Element.element != null ? MalbersDamageTypeMap.TypeOf(last.Element.element) : string.Empty;
            float health = receiver.AbsorbDamage(amount, type, true, out float toOther);
            if (toOther > 0f)
            {
                IMStat other = stats.Stat_Get(receiver.Totals.DamageToStatId);
                if (other != null) other.SetValue(other.Value - toOther);
                else health += toOther;
            }
            if (health > 0f)
            {
                if (health >= target.Value - target.MinValue && receiver.Totals.CanCheatDeath && receiver.TryCheatDeath())
                    health = Mathf.Max(0f, target.Value - target.MinValue - 1f);
                target.SetValue(target.Value - health);
                // Show the number Malbers held back (its own event said ~0, which its floating numbers skip).
                if (held)
                {
                    inTick = true;
                    try { damageable.events.OnReceivingDamage.Invoke(health); }
                    finally { inTick = false; }
                }
                if (receiver.IsPlayer) receiver.NotifyHitTaken();
            }
            NotifyAfterHit();
            // Malbers is about to take this hit's full damage too: it's dealt with, so keep it off.
            if (!held) KeepMalbersOff(target);
        }

        // Animal Controller before its 27 Oct 2026 build (which added MDamageable.DamageReceiving) doesn't mark pure damage. It
        // records a hit before the multiplier, so a hit that arrives at the recorded size while the multiplier is held is pure.
        private static bool? marksPureDamage;
        private static bool IsUnmarkedPure(DamageData last, float dealt)
        {
            marksPureDamage ??= typeof(MDamageable).GetEvent("DamageReceiving") != null;
            return marksPureDamage == false && dealt > 0f && Mathf.Approximately(dealt, Mathf.Abs(last.stat.Value));
        }

        // Malbers changes the stat straight after the event that calls GuardHit, with no way to cancel it. For a multiplier
        // that isn't held, the stat is immune until that moment has passed (the next hit, or the end of the frame).
        private void KeepMalbersOff(Stat stat)
        {
            shieldedStat = stat;
            shieldedImmune = stat.immune;
            stat.immune = new MalbersAnimations.Scriptables.BoolReference(true);
        }

        private void LetMalbersBack()
        {
            if (shieldedStat == null) return;
            Stat stat = shieldedStat;
            shieldedStat = null;
            stat.immune = shieldedImmune;
            shieldedImmune = null;
            // What Malbers' own change would have started: the wait before regenerating, and any immunity after a hit.
            if (stat.Value > stat.MinValue) stat.Modify(0f);
        }

        private void LateUpdate() => LetMalbersBack();

        private void NotifyAfterHit()
        {
            if (stats == null) return;
            IMStat health = stats.Stat_Get("Health");
            if (health != null && health.Value <= health.MinValue) receiver.NotifyDied();
        }

        // Malbers names who hit (an arrow's damager is resolved to whoever shot it when it says so).
        private void HandleDamager(GameObject damager)
        {
            if (receiver == null || inTick) return;
            GameObject attacker = damager != null ? InventoryStatusEffects.ResolveCharacter(damager) ?? MalbersArrowOwner(damager) : null;
            if (attacker == gameObject) attacker = null;
            MDamageable owner = damageable != null && damageable.Root != null ? damageable.Root : damageable;
            Vector3? point = owner != null ? owner.LastDamage.HitPosition : (Vector3?)null;
            receiver.NotifyStruck(attacker, point);
        }

        private static GameObject MalbersArrowOwner(GameObject damager)
        {
            var arrow = damager.GetComponentInParent<MalbersAnimations.InventorySystem.V3.Malbers.MalbersArrowBridge>();
            return arrow != null && arrow.Shooter != null ? InventoryStatusEffects.ResolveCharacter(arrow.Shooter) ?? arrow.Shooter : null;
        }

        private void HandleStatEmpty(int statId)
        {
            if (receiver == null || stats == null) return;
            IMStat health = stats.Stat_Get("Health");
            if (health != null && health.ID != null && health.ID.ID == statId) receiver.NotifyDied();
        }

        /// <summary>How full a stat is (0–1).</summary>
        public bool TryGetFraction(string statId, out float fraction)
        {
            Find();
            fraction = 0f;
            IMStat stat = stats != null ? stats.Stat_Get(string.IsNullOrWhiteSpace(statId) ? "Health" : statId) : null;
            if (stat == null || stat.MaxValue - stat.MinValue <= 0f) return false;
            fraction = Mathf.Clamp01((stat.Value - stat.MinValue) / (stat.MaxValue - stat.MinValue));
            return true;
        }

        private void Update()
        {
            if (leaving != null) CheckLeaving();
            if (!found || animal == null || input == null) return;
            if (!reverseInput && inputDrift <= 0f)
            {
                if (!steering) return;
                // Hand movement back to the input exactly as it is now.
                steering = false;
                Vector3 current = input.MoveAxis;
                animal.RawInputAxis = new Vector3(current.x, animal.RawInputAxis.y, current.z);
                return;
            }

            // Always start from the input's own value, so nothing is flipped twice when the input has not changed.
            Vector3 raw = input.MoveAxis;
            float x = raw.x, z = raw.z;
            if (reverseInput) { x = -x; z = -z; }
            if (inputDrift > 0f)
            {
                float push = Mathf.Max(Mathf.Abs(raw.x), Mathf.Abs(raw.z));
                float time = Time.time;
                // A slow weave, plus a quicker wobble on top.
                float weave = (Mathf.Sin(time * 1.3f) * 0.8f + Mathf.Sin(time * 3.1f) * 0.35f) * inputDrift;
                if (nextStagger < 0f) nextStagger = time + UnityEngine.Random.Range(2f, 4.5f);
                if (push > 0.1f && time >= nextStagger)
                {
                    staggerSide = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                    staggerEnds = time + 0.45f;
                    nextStagger = time + UnityEngine.Random.Range(2.5f, 5f);
                }
                float stagger = time < staggerEnds ? staggerSide * inputDrift * 1.2f : 0f;
                x = Mathf.Clamp(x + (weave + stagger) * push, -1f, 1f);
                if (stagger != 0f) z *= 1f - 0.4f * inputDrift; // a lurch slows you down
            }
            else nextStagger = -1f;
            animal.RawInputAxis = new Vector3(x, animal.RawInputAxis.y, z);
            steering = true;
        }

        public void ApplyTotals(InventoryStatusTotals totals)
        {
            if (totals == null || this == null) return;
            Find();

            if (animal != null)
            {
                // Divide out what this target applied before, so a game's own time changes survive.
                float current = animal.TimeMultiplier;
                if (appliedMove > 0f) current /= appliedMove;
                animal.TimeMultiplier = current * totals.MoveMultiplier;
                appliedMove = totals.MoveMultiplier;

                if (totals.Rooted && !lockedMovement && !animal.LockMovement) { animal.LockMovement = true; lockedMovement = true; }
                else if (!totals.Rooted && lockedMovement) { animal.LockMovement = false; lockedMovement = false; }

                if (totals.Stunned && !lockedInput && !animal.LockInput) { animal.LockInput = true; lockedInput = true; }
                else if (!totals.Stunned && lockedInput)
                {
                    lockedInput = false;
                    // An open inventory screen also holds the input lock; leave it for the screen to release.
                    if (playerBridge == null || !playerBridge.IsGameplayLocked) animal.LockInput = false;
                }
            }

            ApplyDamageTaken(totals);

            if (combat != null) combat.SetDamageDealtMultiplier(totals.DamageDealtMultiplier);
            healingMultiplier = totals.HealingReceivedMultiplier;
            ApplyRegeneration(totals);
            ApplyMaxStats(totals);

            bool player = receiver != null && receiver.IsPlayer;
            reverseInput = player && totals.MovementReversed;
            inputDrift = player ? totals.MovementDrift : 0f;
            if (isActiveAndEnabled) ApplyStates(totals);
        }

        // Damage taken scales the damageable's multiplier. While a guard is active the multiplier (and its hit boxes') is
        // held at 0 and each hit is applied by GuardHit instead; the real value comes back when the guards end.
        private void ApplyDamageTaken(InventoryStatusTotals totals)
        {
            if (damageable == null) return;
            // A shared Malbers variable is never written (other characters use it); GuardHit copes with hits it isn't holding.
            bool own = damageable.multiplier != null && damageable.multiplier.UseConstant;
            bool guard = totals.HasGuard;
            if (guard && !guarding)
            {
                hitBoxes.Clear();
                foreach (MDamageable box in GetComponentsInChildren<MDamageable>(true))
                    if (box == damageable || box.Root == damageable) hitBoxes.Add(box);
                guardBase.Clear();
                foreach (MDamageable box in hitBoxes)
                {
                    if (box.multiplier == null || !box.multiplier.UseConstant) continue;
                    float value = box.multiplier.Value;
                    if (box == damageable && appliedTaken > 0f) value /= appliedTaken;
                    guardBase[box] = value;
                    box.multiplier.Value = GuardScale;
                }
                guarding = true;
            }
            else if (!guard && guarding)
            {
                foreach (KeyValuePair<MDamageable, float> pair in guardBase)
                    if (pair.Key != null && pair.Key.multiplier != null)
                        pair.Key.multiplier.Value = pair.Key == damageable ? pair.Value * totals.DamageTakenMultiplier : pair.Value;
                guardBase.Clear();
                guarding = false;
                appliedTaken = totals.DamageTakenMultiplier;
                return;
            }
            if (guarding)
            {
                appliedTaken = totals.DamageTakenMultiplier; // used by GuardHit; the multiplier itself stays at GuardScale
                return;
            }
            if (!own) return;
            float current = damageable.multiplier.Value;
            if (appliedTaken > 0f) current /= appliedTaken;
            damageable.multiplier.Value = current * totals.DamageTakenMultiplier;
            appliedTaken = totals.DamageTakenMultiplier;
        }

        // Max Stat: scales each stat's maximum from its own value, keeping the current value inside it (never raising it).
        private void ApplyMaxStats(InventoryStatusTotals totals)
        {
            if (stats == null) return;
            foreach (Stat stat in stats.stats)
            {
                if (stat?.ID == null) continue;
                bool changed = totals.MaxStatPercent.TryGetValue(stat.ID.name, out float percent) && !Mathf.Approximately(percent, 0f);
                if (!maxOriginal.TryGetValue(stat, out float original))
                {
                    if (!changed) continue;
                    original = stat.MaxValue;
                    maxOriginal[stat] = original;
                }
                float max = changed ? Mathf.Max(1f, original * (1f + percent / 100f)) : original;
                if (!Mathf.Approximately(stat.MaxValue, max)) stat.MaxValue = max;
                if (stat.Value > max) stat.SetValue(max);
                if (!changed) maxOriginal.Remove(stat);
            }
        }

        /// <summary>
        /// Gear is about to change a stat's own maximum by <paramref name="delta"/>. Returns the change to make now, scaled by
        /// any Max Stat effect, and remembers the new maximum to go back to when the effect ends.
        /// </summary>
        public float ChangeOwnMaximum(Stat stat, float delta)
        {
            if (stat == null || !maxOriginal.TryGetValue(stat, out float original) || original <= 0f) return delta;
            float scale = stat.MaxValue / original;
            maxOriginal[stat] = original + delta;
            return delta * scale;
        }

        private void ApplyRegeneration(InventoryStatusTotals totals)
        {
            if (stats == null) return;
            foreach (Stat stat in stats.stats)
            {
                if (stat?.ID == null || stat.RegenRate == null || !stat.RegenRate.UseConstant) continue;
                bool changed = totals.RegenerationPercent.TryGetValue(stat.ID.name, out float percent) && !Mathf.Approximately(percent, 0f);
                float healing = string.Equals(stat.ID.name, "Health", System.StringComparison.OrdinalIgnoreCase) ? totals.HealingReceivedMultiplier : 1f;
                changed |= !Mathf.Approximately(healing, 1f);
                if (!regenOriginal.TryGetValue(stat, out float original))
                {
                    if (!changed) continue;
                    original = stat.RegenRate.Value;
                    regenOriginal[stat] = original;
                }
                stat.RegenRate.Value = changed ? original * Mathf.Max(0f, 1f + percent / 100f) * healing : original;
                if (!changed) regenOriginal.Remove(stat);
            }
        }

        public void ApplyTick(in InventoryStatusTick tick)
        {
            if (this == null) return;
            Find();
            IMStat stat = stats != null ? stats.Stat_Get(tick.StatId) : null;
            if (stat == null) return;
            if (tick.IsHeal)
            {
                stat.SetValue(stat.Value + tick.Amount);
                receiver?.NotifyHealed();
                return;
            }
            float amount = tick.Amount * appliedTaken;
            if (receiver != null && receiver.Totals.ShieldPoints > 0f)
            {
                amount = receiver.AbsorbDamage(amount, tick.DamageType, false, out float toOther);
                if (toOther > 0f)
                {
                    IMStat other = stats.Stat_Get(receiver.Totals.DamageToStatId);
                    if (other != null) other.SetValue(other.Value - toOther);
                    else amount += toOther;
                }
                if (amount <= 0f) return;
            }
            if (damageable != null && stat is Stat concrete && concrete.ID != null)
            {
                // Record the hit like Malbers damage (with its Element) so floating numbers and listeners see it, without
                // playing a hit reaction every second.
                var data = new DamageData(concrete.ID, amount)
                {
                    Damagee = damageable.gameObject,
                    HitPosition = damageable.transform.position,
                    Element = new ElementMultiplier(MalbersDamageTypeMap.Find(tick.DamageType), 1f)
                };
                damageable.LastDamage = data;
                if (damageable.Root != null) damageable.Root.LastDamage = data;
                stat.SetValue(stat.Value - amount);
                inTick = true;
                try { damageable.events.OnReceivingDamage.Invoke(amount); }
                finally { inTick = false; }
                if (tick.DamageType.Length > 0 && data.Element.element != null) damageable.events.OnElementDamage.Invoke(data.Element.element.ID);
                AfterTickDamage(stat);
                return;
            }
            stat.SetValue(stat.Value - amount);
            AfterTickDamage(stat);
        }

        private void AfterTickDamage(IMStat stat)
        {
            if (receiver == null) return;
            if (stat.Value <= stat.MinValue && string.Equals(stat.Name, "Health", System.StringComparison.OrdinalIgnoreCase)) receiver.NotifyDied();
            else receiver.NotifyDamaged();
        }

        /// <summary>Healing an item or effect gives, scaled by Healing Received (Festering, Blessed).</summary>
        public float ScaleHealing(float amount) => amount * healingMultiplier;

        private void OnDisable()
        {
            LetMalbersBack();
            // Put the character back as it was.
            if (!found) return;
            ApplyTotals(new InventoryStatusTotals());
            RestoreStates();
            Update();
            Listen(false);
        }
    }

    /// <summary>Registers the Malbers adapter with the status system: which object a hit belongs to, and the target it needs.</summary>
    public static class MalbersStatusIntegration
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            InventoryStatusEffects.ReceiverCreated -= AddTarget;
            InventoryStatusEffects.ReceiverCreated += AddTarget;
            InventoryStatusEffects.AddRootResolver(ResolveRoot);
        }

        /// <summary>The Malbers character (or damageable's root) a hit collider belongs to.</summary>
        public static GameObject ResolveRoot(GameObject target)
        {
            if (target == null) return null;
            MAnimal animal = target.GetComponentInParent<MAnimal>();
            if (animal != null) return animal.gameObject;
            MDamageable damageable = target.GetComponentInParent<MDamageable>();
            if (damageable == null) return null;
            while (damageable.Root != null && damageable.Root != damageable) damageable = damageable.Root;
            return damageable.gameObject;
        }

        /// <summary>Adds the Malbers target to a receiver on a Malbers object.</summary>
        public static void AddTarget(InventoryStatusReceiver receiver)
        {
            if (receiver == null || receiver.GetComponent<MalbersStatusTarget>() != null) return;
            GameObject owner = receiver.gameObject;
            if (owner.GetComponent<MAnimal>() == null && owner.GetComponentInChildren<MDamageable>(true) == null &&
                owner.GetComponentInChildren<Stats>(true) == null) return;
            owner.AddComponent<MalbersStatusTarget>();
            receiver.RefreshTargets();
        }
    }
}
