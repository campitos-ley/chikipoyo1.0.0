using System;
using System.Collections.Generic;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Integrations
{
    /// <summary>
    /// Which prefab each travelling animal is made from, by its carrier id. An animal that comes through a scene door, or was
    /// left in a scene it doesn't belong to, is created from here. The Helper fills it in when it makes an animal rideable.
    /// </summary>
    public sealed class InventoryAnimalList : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The animal's id, from its Inventory Carrier.")]
            public string id;
            public string name;
            public GameObject prefab;
        }

        [SerializeField] private List<Entry> animals = new List<Entry>();

        public IReadOnlyList<Entry> Animals => animals;

        public Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Entry entry in animals)
                if (entry != null && entry.id == id) return entry;
            return null;
        }

#if UNITY_EDITOR
        public void EditorSet(string id, string displayName, GameObject prefab)
        {
            Entry entry = Find(id);
            if (entry == null) animals.Add(entry = new Entry { id = id });
            entry.name = displayName;
            entry.prefab = prefab;
        }
#endif
    }
}
