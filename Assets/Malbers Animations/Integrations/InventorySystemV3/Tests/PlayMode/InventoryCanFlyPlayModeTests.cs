using System;
using System.Collections;
using System.IO;
using MalbersAnimations.Controller;
using MalbersAnimations.InventorySystem.V3.Integrations;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>
    /// Can Fly on the demo's Steve (CAN_FLY_PLAN FL0 and FL2): Fly is locked until Can Fly lands, a flyer falls when it ends
    /// or when Grounded lands, the fuel timer waits on the ground, and the character's own states (and the state assets)
    /// are put back when the Malbers target is switched off.
    /// </summary>
    public sealed class InventoryCanFlyPlayModeTests
    {
        private const string HumanFlyAsset = "Assets/Malbers Animations/Animal Controller/Human/States/Human Fly.asset";
        private IDisposable storageScope;
        private string storageRoot;
        private InputSettings.BackgroundBehavior inputBackgroundBehavior;

        [UnitySetUp]
        public IEnumerator LoadDemo()
        {
            inputBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            string identity = Guid.NewGuid().ToString("N");
            storageRoot = Path.Combine(Application.temporaryCachePath, "InventoryV3Tests", identity);
            Directory.CreateDirectory(storageRoot);
            storageScope = InventoryStorageEnvironment.PushScope(storageRoot, $"InventoryV3.Tests.{identity}");
            SceneManager.LoadScene("InventoryV3Demo", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.5f); // let the character land and settle
        }

        [UnityTearDown]
        public IEnumerator UnloadDemo()
        {
            yield return null;
            InputSystem.settings.backgroundBehavior = inputBackgroundBehavior;
            storageScope?.Dispose();
            storageScope = null;
            string expectedParent = Path.GetFullPath(Path.Combine(Application.temporaryCachePath, "InventoryV3Tests"));
            string resolved = Path.GetFullPath(storageRoot);
            if (resolved.StartsWith(expectedParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Directory.Exists(resolved))
                Directory.Delete(resolved, true);
        }

        private static InventoryStatusReceiver Player()
        {
            InventoryStatusReceiver player = InventoryStatusReceiver.Player;
            Assert.That(player, Is.Not.Null, "The demo player has a status receiver.");
            return player;
        }

        private static InventoryStatusEffectDefinition Effect(InventoryStatusEffectPreset preset)
        {
            InventoryStatusEffectDefinition effect = Player().Catalog.GetById(InventoryStatusEffectPresets.Id(preset));
            Assert.That(effect, Is.Not.Null, preset + " is in the catalog.");
            return effect;
        }

        private static MAnimal Animal() => Player().GetComponent<MAnimal>();

        private static State Fly()
        {
            foreach (State state in Animal().states)
                if (state != null && state.ID != null && state.ID.name == "Fly") return state;
            Assert.Fail("Steve has a Fly state.");
            return null;
        }

        private static bool Flying => Animal().ActiveState != null && Animal().ActiveState.ID.name == "Fly";

        // Up in the air and flying, as the Fly key would do.
        private static IEnumerator TakeOff()
        {
            MAnimal animal = Animal();
            animal.Teleport(animal.transform.position + Vector3.up * 8f);
            yield return null;
            animal.State_Force(Fly().ID);
            for (int i = 0; i < 30 && !Flying; i++) yield return null;
            Assert.That(Flying, Is.True, "Steve takes off while Can Fly is on.");
        }

        [UnityTest]
        public IEnumerator Fly_IsLocked_UntilCanFly_AndAFlyerFallsWhenItEnds()
        {
            Assert.That(Fly().Active, Is.False, "The catalog has Can Fly, so Fly is locked from the start.");
            var target = Player().GetComponent<MalbersStatusTarget>();
            Assert.That(target.GatedStateNames, Does.Contain("Fly"));

            InventoryStatusEffectDefinition canFly = Effect(InventoryStatusEffectPreset.CanFly);
            Player().Apply(canFly, "test");
            yield return null;
            Assert.That(Fly().Active, Is.True, "Can Fly unlocks Fly.");

            yield return TakeOff();
            Player().Remove(canFly);
            yield return new WaitForSeconds(0.4f);
            Assert.That(Fly().Active, Is.False, "Fly is locked again.");
            Assert.That(Flying, Is.False, "Mid-air, Steve stops flying (and falls).");
        }

        [UnityTest]
        public IEnumerator Grounded_KnocksAFlyerDown_AndFlightComesBackAfterIt()
        {
            InventoryStatusEffectDefinition canFly = Effect(InventoryStatusEffectPreset.CanFly);
            InventoryStatusEffectDefinition grounded = Effect(InventoryStatusEffectPreset.Grounded);
            Player().Apply(canFly, "test");
            yield return null;
            yield return TakeOff();

            Player().Apply(grounded, "test");
            yield return new WaitForSeconds(0.4f);
            Assert.That(Flying, Is.False, "Grounded ends the flight.");
            Assert.That(Fly().Active, Is.False);

            Player().Remove(grounded);
            yield return null;
            Assert.That(Fly().Active, Is.True, "Can Fly is still on, so Fly comes back.");
        }

        [UnityTest]
        public IEnumerator FuelTimer_WaitsOnTheGround_AndRunsWhileFlying()
        {
            InventoryStatusEffectDefinition canFly = Effect(InventoryStatusEffectPreset.CanFly);
            Player().Apply(canFly, "test");
            yield return new WaitForSeconds(1f);
            Assert.That(Player().TimeLeft(canFly), Is.EqualTo(canFly.Duration).Within(0.05f), "On the ground the time waits.");

            yield return TakeOff();
            yield return new WaitForSeconds(1f);
            Assert.That(Player().TimeLeft(canFly), Is.LessThan(canFly.Duration - 0.5f), "Flying uses it up.");
        }

        private static State StateNamed(string name)
        {
            foreach (State state in Animal().states)
                if (state != null && state.ID != null && state.ID.name == name) return state;
            Assert.Fail("Steve has a " + name + " state.");
            return null;
        }

        [UnityTest]
        public IEnumerator UnlockEffects_LeaveStevesMovesAlone_AndBlocksComeAndGo()
        {
            foreach (string move in new[] { "Glide", "Climb", "WallRunVertical", "UnderWater", "Jump", "Slide" })
                Assert.That(StateNamed(move).Active, Is.True, move + " stays on: only Can Fly locks its state.");

            InventoryStatusEffectDefinition snared = Effect(InventoryStatusEffectPreset.Snared);
            Player().Apply(snared, "test");
            yield return null;
            Assert.That(StateNamed("Jump").Active, Is.False, "Snared: no jumping.");
            Assert.That(StateNamed("Slide").Active, Is.False);
            Player().Remove(snared);
            yield return null;
            Assert.That(StateNamed("Jump").Active, Is.True, "Jumping comes back.");

            InventoryStatusEffectDefinition earthbound = Effect(InventoryStatusEffectPreset.Earthbound);
            InventoryStatusEffectDefinition climb = Effect(InventoryStatusEffectPreset.SpiderClimb);
            Player().Apply(climb, "test");
            Player().Apply(earthbound, "test");
            yield return null;
            Assert.That(StateNamed("Climb").Active, Is.False, "Earthbound beats Spider Climb.");
            Player().Remove(earthbound);
            yield return null;
            Assert.That(StateNamed("Climb").Active, Is.True);
            Player().Remove(climb);
            yield return null;
            Assert.That(StateNamed("Climb").Active, Is.True, "Spider Climb ending doesn't take climbing away (it doesn't lock it).");
        }

        [UnityTest]
        public IEnumerator SwitchingTheTargetOff_PutsTheCharactersStatesBack_AndNeverTouchesTheAsset()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<State>(HumanFlyAsset);
            bool assetActive = asset != null && asset.Active;
#endif
            var target = Player().GetComponent<MalbersStatusTarget>();
            Assert.That(Fly().Active, Is.False);
            target.enabled = false;
            yield return null;
            Assert.That(Fly().Active, Is.True, "Without V3's target, Steve has his own Fly back.");
            target.enabled = true;
            yield return null;
            Assert.That(Fly().Active, Is.False, "Locked again when the target comes back.");
#if UNITY_EDITOR
            if (asset != null) Assert.That(asset.Active, Is.EqualTo(assetActive), "Animal Controller's Human Fly asset is never changed.");
#endif
        }
    }
}
