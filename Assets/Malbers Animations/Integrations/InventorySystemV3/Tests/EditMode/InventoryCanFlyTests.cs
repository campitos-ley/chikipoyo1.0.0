using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using K = MalbersAnimations.InventorySystem.V3.InventoryStatusModifierKind;
using R = MalbersAnimations.InventorySystem.V3.InventoryStatusReapplyRule;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>
    /// Can Fly (CAN_FLY_PLAN): Allow State and Block State totals, the Add Time rule, the timer that only runs in the state,
    /// the "running out" warning, the presets, and saves. No Malbers: a pretend flyer says which state it is in.
    /// </summary>
    public sealed class InventoryCanFlyTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (Object value in created) if (value != null) Object.DestroyImmediate(value);
            created.Clear();
        }

        private InventoryStatusEffectDefinition Effect(string name, R rule, float seconds, params InventoryStatusModifier[] modifiers)
        {
            var effect = ScriptableObject.CreateInstance<InventoryStatusEffectDefinition>();
            effect.SetData("test." + name, name, name, InventoryStatusEffectCategory.Buff, seconds, rule, 1, modifiers);
            created.Add(effect);
            return effect;
        }

        private InventoryStatusEffectDefinition Preset(InventoryStatusEffectPreset preset)
        {
            var effect = ScriptableObject.CreateInstance<InventoryStatusEffectDefinition>();
            InventoryStatusEffectPresets.Apply(effect, preset);
            created.Add(effect);
            return effect;
        }

        private InventoryStatusReceiver Receiver(out Flyer flyer, bool canTell = true)
        {
            var go = new GameObject("Flyer");
            created.Add(go);
            flyer = canTell ? go.AddComponent<Flyer>() : null;
            if (!canTell) go.AddComponent<Plain>();
            var receiver = go.AddComponent<InventoryStatusReceiver>();
            receiver.RefreshTargets();
            return receiver;
        }

        /// <summary>A target that can say which movement state it is in.</summary>
        private sealed class Flyer : MonoBehaviour, IInventoryStatusTarget, IInventoryStatusActivity
        {
            public string State = "Idle";
            public InventoryStatusTotals Last = new InventoryStatusTotals();
            public void ApplyTotals(InventoryStatusTotals totals) => Last = totals;
            public void ApplyTick(in InventoryStatusTick tick) { }
            public bool IsInState(string state) => string.Equals(State, state, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>A target that can't tell (no movement controller).</summary>
        private sealed class Plain : MonoBehaviour, IInventoryStatusTarget
        {
            public void ApplyTotals(InventoryStatusTotals totals) { }
            public void ApplyTick(in InventoryStatusTick tick) { }
        }

        [Test]
        public void AllowAndBlockState_FillTheTotals_AndBlockingWins()
        {
            InventoryStatusReceiver receiver = Receiver(out Flyer flyer);
            receiver.Apply(Effect("Wings", R.Refresh, 10f, InventoryStatusModifier.State(K.AllowState)));
            Assert.That(flyer.Last.AllowedStates, Does.Contain("Fly"));
            Assert.That(flyer.Last.CanUseState("fly"), Is.True, "State names ignore case.");

            InventoryStatusEffectDefinition net = Effect("Net", R.Refresh, 5f, InventoryStatusModifier.State(K.BlockState));
            receiver.Apply(net);
            Assert.That(flyer.Last.CanUseState("Fly"), Is.False, "Grounded beats Can Fly.");

            receiver.Remove(net);
            Assert.That(flyer.Last.CanUseState("Fly"), Is.True, "Flight comes back when the block ends.");
        }

        [Test]
        public void StateKinds_WorkOnEveryTarget_AndDescribeThemselves()
        {
            Assert.That(InventoryStatusModifier.IsPlayerOnly(K.AllowState), Is.False);
            Assert.That(InventoryStatusModifier.IsPlayerOnly(K.BlockState), Is.False);
            InventoryStatusEffectDefinition fly = Preset(InventoryStatusEffectPreset.CanFly);
            InventoryStatusEffectDefinition grounded = Preset(InventoryStatusEffectPreset.Grounded);
            Assert.That(fly.Summary, Does.Contain("can fly"));
            Assert.That(fly.Summary, Does.Contain("adds its time"));
            Assert.That(fly.Summary, Does.Contain("only runs out while flying"));
            Assert.That(grounded.Summary, Does.Contain("cannot fly"));
            // In-memory presets have no icon (the library gives the shipped assets theirs).
            List<string> NonIcon(InventoryStatusEffectDefinition effect) => effect.Validate().Where(text => !text.Contains("icon")).ToList();
            Assert.That(NonIcon(fly), Is.Empty, string.Join(" ", NonIcon(fly)));
            Assert.That(NonIcon(grounded), Is.Empty, string.Join(" ", NonIcon(grounded)));
            Assert.That(grounded.HasTag("Control"), Is.True, "Unstoppable and Control resistances shake off Grounded.");
            Assert.That(InventoryStatusEffectPresets.DisplayName(InventoryStatusEffectPreset.CanFly), Is.EqualTo("Can Fly"));
        }

        [Test]
        public void AddTime_AddsToWhatIsLeft_UpToMaxTime()
        {
            InventoryStatusReceiver receiver = Receiver(out _);
            InventoryStatusEffectDefinition fuel = Effect("Fuel", R.AddTime, 30f, InventoryStatusModifier.State(K.AllowState));
            fuel.SetTimerOptions(70f);
            receiver.Apply(fuel);
            receiver.Tick(10f);
            Assert.That(receiver.TimeLeft(fuel), Is.EqualTo(20f).Within(0.01f));
            receiver.Apply(fuel);
            Assert.That(receiver.TimeLeft(fuel), Is.EqualTo(50f).Within(0.01f), "20 left + 30 = 50.");
            receiver.Apply(fuel);
            Assert.That(receiver.TimeLeft(fuel), Is.EqualTo(70f).Within(0.01f), "Capped at Max Time.");
            Assert.That(receiver.ActiveEffects.Single().Remaining01, Is.EqualTo(1f).Within(0.001f), "The ring shows a full tank after a refill.");

            fuel.SetTimerOptions(0f);
            receiver.Apply(fuel);
            Assert.That(receiver.TimeLeft(fuel), Is.EqualTo(100f).Within(0.01f), "No cap without Max Time.");
        }

        [Test]
        public void TimerOnlyInState_PausesOnTheGround_AndRunsWhileFlying()
        {
            InventoryStatusReceiver receiver = Receiver(out Flyer flyer);
            InventoryStatusEffectDefinition fly = Preset(InventoryStatusEffectPreset.CanFly);
            receiver.Apply(fly);
            receiver.Tick(5f);
            Assert.That(receiver.TimeLeft(fly), Is.EqualTo(30f).Within(0.01f), "On the ground: the time waits.");
            Assert.That(receiver.ActiveEffects.Single().Paused, Is.True);

            flyer.State = "Fly";
            receiver.Tick(5f);
            Assert.That(receiver.TimeLeft(fly), Is.EqualTo(25f).Within(0.01f), "Flying: the time runs.");
            Assert.That(receiver.ActiveEffects.Single().Paused, Is.False);

            flyer.State = "Fall";
            receiver.Tick(5f);
            Assert.That(receiver.TimeLeft(fly), Is.EqualTo(25f).Within(0.01f));
        }

        [Test]
        public void TimerOnlyInState_NeverFreezes_WhenNoTargetCanTell()
        {
            InventoryStatusReceiver receiver = Receiver(out _, canTell: false);
            InventoryStatusEffectDefinition fly = Preset(InventoryStatusEffectPreset.CanFly);
            receiver.Apply(fly);
            receiver.Tick(5f);
            Assert.That(receiver.TimeLeft(fly), Is.EqualTo(25f).Within(0.01f));
            receiver.Tick(30f);
            Assert.That(receiver.Has(fly), Is.False, "It runs out like any other effect.");
        }

        [Test]
        public void Warning_FiresOnce_AndAgainAfterARefill()
        {
            InventoryStatusReceiver receiver = Receiver(out Flyer flyer);
            flyer.State = "Fly";
            InventoryStatusEffectDefinition fly = Preset(InventoryStatusEffectPreset.CanFly);
            var warnings = new List<InventoryActiveStatusEffect>();
            receiver.Warning += warnings.Add;
            receiver.Apply(fly);
            receiver.Tick(20f);
            Assert.That(warnings, Is.Empty, "10 s left: not yet.");
            receiver.Tick(6f);
            Assert.That(warnings.Count, Is.EqualTo(1), "4 s left: warned.");
            Assert.That(receiver.ActiveEffects.Single().InWarning, Is.True);
            receiver.Tick(1f);
            Assert.That(warnings.Count, Is.EqualTo(1), "Only once.");

            receiver.Apply(fly);
            Assert.That(receiver.ActiveEffects.Single().InWarning, Is.False, "A refill ends the warning.");
            receiver.Tick(30f);
            Assert.That(warnings.Count, Is.EqualTo(2), "Warned again before the refilled time runs out.");
            Assert.That(fly.WarningText, Is.EqualTo("Flight fading!"));
        }

        [Test]
        public void MovementPresets_SayWhatTheyDo_AndOnlyCanFlyLocksItsState()
        {
            InventoryStatusEffectDefinition glide = Preset(InventoryStatusEffectPreset.Gliding);
            InventoryStatusEffectDefinition climb = Preset(InventoryStatusEffectPreset.SpiderClimb);
            InventoryStatusEffectDefinition water = Preset(InventoryStatusEffectPreset.WaterBreathing);
            InventoryStatusEffectDefinition snared = Preset(InventoryStatusEffectPreset.Snared);
            InventoryStatusEffectDefinition earthbound = Preset(InventoryStatusEffectPreset.Earthbound);
            Assert.That(Preset(InventoryStatusEffectPreset.CanFly).LocksState, Is.True, "Can Fly locks Fly (the customer's request).");
            foreach (InventoryStatusEffectDefinition unlock in new[] { glide, climb, water })
                Assert.That(unlock.LocksState, Is.False, unlock.DisplayName + " doesn't take the move away by default.");
            Assert.That(glide.Summary, Does.Contain("can glide").And.Contain("only runs out while gliding"));
            Assert.That(climb.Summary, Does.Contain("can climb").And.Contain("climbing or running up walls"));
            Assert.That(water.Summary, Does.Contain("can swim underwater"));
            Assert.That(snared.Summary, Does.Contain("cannot jump"));
            Assert.That(earthbound.Summary, Does.Contain("cannot climb").And.Contain("cannot glide"));
            Assert.That(snared.HasTag("Control") && earthbound.HasTag("Control"), Is.True, "Unstoppable shakes them off.");

            InventoryStatusReceiver receiver = Receiver(out Flyer flyer);
            receiver.Apply(climb);
            receiver.Apply(earthbound);
            Assert.That(flyer.Last.CanUseState("Climb"), Is.False, "Earthbound beats Spider Climb.");
            flyer.State = "WallRunVertical";
            receiver.Remove(earthbound);
            receiver.Tick(5f);
            Assert.That(receiver.TimeLeft(climb), Is.EqualTo(55f).Within(0.01f), "Either allowed state runs the timer.");
        }

        [Test]
        public void Validate_CatchesStateSettingsThatDoNothing()
        {
            InventoryStatusEffectDefinition plain = Effect("Plain", R.Refresh, 5f, new InventoryStatusModifier(K.MoveSpeed, 10f));
            plain.SetTimerOptions(0f, true, 10f);
            List<string> problems = plain.Validate();
            Assert.That(problems.Any(text => text.Contains("Allow State")), Is.True);
            Assert.That(problems.Any(text => text.Contains("warning")), Is.True);
            Assert.That(plain.TimerOnlyInState, Is.False, "Ignored without an Allow State modifier.");
        }

        [Test]
        public void Save_KeepsFlightTime_AndTheStateComesBack()
        {
            InventoryStatusEffectDefinition fly = Preset(InventoryStatusEffectPreset.CanFly);
            var catalog = ScriptableObject.CreateInstance<InventoryStatusEffectCatalog>();
            created.Add(catalog);
            catalog.SetEffects(new[] { fly });

            InventoryStatusReceiver before = Receiver(out Flyer flying);
            before.Configure(true, catalog);
            flying.State = "Fly";
            before.Apply(fly);
            before.Tick(12f);
            List<InventoryStatusEffectSaveData> saved = before.Capture();

            InventoryStatusReceiver after = Receiver(out Flyer loaded);
            after.Configure(true, catalog);
            after.Restore(saved);
            Assert.That(after.TimeLeft(fly), Is.EqualTo(18f).Within(0.01f));
            Assert.That(loaded.Last.CanUseState("Fly"), Is.True, "Flight is allowed again after loading.");
        }
    }
}
