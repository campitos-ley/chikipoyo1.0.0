using System.Collections.Generic;
using System.Linq;
using MalbersAnimations.InventorySystem.V3.Editor;
using NUnit.Framework;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>The Helper's "Animal that carries things" setup and its health checks (MOUNT_SADDLEBAGS_PLAN, MS05, MS12, MS14, MS15).</summary>
    public sealed class InventoryCarrierSetupTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object value in created) if (value != null) Object.DestroyImmediate(value);
            created.Clear();
        }

        [Test]
        public void ShippedProfiles_HaveTheAnimalSlots_WithBones()
        {
            InventoryEquipmentProfile horse = InventoryV3CarrierSetup.Profile(InventoryV3CarrierPreset.RidingHorse);
            InventoryEquipmentProfile pack = InventoryV3CarrierSetup.Profile(InventoryV3CarrierPreset.PackAnimal);
            Assert.That(horse, Is.Not.Null);
            Assert.That(pack, Is.Not.Null);
            Assert.That(InventoryV3CarrierSetup.Profile(InventoryV3CarrierPreset.Companion), Is.Null, "A companion has bags only.");
            Assert.That(horse.Slots.Select(slot => slot.SlotId), Is.EquivalentTo(InventoryV3CarrierSetup.Slots.Select(slot => slot.id)));
            Assert.That(pack.Find("mount-head"), Is.Null);
            Assert.That(pack.Find("mount-pack"), Is.Not.Null);
            foreach (InventoryEquipmentSlotDefinition slot in horse.Slots)
            {
                Assert.That(slot.SlotId, Does.StartWith(InventoryAnimalGear.SlotPrefix));
                Assert.That(slot.CharacterAnchorName, Is.Not.Empty, slot.SlotId);
            }
        }

        [Test]
        public void Setup_RefusesAnythingThatIsNotAnAnimal()
        {
            Assert.That(InventoryV3CarrierSetup.Problem(null), Does.Contain("Select"));
            var crate = new GameObject("Crate");
            created.Add(crate);
            Assert.That(InventoryV3CarrierSetup.Problem(crate), Does.Contain("Animal Controller"));
            List<InventoryV3CarrierSetupLine> lines = InventoryV3CarrierSetup.Make(crate, InventoryV3CarrierPreset.RidingHorse);
            Assert.That(lines.Single().Ok, Is.False);
            Assert.That(crate.GetComponent<InventoryCarrier>(), Is.Null, "Nothing was added.");
        }

        [Test]
        public void DemoAnimalGear_IsAnimalGear_AndShoesCoverAllFourHooves()
        {
            InventoryItemDefinition shoes = InventoryV3DemoAnimalGear.Item("IronHorseshoes");
            InventoryItemDefinition saddle = InventoryV3DemoAnimalGear.Item("WornSaddle");
            InventoryItemDefinition pack = InventoryV3DemoAnimalGear.Item("LargePack");
            Assert.That(shoes, Is.Not.Null);
            Assert.That(InventoryAnimalGear.IsAnimalGear(saddle), Is.True);
            Assert.That(InventoryAnimalGear.Label(shoes), Does.Contain("Shoes"));
            Assert.That(shoes.CoveredSlotIds.Count, Is.EqualTo(4));
            Assert.That(pack.GetActions(InventoryItemActionPhase.Equip).OfType<InventoryCarrierPackAction>().Single().ExtraSlots, Is.EqualTo(16));

            var playerProfile = ScriptableObject.CreateInstance<InventoryEquipmentProfile>();
            created.Add(playerProfile);
            InventoryLoadoutOperationResult refused = new EquipmentLoadout(playerProfile).Equip(saddle, "s-1", saddle.EquipmentSlotId);
            Assert.That(refused.Succeeded, Is.False);
            Assert.That(refused.Message, Does.Contain("Only an animal"));
        }

        [Test]
        public void HealthCheck_FlagsADuplicateAnimalId_AndACarrierOffAnAnimal()
        {
            var first = new GameObject("First").AddComponent<InventoryCarrier>();
            var second = new GameObject("Second").AddComponent<InventoryCarrier>();
            created.Add(first.gameObject);
            created.Add(second.gameObject);
            first.EditorConfigure("same-id", "First", InventoryCarrierKind.Companion, 4, 0f, null, null);
            second.EditorConfigure("same-id", "Second", InventoryCarrierKind.Companion, 4, 0f, null, null);

            List<string> ids = InventoryV3PeripheralValidationService.Validate(first).Issues.Select(issue => issue.Id).ToList();
            Assert.That(ids, Does.Contain(InventoryV3PeripheralValidationService.DuplicateIdentity));
            Assert.That(ids, Does.Contain(InventoryV3PeripheralValidationService.CarrierNotAnimal));
        }
    }
}
