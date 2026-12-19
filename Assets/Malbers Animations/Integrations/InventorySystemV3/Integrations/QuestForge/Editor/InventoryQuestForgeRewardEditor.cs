#if MALBERS_INVENTORYV3_QUESTFORGE
using System.Collections.Generic;
using MalbersAnimations.InventorySystem.V3.Editor;
using MalbersAnimations.QuestForge;
using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.QuestForge.Editor
{
    /// <summary>The shared inspector of the QuestForge reward assets that move items and currency all at once.</summary>
    public abstract class InventoryQuestForgeTransferEditor : InventoryV3Inspector
    {
        private static readonly string[] tabs = { "General", "Events" };

        protected abstract string ItemsField { get; }
        protected abstract string CurrencyField { get; }
        protected abstract string Explanation { get; }
        protected abstract string EmptyMessage { get; }
        protected abstract string RowName { get; }

        protected override string[] Tabs => tabs;

        protected override void DrawTab(int tab)
        {
            if (tab == 1)
            {
                Group(() => Fields("OnRewardGranted", "OnRewardFailed"));
                return;
            }
            Group(() => Fields("rewardName", "description", "icon"));
            Group(() => Field(ItemsField));
            Group(() => Field(CurrencyField));
            Hint(Explanation);
            if (!Single) return;
            string preview = ((QuestRewardBase)target).GetPreviewText();
            if (!string.IsNullOrEmpty(preview)) Info("Preview: " + preview);
        }

        protected override InventoryV3ValidationResult Validate(Object value)
        {
            var issues = new List<InventoryV3ValidationIssue>();
            var so = new SerializedObject(value);
            SerializedProperty items = so.FindProperty(ItemsField);
            SerializedProperty currencies = so.FindProperty(CurrencyField);
            if ((items?.arraySize ?? 0) + (currencies?.arraySize ?? 0) == 0)
                issues.Add(new InventoryV3ValidationIssue("INV3-PRESENTATION-QF-001", InventoryV3IssueSeverity.Warning, EmptyMessage, value));
            ValidateRows(items, "item", issues, value);
            ValidateRows(currencies, "currency", issues, value);
            return new InventoryV3ValidationResult(issues);
        }

        private void ValidateRows(SerializedProperty rows, string reference, ICollection<InventoryV3ValidationIssue> issues, Object context)
        {
            for (int i = 0; rows != null && i < rows.arraySize; i++)
                if (rows.GetArrayElementAtIndex(i).FindPropertyRelative(reference)?.objectReferenceValue == null)
                    issues.Add(new InventoryV3ValidationIssue("INV3-PRESENTATION-QF-002", InventoryV3IssueSeverity.Error,
                        $"{RowName} row {i + 1} has no {reference} definition.", context));
        }
    }

    [CustomEditor(typeof(InventoryQuestForgeReward)), CanEditMultipleObjects]
    public sealed class InventoryQuestForgeRewardEditor : InventoryQuestForgeTransferEditor
    {
        protected override string Description => "Gives items and currency when a quest completes";
        protected override string ItemsField => "itemRewards";
        protected override string CurrencyField => "currencyRewards";
        protected override string EmptyMessage => "Add at least one item or currency reward.";
        protected override string RowName => "Reward";
        protected override string Explanation =>
            "Given all at once: if anything doesn't fit, nothing is given and the quest can try again.";
    }

    [CustomEditor(typeof(InventoryQuestForgeDelivery)), CanEditMultipleObjects]
    public sealed class InventoryQuestForgeDeliveryEditor : InventoryQuestForgeTransferEditor
    {
        protected override string Description => "Takes items and currency when a quest completes";
        protected override string ItemsField => "itemsToTake";
        protected override string CurrencyField => "currencyToTake";
        protected override string EmptyMessage => "Add at least one item or currency to take.";
        protected override string RowName => "Take";
        protected override string Explanation =>
            "Taken all at once when the quest completes. The quest can't complete until the player has everything: it waits, " +
            "with its objectives done, and completes the moment they do. Pair it with Has Items / Has Currency objectives so " +
            "the journal shows what to bring.";

        protected override InventoryV3ValidationResult Validate(Object value)
        {
            var issues = new List<InventoryV3ValidationIssue>(base.Validate(value).Issues);
            var delivery = value as InventoryQuestForgeDelivery;
            Quest quest = delivery != null ? OwningQuest(delivery) : null;
            if (quest == null || quest.objectives == null) return new InventoryV3ValidationResult(issues);

            var so = new SerializedObject(value);
            SerializedProperty items = so.FindProperty("itemsToTake");
            for (int i = 0; items != null && i < items.arraySize; i++)
            {
                var item = items.GetArrayElementAtIndex(i).FindPropertyRelative("item")?.objectReferenceValue as InventoryItemDefinition;
                if (item == null) continue;
                bool shown = quest.objectives.Exists(o => o is InventoryHasItemsObjective has && has.item == item);
                if (!shown)
                    issues.Add(new InventoryV3ValidationIssue("INV3-QF-DELIVERY-001", InventoryV3IssueSeverity.Warning,
                        $"'{quest.name}' takes {item.DisplayName} but has no Has Items objective for it, so the journal won't " +
                        "show what to bring (the quest will wait until the player has it).", value));
            }
            SerializedProperty currencies = so.FindProperty("currencyToTake");
            for (int i = 0; currencies != null && i < currencies.arraySize; i++)
            {
                var currency = currencies.GetArrayElementAtIndex(i).FindPropertyRelative("currency")?.objectReferenceValue as InventoryCurrencyDefinition;
                if (currency == null) continue;
                bool shown = quest.objectives.Exists(o => o is InventoryHasCurrencyObjective has && has.currency == currency);
                if (!shown)
                    issues.Add(new InventoryV3ValidationIssue("INV3-QF-DELIVERY-002", InventoryV3IssueSeverity.Warning,
                        $"'{quest.name}' takes {currency.DisplayName} but has no Has Currency objective for it.", value));
            }
            return new InventoryV3ValidationResult(issues);
        }

        // The quest this delivery belongs to: the quest asset it's stored inside (QuestForge embeds rewards it creates).
        private static Quest OwningQuest(InventoryQuestForgeDelivery delivery)
        {
            string path = AssetDatabase.GetAssetPath(delivery);
            return string.IsNullOrEmpty(path) || !AssetDatabase.IsSubAsset(delivery) ? null : AssetDatabase.LoadMainAssetAtPath(path) as Quest;
        }
    }
}
#endif
