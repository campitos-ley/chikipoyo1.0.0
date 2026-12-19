using UnityEngine;
using UnityEngine.Events;

namespace MalbersAnimations.InventorySystem.V3
{
    public enum InventoryInteractionKind
    {
        Item,
        Chest,
        Loot,
        Shop,
        Cooking,
        Currency,
        Dialogue,
        Other,
        // Appended: never reorder, values are serialized.
        Station,
        /// <summary>An animal's saddlebags (<see cref="InventoryCarrier"/>).</summary>
        Carrier
    }

    [DisallowMultipleComponent]
    public sealed class InventoryWorldInteractable : MonoBehaviour
    {
        [SerializeField] private InventoryInteractionKind kind;
        [SerializeField] private string title = "Interact";
        [SerializeField, TextArea] private string description;
        [SerializeField] private InventoryWorldItem worldItem;
        [SerializeField] private InventoryChest chest;
        [SerializeField] private InventoryLootBag lootBag;
        [SerializeField] private InventoryVendor vendor;
        [SerializeField] private InventoryCookingStation cookingStation;
        [SerializeField] private InventoryCraftingStation craftingStation;
        [SerializeField] private InventoryCurrencyPickup currencyPickup;
        [SerializeField] private InventoryCarrier carrier;
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        public InventoryInteractionKind Kind => kind;
        /// <summary>The prompt text. An animal's says what opening it does and whose bags they are.</summary>
        public string Title => kind == InventoryInteractionKind.Carrier && carrier != null
            ? (InventoryCarrierRegistry.InteractMounts(carrier)
                ? InventoryLocalization.Format("inventory-v3.carrier.ride", "Ride {0}", carrier.DisplayName)
                : carrier.IsFallen
                ? InventoryLocalization.Format("inventory-v3.carrier.search", "Search saddlebags · {0}", carrier.DisplayName)
                : InventoryLocalization.Format("inventory-v3.carrier.open", "Open saddlebags · {0}", carrier.DisplayName))
            : title;
        public InventoryCarrier Carrier => carrier;
        public string Description => kind == InventoryInteractionKind.Carrier && InventoryCarrierRegistry.InteractMounts(carrier)
            ? InventoryLocalization.Format("inventory-v3.carrier.ride-detail", "Hold {0} to open the saddlebags", InventoryCarrierRegistry.OpenButton)
            : description;
        public InventoryChest Chest => chest;
        public InventoryCraftingStation CraftingStation => craftingStation;
        public InventoryVendor Vendor => vendor;
        public InventoryLootBag LootBag => lootBag;

        /// <summary>Uses the target that matches <see cref="Kind"/> (a target left over from another kind is ignored), then raises On Interact.</summary>
        public void Interact()
        {
            switch (kind)
            {
                case InventoryInteractionKind.Item: if (worldItem != null) worldItem.PickUp(); break;
                case InventoryInteractionKind.Chest: if (chest != null) chest.Open(); break;
                case InventoryInteractionKind.Loot: if (lootBag != null) lootBag.Open(); break;
                case InventoryInteractionKind.Shop: if (vendor != null) vendor.Open(); break;
                case InventoryInteractionKind.Cooking: if (cookingStation != null) cookingStation.Open(); break;
                case InventoryInteractionKind.Station: if (craftingStation != null) craftingStation.Open(); break;
                case InventoryInteractionKind.Currency: if (currencyPickup != null) currencyPickup.Collect(); break;
                case InventoryInteractionKind.Carrier:
                    // Beside an animal the player can ride, the same button gets on it (the riding system does that).
                    if (InventoryCarrierRegistry.InteractMounts(carrier)) return;
                    if (carrier != null) carrier.Open();
                    break;
            }
            onInteract.Invoke();
        }

        /// <summary>Sets what this opens, for interactables created at runtime (loot bags and bodies).</summary>
        public void Configure(
            InventoryInteractionKind interactionKind,
            string displayTitle,
            string detail,
            Component target)
        {
            kind = interactionKind;
            title = displayTitle;
            description = detail;
            worldItem = target as InventoryWorldItem;
            chest = target as InventoryChest;
            lootBag = target as InventoryLootBag;
            vendor = target as InventoryVendor;
            cookingStation = target as InventoryCookingStation;
            craftingStation = target as InventoryCraftingStation;
            currencyPickup = target as InventoryCurrencyPickup;
            carrier = target as InventoryCarrier;
        }

        /// <summary>A bag or body title that follows what it holds, set by the prompt card.</summary>
        public void SetTitle(string value) => title = value;

#if UNITY_EDITOR
        public void EditorConfigure(
            InventoryInteractionKind interactionKind,
            string displayTitle,
            string detail,
            Component target)
        {
            kind = interactionKind;
            title = displayTitle;
            description = detail;
            worldItem = target as InventoryWorldItem;
            chest = target as InventoryChest;
            lootBag = target as InventoryLootBag;
            vendor = target as InventoryVendor;
            cookingStation = target as InventoryCookingStation;
            craftingStation = target as InventoryCraftingStation;
            currencyPickup = target as InventoryCurrencyPickup;
            carrier = target as InventoryCarrier;
        }
#endif
    }
}
