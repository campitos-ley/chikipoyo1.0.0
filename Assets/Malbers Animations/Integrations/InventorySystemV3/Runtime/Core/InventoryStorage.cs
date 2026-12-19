using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Anything the two-panel chest screen can open next to the player's bag: a world chest, or an animal's saddlebags
    /// (<see cref="InventoryCarrier"/>). Implement it to open your own containers in the same screen.
    /// </summary>
    public interface IInventoryStorage
    {
        /// <summary>Stable id shown in the screen's subtitle; may be empty.</summary>
        string StorageId { get; }
        /// <summary>The items it holds.</summary>
        InventoryContainer Container { get; }
        /// <summary>The name the screen shows, for example "Wooden Chest" or "Bramble".</summary>
        string StorageTitle { get; }
        /// <summary>The component itself, for events and editor tools.</summary>
        Component StorageComponent { get; }
    }

    /// <summary>
    /// A bag with a carry limit that a Malbers character or animal can be slowed by: the player's
    /// <see cref="InventoryV3Controller"/>, or an animal's <see cref="InventoryCarrier"/>.
    /// </summary>
    public interface IInventoryCarryWeightSource
    {
        InventoryContainer Container { get; }
        float CarryWeight { get; }
        float MaxCarryWeight { get; }
        bool IsOverweight { get; }
        /// <summary>The name used in messages ("Bramble is overloaded"), or null for the player ("You are…").</summary>
        string CarrierDisplayName { get; }
    }

    /// <summary>
    /// A stat receiver that can raise a stat's maximum as well as its value, so worn gear ("Health +25") gives a bigger
    /// pool rather than a one-off heal. Animals' gear uses it when the receiver has it.
    /// </summary>
    public interface IInventoryStatMaximumReceiver
    {
        /// <summary>Raises (or lowers) the stat's maximum and its value together by <paramref name="delta"/>.</summary>
        void ModifyStatMaximum(string statId, float delta);
    }

    /// <summary>
    /// A saved scene object that travels with the player instead of belonging to one scene, such as an animal's
    /// saddlebags. Its record is kept in a section shared by every scene, so the same id in two scenes is the same bag.
    /// </summary>
    public interface IInventoryTravellingState : IInventoryWorldState
    {
    }
}
