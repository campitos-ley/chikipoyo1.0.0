using System;
using System.Collections;
using System.IO;
using System.Linq;
using MalbersAnimations.Controller;
using MalbersAnimations.InventorySystem.V3.Integrations;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>
    /// Bramble in the demo (MOUNT_SADDLEBAGS_PLAN): an Animal Controller wolf with its own bags and gear, opened in the
    /// chest screen, slowed when overloaded, never mistaken for the player, and saved with the player.
    /// </summary>
    public sealed class InventoryCarrierPlayModeTests
    {
        private IDisposable storageScope;

        private static InventoryV3Controller Inventory => InventoryV3Controller.Player;
        private static InventoryCarrier Bramble => Object.FindObjectsByType<InventoryCarrier>(FindObjectsSortMode.None).Single(carrier => carrier.DisplayName == "Bramble");
        private static InventoryItemDefinition Item(string id) => Inventory.Catalog.Items.First(item => item != null && item.ItemId == "malbers.v3.demo.animal." + id);

        [UnitySetUp]
        public IEnumerator LoadDemo()
        {
            string root = Path.Combine(Application.temporaryCachePath, "InventoryV3Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            storageScope = InventoryStorageEnvironment.PushScope(root);
            SceneManager.LoadScene("InventoryV3Demo", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Leave()
        {
            yield return InventorySceneChangePlayModeTests.LeaveEmptyScene();
            storageScope?.Dispose();
        }

        [UnityTest]
        public IEnumerator Bramble_StartsWithASaddleAndPack_ShowsThem_AndIsNeverThePlayer()
        {
            InventoryCarrier bramble = Bramble;
            yield return null;
            Assert.That(Inventory, Is.Not.Null);
            Assert.That(Inventory.gameObject, Is.Not.SameAs(bramble.gameObject));
            Assert.That(bramble.Gear.GetEquipped("mount-saddle"), Is.SameAs(Item("worn-saddle")));
            Assert.That(bramble.Gear.GetEquipped("mount-pack"), Is.SameAs(Item("small-pack")));
            Assert.That(bramble.UsableSlots, Is.EqualTo(16 + 8));
            Assert.That(bramble.MaxCarryWeight, Is.EqualTo(90f + 20f).Within(0.01f));

            MalbersEquipmentBridge visuals = bramble.GetComponent<MalbersEquipmentBridge>();
            Assert.That(visuals.VisualInstanceCount, Is.EqualTo(2), "The saddle and the pack show on the wolf.");
            var steveVisuals = GameObject.Find("Steve Player (Inventory V3)").GetComponentInChildren<MalbersEquipmentBridge>(true);
            Assert.That(steveVisuals, Is.Not.SameAs(visuals));

            Stats stats = bramble.GetComponent<Stats>();
            Assert.That(stats.Stat_Get("Stamina").MaxValue, Is.EqualTo(110f).Within(0.01f), "The saddle's Stamina +10 raises the pool.");
        }

        [UnityTest]
        public IEnumerator OpeningTheBags_ShowsThemInTheChestScreen_WithTheGearTab()
        {
            InventoryCarrier bramble = Bramble;
            bramble.Open();
            yield return null;
            InventoryChestCoordinator coordinator = bramble.Coordinator;
            Assert.That(coordinator.ActiveCarrier, Is.SameAs(bramble));
            InventoryChestScreen screen = Object.FindObjectsByType<InventoryChestScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            Assert.That(screen.IsOpen, Is.True);
            Assert.That(screen.Carrier, Is.SameAs(bramble));
            Assert.That(screen.ChestCells.Count, Is.EqualTo(bramble.Container.Capacity));

            screen.ShowGear(true);
            yield return null;
            Assert.That(screen.ShowingGear, Is.True);
            Assert.That(screen.GearRows.Count(row => row.gameObject.activeSelf), Is.EqualTo(5), "Saddle, Head, Barding, Shoes (all four), Pack.");

            // Choosing a saddle in the player's bag puts it on; the old one stays in Bramble's bags.
            Assert.That(Inventory.AddItem(Item("riders-saddle"), 1).Succeeded, Is.True);
            int index = Inventory.Container.FindFirst(Item("riders-saddle").ItemId);
            Assert.That(screen.QuickTransfer(InventoryChestGrid.Player, index).Succeeded, Is.True);
            Assert.That(bramble.Gear.GetEquipped("mount-saddle"), Is.SameAs(Item("riders-saddle")));
            Assert.That(bramble.Container.GetTotalQuantity(Item("worn-saddle").ItemId), Is.EqualTo(1));
            Assert.That(bramble.GetComponent<Stats>().Stat_Get("Stamina").MaxValue, Is.EqualTo(125f).Within(0.01f));

            // Horse gear can't go on the player.
            Assert.That(Inventory.AddItem(Item("iron-chanfron"), 1).Succeeded, Is.True);
            string chanfron = Inventory.Container.GetSlot(Inventory.Container.FindFirst(Item("iron-chanfron").ItemId)).InstanceId;
            Assert.That(Inventory.TrySelectInstance(chanfron), Is.True);
            Assert.That(Inventory.GetComponent<InventoryLoadoutController>().TryEquipSelectedItem(), Is.False);
        }

        [UnityTest]
        public IEnumerator Overloaded_Bramble_Walks_AndRecovers()
        {
            InventoryCarrier bramble = Bramble;
            MalbersEncumbranceBridge encumbrance = bramble.GetComponent<MalbersEncumbranceBridge>();
            MalbersEncumbranceBridge playerEncumbrance = GameObject.Find("Steve Player (Inventory V3)").GetComponentInChildren<MalbersEncumbranceBridge>(true);
            InventoryItemDefinition ore = Inventory.Catalog.Items.First(item => item != null && item.name == "IronOre");
            yield return null;
            Assert.That(encumbrance.IsEncumbered, Is.False);

            int perStack = ore.StackLimit;
            int stacks = Mathf.CeilToInt((bramble.MaxCarryWeight + 5f) / (ore.Weight * perStack));
            for (int i = 0; i < stacks; i++) bramble.Container.Add(ore, perStack);
            yield return null;
            Assert.That(bramble.IsOverloaded, Is.True);
            Assert.That(encumbrance.IsEncumbered, Is.True);
            Assert.That(bramble.GetComponent<MAnimal>().CanSprint, Is.False);
            if (playerEncumbrance != null) Assert.That(playerEncumbrance.IsEncumbered, Is.False, "Only the wolf is slowed.");

            bramble.Container.Remove(ore.ItemId, bramble.Container.GetTotalQuantity(ore.ItemId));
            yield return null;
            Assert.That(encumbrance.IsEncumbered, Is.False);
        }

        [UnityTest]
        public IEnumerator BramblesBags_AreSavedWithThePlayer_AndComeBack()
        {
            InventoryCarrier bramble = Bramble;
            InventoryItemDefinition apple = Inventory.Catalog.Items.First(item => item != null && item.name == "RedApple");
            int before = bramble.Container.GetTotalQuantity(apple.ItemId);
            bramble.Container.Add(apple, 3);
            InventoryPersistenceCoordinator persistence = Object.FindFirstObjectByType<InventoryPersistenceCoordinator>();
            Assert.That(persistence.Save().Succeeded, Is.True);

            bramble.Container.Remove(apple.ItemId, bramble.Container.GetTotalQuantity(apple.ItemId));
            Assert.That(persistence.Load().Succeeded, Is.True);
            yield return null;

            Assert.That(Bramble.Container.GetTotalQuantity(apple.ItemId), Is.EqualTo(before + 3));
        }
    }
}
