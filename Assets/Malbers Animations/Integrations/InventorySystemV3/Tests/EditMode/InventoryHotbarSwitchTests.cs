using System.Linq;
using MalbersAnimations.InventorySystem.V3.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>The Hotbar on/off switch in the editor: validation and the Helper's switch.</summary>
    public sealed class InventoryHotbarSwitchTests
    {
        private const string NeedsViews = "At least one hotbar view is required.";

        [SetUp]
        public void SetUp()
        {
            StageUtility.GoToMainStage();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Undo.ClearAll();
        }

        /// <summary>A loadout on a canvas with a one-slot hotbar (or none).</summary>
        private static InventoryLoadoutController Loadout(bool withSlots, out GameObject bar)
        {
            var canvas = new GameObject("Canvas");
            var loadout = canvas.AddComponent<InventoryLoadoutController>();
            bar = new GameObject("Hotbar");
            bar.transform.SetParent(canvas.transform);
            var views = new HotbarSlotView[0];
            if (withSlots)
            {
                var cell = new GameObject("Hotbar Slot 1");
                cell.transform.SetParent(bar.transform);
                views = new[] { cell.AddComponent<HotbarSlotView>() };
            }
            loadout.EditorConfigure(null, views, new InventoryItemDefinition[0], null, null, null, null);
            return loadout;
        }

        private static void SetHotbar(InventoryLoadoutController loadout, bool on)
        {
            var serialized = new SerializedObject(loadout);
            serialized.FindProperty("hotbarEnabled").boolValue = on;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool Reports(InventoryLoadoutController loadout, string message) =>
            InventoryV3CoreValidationService.Validate(loadout).Issues.Any(issue => issue.Message == message);

        [Test]
        public void WithoutAHotbar_NoHotbarSlotsAreNeeded()
        {
            InventoryLoadoutController loadout = Loadout(false, out _);
            Assert.That(loadout.HotbarEnabled, Is.True, "The hotbar is on by default.");
            Assert.That(Reports(loadout, NeedsViews), Is.True, "With the hotbar on, it needs its slots.");
            SetHotbar(loadout, false);
            Assert.That(Reports(loadout, NeedsViews), Is.False, "With the hotbar off, it doesn't.");
        }

        [Test]
        public void TheHelpersSwitch_HidesTheHotbar_AndUndoPutsItBack()
        {
            InventoryLoadoutController loadout = Loadout(true, out GameObject bar);
            Assert.That(loadout.HotbarRoot(), Is.SameAs(bar.transform), "Without an anchor, the hotbar is its slots' parent.");

            InventoryV3HotbarSwitch.Set(loadout, false);
            Assert.That(loadout.HotbarEnabled, Is.False);
            Assert.That(bar.activeSelf, Is.False, "The hotbar is hidden in the scene too.");
            Assert.That(loadout.gameObject.activeSelf, Is.True, "Only the hotbar, never the inventory.");

            Undo.PerformUndo();
            Assert.That(loadout.HotbarEnabled, Is.True, "One undo step puts the setting back…");
            Assert.That(bar.activeSelf, Is.True, "…and shows the hotbar again.");
        }
    }
}
