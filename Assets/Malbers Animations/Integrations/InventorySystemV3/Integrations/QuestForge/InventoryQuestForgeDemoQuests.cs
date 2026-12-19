using UnityEngine;
#if MALBERS_INVENTORYV3_QUESTFORGE
using System.Collections.Generic;
using MalbersAnimations.QuestForge;
#endif

namespace MalbersAnimations.InventorySystem.V3.QuestForge
{
    /// <summary>
    /// Demo only. With QuestForge installed and the integration on, builds the demo's quests when the scene starts: a
    /// QuestManager with "Field Supplies" (collect two Iron Ore for apples and gold) and "The Sealed Letter" (use a
    /// Whetstone once), plus a quest reporter for the inventory's adapter. Everything is made in Play Mode, so the scene
    /// holds only Inventory V3 references and opens cleanly in projects without QuestForge, where this does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(5000)] // After QuestForge's own managers wake up, so the demo uses them instead of making its own first.
    [AddComponentMenu("Malbers/Inventory V3/Integrations/QuestForge Demo Quests")]
    public sealed class InventoryQuestForgeDemoQuests : MonoBehaviour
    {
        public const string CollectOreQuestId = "malbers.inventory-v3.demo.collect-ore";
        public const string SealedLetterQuestId = "malbers.inventory-v3.demo.sealed-letter";

        [SerializeField] private InventoryItemDefinition ironOre;
        [SerializeField] private InventoryItemDefinition redApple;
        [SerializeField] private InventoryCurrencyDefinition gold;
        [SerializeField] private InventoryItemDefinition whetstone;
        [Tooltip("The inventory's QuestForge adapter. Empty uses the first in the scene.")]
        [SerializeField] private InventoryQuestForgeAdapter adapter;
        [Tooltip("Start Field Supplies when the scene loads (once; not again after it's done).")]
        [SerializeField] private bool startCollectOreOnLoad = true;

#if MALBERS_INVENTORYV3_QUESTFORGE
        private readonly List<Object> made = new List<Object>();
        private readonly List<Quest> quests = new List<Quest>();
        private QuestManager manager;
        private bool ownsManager;

        public QuestManager Manager => manager;
        public IReadOnlyList<Quest> Quests => quests;

        private void Awake()
        {
            if (ironOre != null && redApple != null && gold != null)
                quests.Add(MakeQuest(CollectOreQuestId, "Inventory V3: Field Supplies",
                    "Collect two pieces of iron ore through Inventory V3 and receive an atomic item-and-currency reward.",
                    new CollectObjective { objectiveId = "collect-ore", description = "Collect Iron Ore", itemId = ironOre.ItemId, requiredAmount = 2 },
                    MakeReward(new InventoryQuestItemReward(redApple, 2), new InventoryQuestCurrencyReward(gold, 25))));
            if (whetstone != null)
                quests.Add(MakeQuest(SealedLetterQuestId, "Inventory V3: The Sealed Letter", "The letter says: sharpen your blade. Use a Whetstone once.",
                    new InventoryUsedItemObjective { objectiveId = "use-whetstone", description = "Use a Whetstone", item = whetstone, requiredUses = 1 }, null));

            // A game's own QuestManager just gets the demo quests; otherwise make one the way the demo always had it:
            // turned off, so QuestForge's journal UI never starts, while its quest logic still runs.
            manager = QuestManager.Instance;
            if (manager == null)
            {
                var root = new GameObject("Inventory V3 QuestForge Demo (runtime)");
                root.SetActive(false);
                root.transform.SetParent(transform, false);
                manager = root.AddComponent<QuestManager>();
                manager.allQuests = new List<Quest>();
                manager.GiveQuestAnimation = false;
                manager.enableObjectiveTracking = false;
                manager.enabled = false;
                if (QuestForgeUIStateCoordinator.Instance == null) root.AddComponent<QuestForgeUIStateCoordinator>();
                ownsManager = true;
                root.SetActive(true);
            }
            foreach (Quest quest in quests)
                if (!manager.allQuests.Exists(value => value != null && value.QuestID == quest.QuestID)) manager.allQuests.Add(quest);

            // A reporter made for the demo leaves with the demo scene (QuestForge keeps top-level ones across scenes). One left
            // behind would make the next scene's QuestForgeManagers remove its own reporter, and the QuestManager with it.
            Component receiver = QuestEventReporter.Instance;
            if (receiver == null)
            {
                var host = new GameObject("Inventory V3 QuestForge Reporter (runtime)");
                host.transform.SetParent(transform, false);
                receiver = host.AddComponent<QuestEventReporter>();
            }
            if (adapter == null) adapter = FindAnyObjectByType<InventoryQuestForgeAdapter>();
            if (adapter != null) adapter.UseQuestReceiver(receiver);
        }

        private void Start()
        {
            if (!startCollectOreOnLoad || manager == null || !quests.Exists(value => value.QuestID == CollectOreQuestId)) return;
            if (!manager.IsQuestActive(CollectOreQuestId) && manager.GetCompletedQuests().TrueForAll(value => value.quest.QuestID != CollectOreQuestId))
                manager.StartQuest(CollectOreQuestId);
        }

        private void OnDestroy()
        {
            if (manager != null && !ownsManager)
            {
                // A QuestForge manager that outlives this scene (QuestForgeManagers keeps its managers across scenes) must
                // forget the demo quests completely before they're destroyed: running or finished, and on the tracker.
                if (!gameObject.scene.isLoaded) InventoryQuestForgeSaveLink.SaveBeforeQuestsLeave(gameObject.scene);
                foreach (Quest quest in quests)
                    if (quest != null) manager.ResetQuest(quest.QuestID);
                manager.allQuests.RemoveAll(quests.Contains);
            }
            foreach (Object value in made) if (value != null) Destroy(value);
            made.Clear();
        }

        private Quest MakeQuest(string id, string title, string text, QuestObjective objective, QuestRewardBase reward)
        {
            var quest = ScriptableObject.CreateInstance<Quest>();
            quest.name = title;
            quest.hideFlags = HideFlags.DontSave;
            quest.QuestID = id;
            quest.questName = title;
            quest.questDescription = text;
            quest.questType = Quest.QuestType.Side;
            quest.objectives = new List<QuestObjective> { objective };
            if (reward != null) quest.Rewards.Add(reward);
            made.Add(quest);
            return quest;
        }

        private InventoryQuestForgeReward MakeReward(InventoryQuestItemReward item, InventoryQuestCurrencyReward currency)
        {
            var reward = ScriptableObject.CreateInstance<InventoryQuestForgeReward>();
            reward.name = "Field Supplies Reward";
            reward.hideFlags = HideFlags.DontSave;
            reward.Configure(new[] { item }, new[] { currency });
            made.Add(reward);
            return reward;
        }
#endif

#if UNITY_EDITOR
        public void EditorConfigure(InventoryItemDefinition ore, InventoryItemDefinition apple, InventoryCurrencyDefinition currency,
            InventoryItemDefinition stone, InventoryQuestForgeAdapter questAdapter)
        {
            ironOre = ore;
            redApple = apple;
            gold = currency;
            whetstone = stone;
            adapter = questAdapter;
            startCollectOreOnLoad = true;
        }
#endif
    }
}
