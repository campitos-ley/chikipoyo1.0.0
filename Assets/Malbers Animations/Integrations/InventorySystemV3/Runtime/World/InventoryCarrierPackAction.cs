using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Makes an animal's bags bigger while it wears this item (a pack). Put it in the item's Equip actions. The animal
    /// counts it from what it wears, so taking the pack off never drops anything: items that no longer fit stay in
    /// "over" slots and the animal walks until they're moved.
    /// </summary>
    [InventoryDescription("Adds slots and carry weight to an animal's bags while worn")]
    [CreateAssetMenu(fileName = "Animal Pack", menuName = "Malbers/Inventory V3/Actions/Animal Pack", order = 71)]
    public sealed class InventoryCarrierPackAction : InventoryItemAction
    {
        [SerializeField, Min(0)] private int extraSlots = 8;
        [SerializeField, Min(0f)] private float extraWeight = 20f;

        public int ExtraSlots => Mathf.Max(0, extraSlots);
        public float ExtraWeight => Mathf.Max(0f, extraWeight);

        public override string Description => $"Animal pack: +{ExtraSlots} slots, +{ExtraWeight:0.#} kg";

        // Counted by InventoryCarrier while worn; running it does nothing on its own.
        public override bool CanExecute(in InventoryItemActionContext context, out string reason)
        {
            reason = string.Empty;
            return context.Item != null;
        }

        public override void Execute(in InventoryItemActionContext context) { }

#if UNITY_EDITOR
        public void EditorSetData(int slots, float kilograms)
        {
            extraSlots = Mathf.Max(0, slots);
            extraWeight = Mathf.Max(0f, kilograms);
        }
#endif
    }
}
