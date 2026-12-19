using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

namespace MalbersAnimations.InventorySystem.V3
{
    [Serializable]
    public sealed class InventoryStringEvent : UnityEvent<string>
    {
    }

    [Serializable]
    public sealed class InventoryStringQuantityEvent : UnityEvent<string, int>
    {
    }

    /// <summary>
    /// Dependency-safe QuestForge bridge. It exposes normal UnityEvents and optionally
    /// invokes QuestForge's reporter/manager by cached reflection, allowing V3 to compile
    /// and ship whether QuestForge is installed or not.
    /// </summary>
    [DefaultExecutionOrder(450)]
    [DisallowMultipleComponent]
    public sealed class InventoryQuestForgeAdapter : MonoBehaviour
    {
        [SerializeField] private InventoryV3Controller inventory;
        [SerializeField, Tooltip("Optional QuestEventReporter or QuestManager component.")]
        private Component questReceiver;
        [SerializeField, Tooltip("Which ways of getting an item count as collecting it for quests. Taking an item back out of a " +
                                 "chest, loading a save or moving it around never counts, so it can't be farmed.")]
        private List<InventoryChangeReason> countedReasons = new List<InventoryChangeReason>
        {
            InventoryChangeReason.WorldPickup, InventoryChangeReason.Loot, InventoryChangeReason.Craft,
            InventoryChangeReason.Purchase, InventoryChangeReason.Other
        };
        [SerializeField] private InventoryStringEvent onItemCollected = new InventoryStringEvent();
        [SerializeField] private InventoryStringQuantityEvent onItemCollectedWithQuantity =
            new InventoryStringQuantityEvent();

        private MethodInfo reportWithQuantity;
        private MethodInfo handleSingle;
        private bool receiverSearched;
        private float nextSearchTime;
        private const float SearchInterval = 1f;
        // Unique items (a named sword) count once, even if dropped and picked up again.
        private readonly HashSet<string> countedInstances = new HashSet<string>(StringComparer.Ordinal);

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<InventoryV3Controller>();
            CacheReceiverMethods();
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.ItemsChanged += HandleItemsChanged;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.ItemsChanged -= HandleItemsChanged;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        // The quest receiver may live in the new scene; look again once instead of on every item.
        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (questReceiver == null) receiverSearched = false;
        }

        /// <summary>True when getting an item this way counts as collecting it for quests.</summary>
        public bool Counts(InventoryChangeReason reason) => countedReasons.Contains(reason);

        public InventoryOperationResult GrantQuestReward(string itemId, int quantity = 1)
        {
            if (inventory == null || !inventory.Catalog.TryGet(itemId, out InventoryItemDefinition definition))
            {
                return InventoryOperationResult.Failure(InventoryOperationCode.MissingItem, "Quest reward item is unknown.");
            }

            using (InventoryChangeReasons.Begin(InventoryChangeReason.QuestReward))
                return inventory.AddItem(definition, Mathf.Max(1, quantity));
        }

        private void HandleItemsChanged(InventoryItemChange change)
        {
            if (change.Item == null || change.Quantity <= 0 || !Counts(change.Reason)) return;
            if (!string.IsNullOrEmpty(change.InstanceId) && !change.Item.Stackable && !countedInstances.Add(change.InstanceId)) return;
            Report(change.Item, change.Quantity);
        }

        private void Report(InventoryItemDefinition item, int quantity)
        {
            onItemCollected.Invoke(item.ItemId);
            onItemCollectedWithQuantity.Invoke(item.ItemId, quantity);
            // The receiver can go away (scene change, or a duplicate QuestForge set removed after a scene loads): look
            // again, at most once a second, instead of dropping every report until the next scene load.
            if (ReceiverGone() && Time.unscaledTime >= nextSearchTime)
            {
                nextSearchTime = Time.unscaledTime + SearchInterval;
                questReceiver = null;
                reportWithQuantity = null;
                handleSingle = null;
                CacheReceiverMethods();
            }
            if (ReceiverGone())
            {
                return;
            }

            if (reportWithQuantity != null)
            {
                reportWithQuantity.Invoke(questReceiver, new object[] { item.ItemId, quantity });
            }
            else if (handleSingle != null)
            {
                for (int i = 0; i < quantity; i++) handleSingle.Invoke(questReceiver, new object[] { item.ItemId });
            }
        }

        // Destroyed, switched off, or about to be removed (an inactive duplicate) all count as gone.
        private bool ReceiverGone() => questReceiver == null || !questReceiver.gameObject.activeInHierarchy;

        private void CacheReceiverMethods()
        {
            if (questReceiver == null)
            {
                receiverSearched = true;
                questReceiver = FindInstalledReceiver("QuestEventReporter") ?? FindInstalledReceiver("QuestManager");
                if (questReceiver == null) return;
            }

            Type type = questReceiver.GetType();
            reportWithQuantity = type.GetMethod(
                "ReportItemCollected", BindingFlags.Instance | BindingFlags.Public,
                null, new[] { typeof(string), typeof(int) }, null);
            handleSingle = type.GetMethod(
                "HandleItemCollected", BindingFlags.Instance | BindingFlags.Public,
                null, new[] { typeof(string) }, null);
        }

        private static Component FindInstalledReceiver(string typeName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(typeName, false) ??
                            assembly.GetType("MalbersAnimations.QuestForge." + typeName, false) ??
                            assembly.GetType("MalbersAnimations.QuestSystem." + typeName, false);
                if (type == null || !typeof(Component).IsAssignableFrom(type)) continue;

                // The live singleton first: after a scene change a second, inactive copy can exist for a frame while
                // QuestForge removes it, and picking that one would lose every report once it's destroyed.
                PropertyInfo instance = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                if (instance != null && instance.GetValue(null) is Component live && live != null && live.gameObject.activeInHierarchy)
                    return live;

                UnityEngine.Object[] candidates = Resources.FindObjectsOfTypeAll(type);
                foreach (UnityEngine.Object candidate in candidates)
                {
                    Component component = candidate as Component;
                    if (component != null && component.gameObject.scene.IsValid() && component.gameObject.activeInHierarchy) return component;
                }
            }
            return null;
        }

        /// <summary>Points the adapter at a quest receiver made at runtime (the QuestForge demo builds its reporter in Play Mode).</summary>
        public void UseQuestReceiver(Component receiver)
        {
            questReceiver = receiver;
            receiverSearched = false;
            reportWithQuantity = null;
            handleSingle = null;
            CacheReceiverMethods();
        }

#if UNITY_EDITOR
        public void EditorConfigure(InventoryV3Controller playerInventory, Component receiver)
        {
            inventory = playerInventory;
            questReceiver = receiver;
        }
#endif
    }
}
