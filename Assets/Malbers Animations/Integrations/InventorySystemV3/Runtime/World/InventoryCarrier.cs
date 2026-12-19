using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>What kind of animal a carrier is. Used for wording and the Gear tab's outline.</summary>
    public enum InventoryCarrierKind
    {
        RidingHorse,
        PackAnimal,
        Companion
    }

    /// <summary>
    /// Gives an animal its own bag ("saddlebags") and, optionally, its own gear slots. The player opens it next to the
    /// animal, or while riding it when a riding system is present, in the same two-panel screen chests use. It is never
    /// an <see cref="InventoryV3Controller"/>, so nothing that looks for the player can find it. Its bag travels with the
    /// player between scenes: the same id in two scenes is the same animal.
    /// Worn gear stays in the animal's own bag, the same way the player's equipped items stay in the player's bag, so it
    /// counts toward the animal's load.
    /// </summary>
    [InventoryDescription("Gives an animal its own saddlebags and gear slots")]
    [AddComponentMenu("Malbers/Inventory V3/Inventory Carrier")]
    [DisallowMultipleComponent]
    public sealed class InventoryCarrier : MonoBehaviour, IInventoryStorage, IInventoryCarryWeightSource, IInventoryTravellingState
    {
        public const string Kind = "carrier";

        [Tooltip("Unique and stable. Generated automatically; the saved bag is found again by it, in every scene.")]
        [SerializeField] private string carrierId;
        [SerializeField] private string displayName = "Bramble";
        [SerializeField] private InventoryCarrierKind kind = InventoryCarrierKind.RidingHorse;
        [Tooltip("Bag slots without a pack.")]
        [SerializeField, Min(1)] private int slots = 24;
        [Tooltip("Kilograms the animal carries without slowing down, before packs. 0 means no limit.")]
        [SerializeField, Min(0f)] private float maxCarryWeight = 120f;
        [Tooltip("Optional. The gear slots this animal has, for example the Horse profile. Empty: bag only.")]
        [SerializeField] private InventoryEquipmentProfile gearProfile;
        [SerializeField] private InventoryItemCatalog catalog;
        [Tooltip("Optional. Found in the scene when empty.")]
        [SerializeField] private InventoryChestCoordinator coordinator;
        [Tooltip("Where gear bonuses go (its Stats). Empty: this object.")]
        [SerializeField] private GameObject statActor;
        [Tooltip("How close the player must be to open the bags on foot, in metres.")]
        [SerializeField, Min(0.5f)] private float reach = 4f;
        [Tooltip("When the player's bag is full, pickups go to these bags while riding or within reach.")]
        [SerializeField] private bool overflowWhenFull = true;
        [SerializeField] private List<InventorySeedEntry> startingItems = new List<InventorySeedEntry>();
        [Tooltip("Worn from the start. Each must fit a slot in the gear profile.")]
        [SerializeField] private List<InventoryItemDefinition> startingGear = new List<InventoryItemDefinition>();
        [SerializeField] private UnityEvent onOpened = new UnityEvent();
        [SerializeField] private UnityEvent onClosed = new UnityEvent();
        [SerializeField] private UnityEvent onOverloaded = new UnityEvent();
        [SerializeField] private UnityEvent onRecovered = new UnityEvent();
        [SerializeField] private UnityEvent onFallen = new UnityEvent();

        private InventoryContainer container;
        private EquipmentLoadout gear;
        private readonly InventoryInstanceStatService statService = new InventoryInstanceStatService();
        private readonly Dictionary<string, InventoryStatTotals> appliedStats = new Dictionary<string, InventoryStatTotals>(StringComparer.Ordinal);
        private bool initialized;
        private bool restoring;
        private bool overloaded;
        private bool fallen;

        public string CarrierId => carrierId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
        public InventoryCarrierKind CarrierKind => kind;
        public InventoryContainer Container { get { EnsureInitialized(); return container; } }
        /// <summary>The animal's gear slots, or null when it has no gear profile.</summary>
        public EquipmentLoadout Gear { get { EnsureInitialized(); return gear; } }
        public InventoryEquipmentProfile GearProfile => gearProfile;
        public bool HasGear => gearProfile != null && gearProfile.Slots.Count > 0;
        public float Reach => reach;
        public bool OverflowWhenFull => overflowWhenFull;
        public GameObject StatActor => statActor != null ? statActor : gameObject;
        public InventoryItemCatalog Catalog => catalog;
        public bool IsFallen => fallen;
        public bool IsOverloaded => overloaded;

        /// <summary>Bag slots without a pack, as set on the component.</summary>
        public int BaseSlots => slots;
        /// <summary>Kilograms before packs, as set on the component. 0 means no limit.</summary>
        public float BaseCarryWeight => maxCarryWeight;

        /// <summary>Slots the bag has with what is worn now (base + packs). Items past it sit in "over" slots.</summary>
        public int UsableSlots => slots + PackSlots;
        /// <summary>Slots holding items past <see cref="UsableSlots"/> (a pack came off while the bag was full).</summary>
        public int OverSlots { get { EnsureInitialized(); return Mathf.Max(0, container.Capacity - UsableSlots); } }
        public int PackSlots => WornPacks().Sum(pack => pack.ExtraSlots);
        public float PackWeight => WornPacks().Sum(pack => pack.ExtraWeight);

        public float CarryWeight => Container.TotalWeight;
        public float MaxCarryWeight => Container.MaxCarryWeight;
        /// <summary>Over the carry limit, or holding items in over slots. The animal walks until it isn't.</summary>
        public bool IsOverweight => (MaxCarryWeight > 0f && CarryWeight > MaxCarryWeight + 0.0001f) || OverSlots > 0;
        string IInventoryCarryWeightSource.CarrierDisplayName => DisplayName;

        string IInventoryStorage.StorageId => carrierId;
        public string StorageTitle => DisplayName;
        Component IInventoryStorage.StorageComponent => this;

        /// <summary>Raised after the bag or the gear changes.</summary>
        public event Action Changed;
        public event Action<bool> OverloadChanged;
        public event Action<bool> FallenChanged;

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            container = new InventoryContainer(new InventoryCapacityRules(Mathf.Max(1, slots), null, maxCarryWeight, false));
            gear = new EquipmentLoadout(gearProfile);
            container.Changed += HandleContainerChanged;
            gear.Changed += HandleGearChanged;
            using (InventoryChangeReasons.Begin(InventoryChangeReason.Restore))
            {
                foreach (InventorySeedEntry seed in startingItems)
                    if (seed?.Item != null) container.Add(seed.Item, seed.Quantity);
                foreach (InventoryItemDefinition item in startingGear)
                    if (item != null) SeedGear(item);
            }
            ApplyPacks();
            RefreshStats();
            EvaluateOverload(false);
        }

        private void SeedGear(InventoryItemDefinition item)
        {
            if (!FitsGear(item, out _)) return;
            if (!container.Add(item, 1).Succeeded) return;
            for (int i = container.Capacity - 1; i >= 0; i--)
            {
                InventorySlotState slot = container.GetSlot(i);
                if (slot.IsEmpty || slot.Definition != item || gear.IsInstanceEquipped(slot.InstanceId)) continue;
                gear.Equip(item, slot.InstanceId, item.EquipmentSlotId);
                return;
            }
        }

        private void OnEnable()
        {
            EnsureInitialized();
            InventoryCarrierRegistry.Register(this);
            InventoryWorldStateRegistry.Register(this);
            if (statService.Rules == null) RefreshStats();
        }

        private void OnDisable()
        {
            InventoryWorldStateRegistry.Unregister(this);
            InventoryCarrierRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            RevertStats();
            if (container != null) container.Changed -= HandleContainerChanged;
            if (gear != null) gear.Changed -= HandleGearChanged;
        }

        // ─── Opening ──────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>Opens the bags next to the player's in the chest screen.</summary>
        public void Open()
        {
            InventoryChestCoordinator target = Coordinator;
            if (target == null)
            {
                Debug.LogWarning($"[Inventory V3] '{DisplayName}' has no chest screen to open in. Add the Inventory V3 canvas to the scene.", this);
                return;
            }
            target.Open(this);
            onOpened.Invoke();
        }

        public void Close()
        {
            Coordinator?.Close(this);
            onClosed.Invoke();
        }

        public InventoryChestCoordinator Coordinator
        {
            get
            {
                if (coordinator == null) coordinator = FindFirstObjectByType<InventoryChestCoordinator>();
                return coordinator;
            }
        }

        /// <summary>True when <paramref name="position"/> is close enough to open the bags on foot.</summary>
        public bool InReach(Vector3 position) => (position - transform.position).sqrMagnitude <= reach * reach;

        // ─── Gear ─────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>True when <paramref name="item"/> has a slot in this animal's gear profile.</summary>
        public bool FitsGear(InventoryItemDefinition item, out string reason)
        {
            reason = null;
            if (item == null || !item.IsEquippable)
            {
                reason = InventoryLocalization.Get("inventory-v3.carrier.not-gear", "This can't be worn.");
                return false;
            }
            if (!HasGear || gearProfile.Find(item.EquipmentSlotId) == null)
            {
                reason = InventoryLocalization.Format("inventory-v3.carrier.wrong-gear", "{0} can't wear this.", DisplayName);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Puts the item in <paramref name="slotIndex"/> of <paramref name="from"/> on the animal. An item from another bag
        /// moves into the animal's bag first. Whatever was in the way comes off and stays in the animal's bag.
        /// </summary>
        public InventoryOperationResult Equip(InventoryContainer from, int slotIndex)
        {
            EnsureInitialized();
            InventorySlotState slot = from != null && slotIndex >= 0 && slotIndex < from.Capacity ? from.GetSlot(slotIndex) : null;
            if (slot == null || slot.IsEmpty)
                return InventoryOperationResult.Failure(InventoryOperationCode.MissingItem, "The slot is empty.");
            InventoryItemDefinition item = slot.Definition;
            if (!FitsGear(item, out string reason))
                return InventoryOperationResult.Failure(InventoryOperationCode.NotUsable, reason);

            string instanceId = slot.InstanceId;
            bool moved = false;
            if (from != container)
            {
                InventoryOperationResult transfer;
                using (InventoryChangeReasons.Begin(InventoryChangeReason.ChestDeposit))
                    transfer = InventoryTransferService.Transfer(from, container, slotIndex, 1);
                if (!transfer.Succeeded)
                    return InventoryOperationResult.Failure(transfer.Code,
                        InventoryLocalization.Format("inventory-v3.carrier.no-room", "There's no room in {0}'s bags.", DisplayName));
                moved = true;
                if (string.IsNullOrEmpty(instanceId) || !container.ContainsInstance(instanceId))
                {
                    int found = -1;
                    for (int i = container.Capacity - 1; i >= 0 && found < 0; i--)
                    {
                        InventorySlotState candidate = container.GetSlot(i);
                        if (!candidate.IsEmpty && candidate.Definition == item && !gear.IsInstanceEquipped(candidate.InstanceId)) found = i;
                    }
                    instanceId = found >= 0 ? container.GetSlot(found).InstanceId : instanceId;
                }
            }

            InventoryLoadoutOperationResult result = gear.Equip(item, instanceId, item.EquipmentSlotId);
            if (!result.Succeeded)
            {
                if (moved && container.TryGetByInstanceId(instanceId, out int back, out _))
                    InventoryTransferService.Transfer(container, from, back, 1);
                return InventoryOperationResult.Failure(InventoryOperationCode.NotUsable, result.Message);
            }

            foreach (EquippedItemReference displaced in result.Displaced)
                RunActions(displaced.Definition, displaced.InstanceId, InventoryItemActionPhase.Unequip);
            RunActions(item, instanceId, InventoryItemActionPhase.Equip);
            return InventoryOperationResult.Success(1);
        }

        /// <summary>Takes off whatever is in <paramref name="slotId"/>. It stays in the animal's bag.</summary>
        public InventoryOperationResult Unequip(string slotId)
        {
            EnsureInitialized();
            EquippedItemReference worn = gear.GetEquippedReference(slotId);
            if (worn.IsEmpty) return InventoryOperationResult.Failure(InventoryOperationCode.NoChange, "Nothing is worn there.");
            InventoryLoadoutOperationResult result = gear.Unequip(gear.ResolveBindingSlot(slotId));
            if (!result.Succeeded) return InventoryOperationResult.Failure(InventoryOperationCode.NoChange, result.Message);
            RunActions(worn.Definition, worn.InstanceId, InventoryItemActionPhase.Unequip);
            return InventoryOperationResult.Success(1);
        }

        /// <summary>True when the copy in <paramref name="slotIndex"/> of the animal's bag is worn.</summary>
        public bool IsWornAt(int slotIndex)
        {
            InventorySlotState slot = container != null && slotIndex >= 0 && slotIndex < container.Capacity ? container.GetSlot(slotIndex) : null;
            return slot != null && !slot.IsEmpty && !string.IsNullOrEmpty(slot.InstanceId) && gear.IsInstanceEquipped(slot.InstanceId);
        }

        private void RunActions(InventoryItemDefinition item, string instanceId, InventoryItemActionPhase phase)
        {
            if (item == null || restoring) return;
            int index = !string.IsNullOrEmpty(instanceId) ? container.FindByInstanceId(instanceId) : -1;
            InventorySlotState slot = index >= 0 ? container.GetSlot(index) : null;
            var context = new InventoryItemActionContext(item, slot, container, index, StatActor, null);
            foreach (InventoryItemAction action in item.GetActions(phase))
            {
                if (action == null) continue;
                try { if (action.CanExecute(context, out _)) action.Execute(context); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        // ─── Packs, stats and load ────────────────────────────────────────────────────────────────────────────────

        private IEnumerable<InventoryCarrierPackAction> WornPacks()
        {
            if (gear == null) yield break;
            foreach (EquipmentSlotSnapshot worn in gear.Capture())
            {
                if (worn.Definition == null) continue;
                foreach (InventoryItemAction action in worn.Definition.GetActions(InventoryItemActionPhase.Equip))
                    if (action is InventoryCarrierPackAction pack) yield return pack;
            }
        }

        // Packs are counted from what is worn, never added and removed, so a save, a load or a missed event can't
        // leave the bag the wrong size.
        private void ApplyPacks()
        {
            container.CarryWeightBonus = PackWeight;
            int usable = UsableSlots;
            if (container.Capacity < usable) container.Grow(usable - container.Capacity);
            else if (container.Capacity > usable) container.ShrinkTo(usable);
        }

        private void HandleContainerChanged()
        {
            // A worn copy that left the bag (taken out, sold, dropped) comes off first, running its Unequip actions.
            var gone = new List<EquippedItemReference>();
            foreach (EquipmentSlotSnapshot worn in gear.Capture())
                if (!string.IsNullOrEmpty(worn.InstanceId) && !container.ContainsInstance(worn.InstanceId))
                    gone.Add(new EquippedItemReference(worn.Definition, worn.InstanceId));
            if (gone.Count > 0)
            {
                gear.PruneUnavailable(reference => reference.IsEmpty || string.IsNullOrEmpty(reference.InstanceId) || container.ContainsInstance(reference.InstanceId));
                foreach (EquippedItemReference reference in gone) RunActions(reference.Definition, null, InventoryItemActionPhase.Unequip);
                return; // The gear change handler finishes the update.
            }
            AfterChange();
        }

        private void HandleGearChanged()
        {
            ApplyPacks();
            AfterChange();
        }

        private void AfterChange()
        {
            // Shrinking the bag compacts the over slots: never lets the bag grow back by itself.
            if (container.Capacity > UsableSlots && !restoring) container.ShrinkTo(UsableSlots);
            RefreshStats();
            EvaluateOverload(true);
            Changed?.Invoke();
            StateChanged?.Invoke();
        }

        /// <summary>Brings the bonuses on the animal's Stats in line with what it wears now.</summary>
        public void RefreshStats()
        {
            if (gear == null || container == null) return;
            var desired = new Dictionary<string, InventoryStatTotals>(StringComparer.Ordinal);
            foreach (EquipmentSlotSnapshot worn in gear.Capture())
            {
                if (string.IsNullOrEmpty(worn.InstanceId) || !container.TryGetByInstanceId(worn.InstanceId, out _, out InventorySlotState slot)) continue;
                InventoryStatTotals totals = statService.Compute(slot);
                if (!totals.IsEmpty) desired[worn.InstanceId] = totals;
            }
            foreach (string instanceId in appliedStats.Keys.Union(desired.Keys).ToList())
            {
                appliedStats.TryGetValue(instanceId, out InventoryStatTotals before);
                desired.TryGetValue(instanceId, out InventoryStatTotals after);
                SendStats(InventoryStatTotals.Difference(before ?? new InventoryStatTotals(), after ?? new InventoryStatTotals()));
                if (after != null) appliedStats[instanceId] = after;
                else appliedStats.Remove(instanceId);
            }
        }

        /// <summary>Everything the animal's gear adds right now.</summary>
        public InventoryStatTotals GearTotals
        {
            get
            {
                var total = new InventoryStatTotals();
                foreach (InventoryStatTotals value in appliedStats.Values) total.Add(value);
                return total;
            }
        }

        private void RevertStats()
        {
            foreach (InventoryStatTotals value in appliedStats.Values)
            {
                var negative = new InventoryStatTotals();
                negative.Add(value, -1f);
                SendStats(negative);
            }
            appliedStats.Clear();
        }

        private void SendStats(InventoryStatTotals delta)
        {
            if (delta == null) return;
            GameObject actor = StatActor;
            IInventoryStatReceiver stats = null;
            IInventoryCombatModifierReceiver combat = null;
            foreach (MonoBehaviour behaviour in actor.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (stats == null && behaviour is IInventoryStatReceiver s) stats = s;
                if (combat == null && behaviour is IInventoryCombatModifierReceiver c) combat = c;
            }
            // Gear gives a bigger pool (maximum and value), not a one-off heal that unequipping would take back.
            var maximum = stats as IInventoryStatMaximumReceiver;
            foreach (KeyValuePair<string, float> pair in delta.Stats)
            {
                if (Mathf.Approximately(pair.Value, 0f)) continue;
                if (maximum != null) maximum.ModifyStatMaximum(pair.Key, pair.Value);
                else stats?.ModifyStat(pair.Key, InventoryStatOperation.Add, pair.Value);
            }
            foreach (KeyValuePair<InventoryCombatModifier, float> pair in delta.Combat)
                if (!Mathf.Approximately(pair.Value, 0f)) combat?.ModifyCombat(pair.Key, pair.Value);
        }

        private void EvaluateOverload(bool announce)
        {
            bool now = IsOverweight;
            if (now == overloaded) return;
            overloaded = now;
            if (now) onOverloaded.Invoke(); else onRecovered.Invoke();
            OverloadChanged?.Invoke(now);
        }

        /// <summary>Marks the animal as fallen (or back up). Its bags stay on it and can still be searched.</summary>
        public void SetFallen(bool value)
        {
            if (fallen == value) return;
            fallen = value;
            if (value) onFallen.Invoke();
            FallenChanged?.Invoke(value);
            StateChanged?.Invoke();
        }

        /// <summary>
        /// Gives an animal created at runtime the id it is saved under. Call it before the animal starts (while it is
        /// inactive); an animal already in the scene keeps its own.
        /// </summary>
        public void AssignId(string id)
        {
            if (!string.IsNullOrWhiteSpace(id) && !isActiveAndEnabled) carrierId = id;
        }

        // ─── Saving ───────────────────────────────────────────────────────────────────────────────────────────────

        [Serializable]
        private sealed class CarrierSaveData
        {
            public int schemaVersion = 1;
            public InventorySaveData bag;
            public InventoryLoadoutSaveData gear;
            public bool fallen;
        }

        public event Action StateChanged;
        public string PersistentId => string.IsNullOrWhiteSpace(carrierId) ? InventoryPersistentIds.FromHierarchy(this) : carrierId;
        string IInventoryWorldState.StateKind => Kind;
        public Scene StateScene => gameObject.scene;
        public bool IsPersistent => container != null;

        public string CaptureState()
        {
            EnsureInitialized();
            var data = new CarrierSaveData
            {
                bag = InventorySaveService.CreateData(container, PersistentId),
                gear = InventoryLoadoutSaveService.CreateData(gear, new HotbarBindings(1)),
                fallen = fallen
            };
            return JsonUtility.ToJson(data);
        }

        public bool TryRestoreState(string json, InventoryItemCatalog itemCatalog, out string error)
        {
            EnsureInitialized();
            CarrierSaveData data;
            try { data = JsonUtility.FromJson<CarrierSaveData>(json); }
            catch (Exception exception) { error = exception.Message; return false; }
            if (data == null || data.bag == null) { error = "The saved bags are missing."; return false; }
            InventoryItemCatalog useCatalog = itemCatalog != null ? itemCatalog : catalog;
            if (useCatalog == null) { error = "No item catalog to load the bags with."; return false; }

            // Check everything on copies first, so a bad save changes nothing.
            string bagJson = JsonUtility.ToJson(data.bag);
            var probeBag = new InventoryContainer(new InventoryCapacityRules(Mathf.Max(1, container.Capacity), null, maxCarryWeight, false));
            InventoryPersistenceResult probe = InventorySaveService.TryApplyJson(bagJson, probeBag, useCatalog);
            if (!probe.Succeeded) { error = probe.Message; return false; }
            string gearJson = data.gear != null ? JsonUtility.ToJson(data.gear) : null;
            if (gearJson != null)
            {
                InventoryPersistenceResult gearProbe = InventoryLoadoutSaveService.TryApplyJson(gearJson, new EquipmentLoadout(gearProfile), new HotbarBindings(1), useCatalog, probeBag);
                if (!gearProbe.Succeeded) { error = gearProbe.Message; return false; }
            }

            RevertStats();
            restoring = true;
            try
            {
                gear.TryRestore(Array.Empty<EquipmentSlotSnapshot>(), out _);
                InventorySaveService.TryApplyJson(bagJson, container, useCatalog);
                if (gearJson != null) InventoryLoadoutSaveService.TryApplyJson(gearJson, gear, new HotbarBindings(1), useCatalog, container);
                fallen = data.fallen;
            }
            finally
            {
                restoring = false;
            }
            ApplyPacks();
            if (container.Capacity > UsableSlots) container.ShrinkTo(UsableSlots);
            RefreshStats();
            EvaluateOverload(false);
            Changed?.Invoke();
            FallenChanged?.Invoke(fallen);
            error = null;
            return true;
        }

#if UNITY_EDITOR
        private void Reset()
        {
            if (InventoryPersistentIds.CanAssignInEditor(this)) carrierId = InventoryPersistentIds.New();
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(carrierId) && InventoryPersistentIds.CanAssignInEditor(this)) carrierId = InventoryPersistentIds.New();
        }

        public void EditorConfigure(string id, string name, InventoryCarrierKind carrierKind, int bagSlots, float carryLimit,
            InventoryEquipmentProfile profile, InventoryItemCatalog itemCatalog, InventoryChestCoordinator chestCoordinator = null,
            IEnumerable<InventorySeedEntry> seeds = null, IEnumerable<InventoryItemDefinition> wornGear = null)
        {
            carrierId = id;
            displayName = name;
            kind = carrierKind;
            slots = Mathf.Max(1, bagSlots);
            maxCarryWeight = Mathf.Max(0f, carryLimit);
            gearProfile = profile;
            catalog = itemCatalog;
            coordinator = chestCoordinator;
            startingItems = seeds != null ? new List<InventorySeedEntry>(seeds) : new List<InventorySeedEntry>();
            startingGear = wornGear != null ? new List<InventoryItemDefinition>(wornGear) : new List<InventoryItemDefinition>();
        }

        public List<InventorySeedEntry> EditorStartingItems() => new List<InventorySeedEntry>(startingItems);
        public List<InventoryItemDefinition> EditorStartingGear() => new List<InventoryItemDefinition>(startingGear);

        public void EditorSetOptions(float reachMetres, bool overflow, GameObject actor = null)
        {
            reach = Mathf.Max(0.5f, reachMetres);
            overflowWhenFull = overflow;
            statActor = actor;
        }
#endif
    }

    /// <summary>Carriers that are enabled now, for "the one I'm riding" and "the nearest in reach".</summary>
    public static class InventoryCarrierRegistry
    {
        private static readonly List<InventoryCarrier> carriers = new List<InventoryCarrier>();

        public static IReadOnlyList<InventoryCarrier> All => carriers;

        /// <summary>Set by a riding integration: the animal the player is riding now, or null.</summary>
        public static GameObject RiddenAnimal { get; set; }

        /// <summary>
        /// Set by a riding integration: the animal the player is standing beside and could get on now, or null. Interact gets on
        /// it then, so its bags open with the riding integration's own button instead (<see cref="OpenButton"/>).
        /// </summary>
        public static GameObject MountableAnimal { get; set; }

        /// <summary>What the riding integration's open-the-bags button is called, for the prompt ("B").</summary>
        public static string OpenButton { get; set; } = "B";

        /// <summary>True when Interact would get on this carrier's animal rather than open its bags (never once it has fallen).</summary>
        public static bool InteractMounts(InventoryCarrier carrier) => carrier != null && !carrier.IsFallen && MountableAnimal != null && On(MountableAnimal) == carrier;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            carriers.Clear();
            RiddenAnimal = null;
            MountableAnimal = null;
            OpenButton = "B";
        }

        public static void Register(InventoryCarrier carrier)
        {
            if (carrier != null && !carriers.Contains(carrier)) carriers.Add(carrier);
        }

        public static void Unregister(InventoryCarrier carrier) => carriers.Remove(carrier);

        /// <summary>The carrier on (or under) <paramref name="animal"/>, or null.</summary>
        public static InventoryCarrier On(GameObject animal) =>
            animal != null ? animal.GetComponentInParent<InventoryCarrier>() ?? animal.GetComponentInChildren<InventoryCarrier>() : null;

        /// <summary>The carrier the player is riding, if any.</summary>
        public static InventoryCarrier Ridden => On(RiddenAnimal);

        /// <summary>The closest carrier whose reach includes <paramref name="position"/>, or null.</summary>
        public static InventoryCarrier NearestInReach(Vector3 position)
        {
            InventoryCarrier best = null;
            float bestDistance = float.MaxValue;
            foreach (InventoryCarrier carrier in carriers)
            {
                if (carrier == null || !carrier.InReach(position)) continue;
                float distance = (carrier.transform.position - position).sqrMagnitude;
                if (distance < bestDistance) { best = carrier; bestDistance = distance; }
            }
            return best;
        }

        /// <summary>The carrier the screen should show: the ridden one, else the nearest in reach.</summary>
        public static InventoryCarrier Active(Vector3 playerPosition) => Ridden ?? NearestInReach(playerPosition);

        /// <summary>Where a pickup goes when the player's bag is full: the ridden or nearest carrier that allows it, or null.</summary>
        public static InventoryCarrier OverflowTarget(Vector3 position)
        {
            InventoryCarrier ridden = Ridden;
            if (ridden != null && ridden.OverflowWhenFull && !ridden.IsFallen) return ridden;
            InventoryCarrier near = NearestInReach(position);
            return near != null && near.OverflowWhenFull && !near.IsFallen ? near : null;
        }
    }
}
