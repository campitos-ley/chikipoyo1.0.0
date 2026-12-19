using System.Collections;
using System.Collections.Generic;
using MalbersAnimations.InventorySystem.V3.Malbers;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Integrations
{
    /// <summary>
    /// Marks an animal's bags as fallen when its Health stat reaches zero, and as up again when it comes back. The bags
    /// stay on the body and can be searched: Animal Controller's Death state switches off every component on a dead animal,
    /// so the ones its bags need are switched back on. Put it on the animal next to its <see cref="InventoryCarrier"/>.
    /// </summary>
    [InventoryDescription("Keeps an animal's bags on its body when it falls")]
    [AddComponentMenu("Malbers/Inventory V3/Malbers Carrier Fallen")]
    [DisallowMultipleComponent]
    public sealed class MalbersCarrierFallen : MonoBehaviour
    {
        [SerializeField] private InventoryCarrier carrier;
        [SerializeField] private Stats stats;
        [SerializeField] private string healthStat = "Health";

        private float nextCheck;
        private readonly List<Behaviour> bags = new List<Behaviour>();

        private void Reset()
        {
            carrier = GetComponentInParent<InventoryCarrier>();
            stats = GetComponentInParent<Stats>();
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            Check();
        }

        private void OnDisable()
        {
            // Switched off by the Death state, perhaps before the next check. Not when the animal itself goes away.
            if (!gameObject.activeInHierarchy || !gameObject.scene.isLoaded || !Check()) return;
            bags.Clear();
            Keep<InventoryCarrier>();
            Keep<InventoryWorldInteractable>();
            Keep<MalbersWorldInteractionBridge>();
            Keep<MalbersEquipmentBridge>();
            Keep<MalbersAnimalTravel>();
            StartCoroutine(SwitchBackOn());
        }

        private void Keep<T>() where T : Behaviour => bags.AddRange(GetComponentsInChildren<T>(true));

        // Coroutines keep running on a component that is switched off.
        private IEnumerator SwitchBackOn()
        {
            yield return null;
            foreach (Behaviour part in bags) if (part != null) part.enabled = true;
            bags.Clear();
            enabled = true;
        }

        // Marks the bags, and returns true when the animal has fallen.
        private bool Check()
        {
            if (carrier == null) carrier = GetComponentInParent<InventoryCarrier>();
            if (stats == null) stats = GetComponentInParent<Stats>();
            IMStat health = carrier != null && stats != null ? stats.Stat_Get(healthStat) : null;
            if (health == null) return false;
            bool fallen = health.Value <= 0f;
            carrier.SetFallen(fallen);
            return fallen;
        }

#if UNITY_EDITOR
        public void EditorConfigure(InventoryCarrier animalCarrier, Stats animalStats, string stat = "Health")
        {
            carrier = animalCarrier;
            stats = animalStats;
            healthStat = string.IsNullOrWhiteSpace(stat) ? "Health" : stat;
        }
#endif
    }
}
