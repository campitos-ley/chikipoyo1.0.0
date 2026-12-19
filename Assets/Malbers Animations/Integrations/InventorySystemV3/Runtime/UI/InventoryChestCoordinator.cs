using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MalbersAnimations.InventorySystem.V3
{
    public enum InventoryChestGrid
    {
        Player,
        Chest
    }

    [System.Serializable]
    public sealed class InventoryChestEvent : UnityEvent<InventoryChest>
    {
    }

    [DisallowMultipleComponent]
    public sealed class InventoryChestCoordinator : MonoBehaviour
    {
        [SerializeField] private InventoryV3Controller playerInventory;
        public InventoryV3Controller PlayerInventory => playerInventory;
        [SerializeField] private InventoryFeatureShowcaseController featureShowcase;
        [SerializeField] private InventoryChestEvent onChestOpened = new InventoryChestEvent();
        [SerializeField] private InventoryChestEvent onChestClosed = new InventoryChestEvent();
        [SerializeField] private Slider transferQuantitySlider;

        private InventoryChestGrid dragSourceGrid;
        private int dragSourceSlot = -1;

        /// <summary>What the chest screen shows next to the player's bag: a chest, an animal's bags, or null.</summary>
        public IInventoryStorage ActiveStorage { get; private set; }
        /// <summary>The open world chest, or null when nothing or something other than a chest is open.</summary>
        public InventoryChest ActiveChest => ActiveStorage as InventoryChest;
        /// <summary>The open animal's bags, or null.</summary>
        public InventoryCarrier ActiveCarrier => ActiveStorage as InventoryCarrier;
        public event System.Action<InventoryOperationResult> TransferCompleted;
        /// <summary>Raised when any storage opens or closes (chests also raise the On Chest events).</summary>
        public event System.Action<IInventoryStorage> StorageOpened;
        public event System.Action<IInventoryStorage> StorageClosed;

        private void Awake()
        {
            // Older configured prefabs used the pre-rename "03 Chest" path and therefore serialized this reference
            // as null after the panel became "03 Chest Storage". Resolve it defensively so upgraded/customer assets
            // gain exact-quantity controller transfers even before their next editor repair pass.
            if (transferQuantitySlider == null)
            {
                Transform slider = transform.Find(
                    "V3 Feature Mockups/03 Chest Storage/Window/Transfer Quantity Slider");
                transferQuantitySlider = slider != null ? slider.GetComponent<Slider>() : null;
            }
        }

        public void Open(InventoryChest chest) => Open((IInventoryStorage)chest);

        /// <summary>Opens the chest screen with <paramref name="storage"/> next to the player's bag.</summary>
        public void Open(IInventoryStorage storage)
        {
            if (storage == null || storage.Container == null)
            {
                return;
            }

            ActiveStorage = storage;
            featureShowcase?.OpenFeature(3);
            if (storage is InventoryChest chest) onChestOpened.Invoke(chest);
            StorageOpened?.Invoke(storage);
        }

        public void Close(InventoryChest chest) => Close((IInventoryStorage)chest);

        public void Close(IInventoryStorage storage)
        {
            if (storage == null || ActiveStorage != storage)
            {
                return;
            }

            featureShowcase?.CloseFeatures();
            ActiveStorage = null;
            if (storage is InventoryChest chest) onChestClosed.Invoke(chest);
            StorageClosed?.Invoke(storage);
        }

        public InventoryOperationResult QuickTransferPlayerSlot(int playerSlot, int quantity = 0)
        {
            if (ActiveChest != null) return ActiveChest.Deposit(playerInventory.Container, playerSlot, quantity);
            if (ActiveStorage == null) return InventoryOperationResult.Failure(InventoryOperationCode.NoChange, "No chest is open.");
            using InventoryChangeReasons.Scope changeReason = InventoryChangeReasons.Begin(InventoryChangeReason.ChestDeposit);
            return InventoryTransferService.Transfer(playerInventory.Container, ActiveStorage.Container, playerSlot, quantity);
        }

        public InventoryOperationResult QuickTransferChestSlot(int chestSlot, int quantity = 0)
        {
            if (ActiveChest != null) return ActiveChest.Withdraw(playerInventory.Container, chestSlot, quantity);
            if (ActiveStorage == null) return InventoryOperationResult.Failure(InventoryOperationCode.NoChange, "No chest is open.");
            using InventoryChangeReasons.Scope changeReason = InventoryChangeReasons.Begin(InventoryChangeReason.ChestWithdraw);
            return InventoryTransferService.Transfer(ActiveStorage.Container, playerInventory.Container, chestSlot, quantity);
        }

        public void BeginDrag(InventoryChestGrid grid, int slot)
        {
            dragSourceGrid = grid;
            dragSourceSlot = slot;
        }

        public void CancelDrag()
        {
            dragSourceSlot = -1;
        }

        public InventoryOperationResult Drop(InventoryChestGrid destinationGrid, int destinationSlot) =>
            Drop(destinationGrid, destinationSlot, Mathf.RoundToInt(transferQuantitySlider != null ? transferQuantitySlider.value : 0f));

        /// <summary>Drops the dragged stack, moving <paramref name="quantity"/> items (0 moves the whole stack).</summary>
        public InventoryOperationResult Drop(InventoryChestGrid destinationGrid, int destinationSlot, int quantity)
        {
            using InventoryChangeReasons.Scope changeReason = InventoryChangeReasons.Begin(dragSourceGrid == InventoryChestGrid.Player ? InventoryChangeReason.ChestDeposit : InventoryChangeReason.ChestWithdraw);
            if (dragSourceSlot < 0 || ActiveStorage == null)
                return InventoryOperationResult.Failure(InventoryOperationCode.NoChange, "No chest drag is active.");

            InventoryContainer source = dragSourceGrid == InventoryChestGrid.Player
                ? playerInventory.Container : ActiveStorage.Container;
            InventoryContainer destination = destinationGrid == InventoryChestGrid.Player
                ? playerInventory.Container : ActiveStorage.Container;
            InventoryOperationResult result = source == destination
                ? source.Move(dragSourceSlot, destinationSlot, quantity)
                : InventoryTransferService.TransferToSlot(source, destination, dragSourceSlot, destinationSlot, quantity);
            dragSourceSlot = -1;
            TransferCompleted?.Invoke(result);
            return result;
        }

#if UNITY_EDITOR
        public void EditorConfigure(InventoryV3Controller inventory, InventoryFeatureShowcaseController features, Slider quantitySlider = null)
        {
            playerInventory = inventory;
            featureShowcase = features;
            transferQuantitySlider = quantitySlider;
        }
#endif
    }
}
