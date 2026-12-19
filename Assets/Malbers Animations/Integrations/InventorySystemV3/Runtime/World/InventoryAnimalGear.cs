namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Tells animal gear (saddles, barding, packs) apart from the player's, for wording. No item field decides it: the
    /// slot does. An item is animal gear when its slot id starts with "mount-" (the shipped Horse and Pack animal
    /// profiles) or when an animal in the scene has that slot in its gear profile.
    /// </summary>
    public static class InventoryAnimalGear
    {
        public const string SlotPrefix = "mount-";

        public static bool IsAnimalGear(InventoryItemDefinition item)
        {
            if (item == null || !item.IsEquippable) return false;
            string slotId = item.EquipmentSlotId;
            if (slotId.StartsWith(SlotPrefix, System.StringComparison.Ordinal)) return true;
            foreach (InventoryCarrier carrier in InventoryCarrierRegistry.All)
                if (carrier != null && carrier.GearProfile != null && carrier.GearProfile.Find(slotId) != null) return true;
            return false;
        }

        public const string HoofPrefix = "mount-hoof-";

        /// <summary>Slots shown as one row in the Gear tab (the four hooves), or null for a slot of its own.</summary>
        public static string GroupKey(string slotId) =>
            slotId != null && slotId.StartsWith(HoofPrefix, System.StringComparison.Ordinal) ? HoofPrefix : null;

        /// <summary>The name a Gear tab row shows: "Shoes (all four)" for the hooves, else the slot's name.</summary>
        public static string GroupLabel(InventoryEquipmentSlotDefinition slot) =>
            slot == null ? string.Empty
            : GroupKey(slot.SlotId) != null ? InventoryLocalization.Get("inventory-v3.carrier.shoes", "Shoes (all four)")
            : slot.DisplayName;

        /// <summary>"Animal gear · Saddle".</summary>
        public static string Label(InventoryItemDefinition item)
        {
            string slot = item.EquipmentSlotDefinition != null ? GroupLabel(item.EquipmentSlotDefinition) : item.EquipmentSlotId;
            return InventoryLocalization.Format("inventory-v3.carrier.gear-label", "Animal gear · {0}", slot);
        }

        /// <summary>What the player is told when they try to wear it themselves.</summary>
        public static string Refusal(InventoryItemDefinition item) =>
            InventoryLocalization.Format("inventory-v3.carrier.only-animals",
                "Only an animal can wear {0}. Open its bags and choose Gear.", item != null ? item.DisplayName : string.Empty);
    }
}
