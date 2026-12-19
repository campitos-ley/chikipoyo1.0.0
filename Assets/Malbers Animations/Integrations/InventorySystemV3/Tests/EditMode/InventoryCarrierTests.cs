using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>Animals that carry things (MOUNT_SADDLEBAGS_PLAN, rows MS01–MS07): bags, gear, packs, saves.</summary>
    public sealed class InventoryCarrierTests
    {
        private readonly List<Object> created = new List<Object>();
        private InventoryEquipmentProfile horse;
        private InventoryEquipmentSlotDefinition saddleSlot, packSlot, playerHead;
        private InventoryItemDefinition ore, saddle, largePack, helmet;
        private InventoryCarrierPackAction packAction;
        private InventoryItemCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            saddleSlot = Slot("mount-saddle", "Saddle");
            packSlot = Slot("mount-pack", "Pack");
            playerHead = Slot("head", "Head");
            horse = ScriptableObject.CreateInstance<InventoryEquipmentProfile>();
            created.Add(horse);
            horse.EditorSetSlots(new[] { saddleSlot, packSlot });

            ore = Item("ore", "Iron Ore", null, 2f, true);
            saddle = Item("saddle", "Rider's Saddle", saddleSlot, 9f);
            saddle.EditorSetWorkbenchRules(stats: InventoryStatBlock.Of("Stamina", 25f));
            largePack = Item("pack", "Large Pack", packSlot, 3f);
            packAction = ScriptableObject.CreateInstance<InventoryCarrierPackAction>();
            created.Add(packAction);
            packAction.EditorSetData(16, 40f);
            largePack.EditorSetActions(null, new InventoryItemAction[] { packAction }, null, null, null);
            helmet = Item("helmet", "Iron Helmet", playerHead, 2f);
            catalog = ScriptableObject.CreateInstance<InventoryItemCatalog>();
            created.Add(catalog);
            catalog.EditorSetItems(new[] { ore, saddle, largePack, helmet });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object value in created) if (value != null) Object.DestroyImmediate(value);
            created.Clear();
        }

        // ─── MS01 · never the player ──────────────────────────────────────────────────────────────────────────

        [Test]
        public void Carrier_IsNeverAnInventoryController()
        {
            InventoryCarrier carrier = Carrier(8, 120f);
            Assert.That(carrier.GetComponent<InventoryV3Controller>(), Is.Null);
            Assert.That(typeof(InventoryCarrier).IsSubclassOf(typeof(InventoryV3Controller)), Is.False);
            Assert.That(InventoryV3Controller.Player, Is.Not.SameAs(carrier));
        }

        [Test]
        public void Registry_FindsTheRiddenOneFirst_ThenTheNearestInReach()
        {
            InventoryCarrier near = Carrier(8, 0f);
            InventoryCarrier far = Carrier(8, 0f);
            near.transform.position = new Vector3(2f, 0f, 0f);
            far.transform.position = new Vector3(3.5f, 0f, 0f);
            InventoryCarrierRegistry.Register(near);
            InventoryCarrierRegistry.Register(far);
            try
            {
                Assert.That(InventoryCarrierRegistry.NearestInReach(Vector3.zero), Is.SameAs(near));
                Assert.That(InventoryCarrierRegistry.NearestInReach(new Vector3(50f, 0f, 0f)), Is.Null);
                InventoryCarrierRegistry.RiddenAnimal = far.gameObject;
                Assert.That(InventoryCarrierRegistry.Active(Vector3.zero), Is.SameAs(far));
            }
            finally
            {
                InventoryCarrierRegistry.RiddenAnimal = null;
                InventoryCarrierRegistry.Unregister(near);
                InventoryCarrierRegistry.Unregister(far);
            }
        }

        // ─── MS02/MS03 · storage and load ─────────────────────────────────────────────────────────────────────

        [Test]
        public void Carrier_IsAStorage_WithItsOwnLimit_AndNeverRefusesWeight()
        {
            InventoryCarrier carrier = Carrier(8, 10f);
            IInventoryStorage storage = carrier;
            Assert.That(storage.Container, Is.SameAs(carrier.Container));
            Assert.That(storage.StorageTitle, Is.EqualTo("Bramble"));

            var player = new InventoryContainer(8);
            player.Add(ore, 20);
            InventoryOperationResult moved = InventoryTransferService.Transfer(player, carrier.Container, 0, 0);

            Assert.That(moved.QuantityChanged, Is.EqualTo(20), "Weight never blocks a move into the bags.");
            Assert.That(carrier.CarryWeight, Is.EqualTo(40f).Within(0.001f));
            Assert.That(carrier.IsOverweight, Is.True);
            Assert.That(carrier.IsOverloaded, Is.True);
        }

        // ─── MS06 · gear ──────────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void Equip_MovesTheItemIntoTheAnimalsBag_AndAddsItsStats()
        {
            InventoryCarrier carrier = Carrier(8, 120f);
            var receiver = carrier.gameObject.AddComponent<Receiver>();
            var player = new InventoryContainer(8);
            player.Add(saddle, 1);

            InventoryOperationResult result = carrier.Equip(player, 0);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(player.OccupiedSlotCount, Is.Zero);
            Assert.That(carrier.Gear.GetEquipped("mount-saddle"), Is.SameAs(saddle));
            Assert.That(carrier.Container.GetTotalQuantity("saddle"), Is.EqualTo(1), "Worn gear stays in the animal's bag.");
            Assert.That(carrier.CarryWeight, Is.EqualTo(9f).Within(0.001f), "Worn gear weighs on the animal.");
            Assert.That(receiver.Value, Is.EqualTo(25f).Within(0.001f));

            Assert.That(carrier.Unequip("mount-saddle").Succeeded, Is.True);
            Assert.That(receiver.Value, Is.EqualTo(0f).Within(0.001f), "Unequipping returns the stat exactly.");
            Assert.That(carrier.Container.GetTotalQuantity("saddle"), Is.EqualTo(1));
        }

        [Test]
        public void PlayerGear_CannotGoOnTheAnimal_AndHorseGearCannotGoOnThePlayer()
        {
            InventoryCarrier carrier = Carrier(8, 120f);
            var player = new InventoryContainer(8);
            player.Add(helmet, 1);

            InventoryOperationResult result = carrier.Equip(player, 0);
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("Bramble"));
            Assert.That(player.GetTotalQuantity("helmet"), Is.EqualTo(1), "Nothing moved.");

            var playerProfile = ScriptableObject.CreateInstance<InventoryEquipmentProfile>();
            created.Add(playerProfile);
            playerProfile.EditorSetSlots(new[] { playerHead });
            Assert.That(new EquipmentLoadout(playerProfile).Equip(saddle, "s-1", "mount-saddle").Succeeded, Is.False);
        }

        [Test]
        public void TakingWornGearOutOfTheBags_TakesItOffFirst()
        {
            InventoryCarrier carrier = Carrier(8, 120f);
            var receiver = carrier.gameObject.AddComponent<Receiver>();
            var player = new InventoryContainer(8);
            player.Add(saddle, 1);
            carrier.Equip(player, 0);
            int index = carrier.Container.FindFirst("saddle");

            InventoryTransferService.Transfer(carrier.Container, player, index, 0);

            Assert.That(carrier.Gear.GetEquipped("mount-saddle"), Is.Null);
            Assert.That(receiver.Value, Is.EqualTo(0f).Within(0.001f));
            Assert.That(player.GetTotalQuantity("saddle"), Is.EqualTo(1));
        }

        // ─── MS07 · packs ─────────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void Pack_GrowsTheBag_AndTakingItOff_NeverLosesAnItem()
        {
            InventoryCarrier carrier = Carrier(4, 20f);
            var player = new InventoryContainer(30);
            player.Add(largePack, 1);
            Assert.That(carrier.Equip(player, 0).Succeeded, Is.True);
            Assert.That(carrier.Container.Capacity, Is.EqualTo(20));
            Assert.That(carrier.MaxCarryWeight, Is.EqualTo(60f).Within(0.001f));

            // Fill most of the bigger bag with single, unstackable copies.
            var loose = new List<InventoryItemDefinition>();
            for (int i = 0; i < 10; i++)
            {
                InventoryItemDefinition trinket = Item("trinket-" + i, "Trinket " + i, null, 0.5f);
                loose.Add(trinket);
                carrier.Container.Add(trinket, 1);
            }
            int before = carrier.Container.Slots.Count(slot => !slot.IsEmpty);

            Assert.That(carrier.Unequip("mount-pack").Succeeded, Is.True);

            Assert.That(carrier.Container.Slots.Count(slot => !slot.IsEmpty), Is.EqualTo(before), "Nothing is dropped.");
            Assert.That(carrier.Container.Capacity, Is.EqualTo(before));
            Assert.That(carrier.UsableSlots, Is.EqualTo(4));
            Assert.That(carrier.OverSlots, Is.EqualTo(before - 4));
            Assert.That(carrier.IsOverweight, Is.True, "Over slots slow the animal down.");

            // Taking items out of the over slots shrinks the bag back.
            for (int i = carrier.Container.Capacity - 1; i >= 0 && carrier.OverSlots > 0; i--)
                if (!carrier.Container.GetSlot(i).IsEmpty) InventoryTransferService.Transfer(carrier.Container, player, i, 0);
            Assert.That(carrier.Container.Capacity, Is.EqualTo(4));
            Assert.That(carrier.OverSlots, Is.Zero);
        }

        [Test]
        public void ShrinkTo_MovesItemsIntoFreeSlotsFirst()
        {
            var bag = new InventoryContainer(4);
            bag.Grow(4);
            bag.Add(ore, 1); // slot 0
            bag.Move(0, 6);
            Assert.That(bag.GetSlot(6).IsEmpty, Is.False);

            Assert.That(bag.ShrinkTo(4), Is.EqualTo(4));
            Assert.That(bag.GetTotalQuantity("ore"), Is.EqualTo(1));
        }

        // ─── MS04 · saves ─────────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void Save_RoundTripsTheBagGearAndPack()
        {
            InventoryCarrier carrier = Carrier(4, 20f);
            var player = new InventoryContainer(8);
            player.Add(largePack, 1);
            player.Add(saddle, 1);
            carrier.Equip(player, 0);
            carrier.Equip(player, player.FindFirst("saddle"));
            carrier.Container.Add(ore, 7);
            carrier.SetFallen(true);
            string json = carrier.CaptureState();

            InventoryCarrier copy = Carrier(4, 20f);
            var receiver = copy.gameObject.AddComponent<Receiver>();
            Assert.That(copy.TryRestoreState(json, catalog, out string error), Is.True, error);

            Assert.That(copy.Container.Capacity, Is.EqualTo(20));
            Assert.That(copy.Container.GetTotalQuantity("ore"), Is.EqualTo(7));
            Assert.That(copy.Gear.GetEquipped("mount-pack"), Is.SameAs(largePack));
            Assert.That(copy.Gear.GetEquipped("mount-saddle"), Is.SameAs(saddle));
            Assert.That(copy.IsFallen, Is.True);
            Assert.That(receiver.Value, Is.EqualTo(25f).Within(0.001f), "Loaded gear applies its stats once.");
        }

        [Test]
        public void Save_ABadRecordChangesNothing()
        {
            InventoryCarrier carrier = Carrier(4, 20f);
            carrier.Container.Add(ore, 3);
            Assert.That(carrier.TryRestoreState("{\"bag\":{\"schemaVersion\":5,\"capacity\":4,\"slots\":[{\"slotIndex\":0,\"itemId\":\"nope\",\"quantity\":1}]}}", catalog, out _), Is.False);
            Assert.That(carrier.Container.GetTotalQuantity("ore"), Is.EqualTo(3));
        }

        [Test]
        public void Carrier_SavesInTheSharedSection_NotItsScene()
        {
            InventoryCarrier carrier = Carrier(4, 20f);
            Assert.That(carrier, Is.InstanceOf<IInventoryTravellingState>());
            Assert.That(InventorySceneKeys.KeyFor(carrier), Is.EqualTo(InventorySceneKeys.TravellingKey));
            var chest = new GameObject("Chest").AddComponent<InventoryChest>();
            created.Add(chest.gameObject);
            Assert.That(InventorySceneKeys.KeyFor(chest), Is.Not.EqualTo(InventorySceneKeys.TravellingKey));
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────────────────────────────────

        private InventoryCarrier Carrier(int slots, float carry)
        {
            var go = new GameObject("Bramble Test");
            created.Add(go);
            var carrier = go.AddComponent<InventoryCarrier>();
            carrier.EditorConfigure("carrier-" + created.Count, "Bramble", InventoryCarrierKind.RidingHorse, slots, carry, horse, catalog);
            return carrier;
        }

        private InventoryEquipmentSlotDefinition Slot(string id, string label)
        {
            var slot = ScriptableObject.CreateInstance<InventoryEquipmentSlotDefinition>();
            created.Add(slot);
            slot.EditorSetData(id, label, InventoryEquipmentSlot.None, InventoryEquipmentPresentationMode.SkinnedMesh, string.Empty, true);
            return slot;
        }

        private InventoryItemDefinition Item(string id, string name, InventoryEquipmentSlotDefinition slot, float weight, bool stackable = false)
        {
            var item = ScriptableObject.CreateInstance<InventoryItemDefinition>();
            created.Add(item);
            item.EditorSetData(id, name, string.Empty, null, slot != null ? InventoryItemCategory.Armour : InventoryItemCategory.Resource,
                InventoryItemRarity.Common, stackable, stackable ? 99 : 1, weight, false, true, string.Empty, InventoryEquipmentSlot.None,
                true, true, 0, 0, 0, true, null, null, null, slot);
            return item;
        }

        private sealed class Receiver : MonoBehaviour, IInventoryStatReceiver
        {
            public float Value { get; private set; }
            public bool CanModifyStat(string statId, InventoryStatOperation operation, float value, out string reason) { reason = string.Empty; return true; }
            public void ModifyStat(string statId, InventoryStatOperation operation, float value) => Value += value;
        }
    }
}
