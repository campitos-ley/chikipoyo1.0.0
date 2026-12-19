using System.Collections.Generic;
using System.Linq;
using MalbersAnimations.InventorySystem.V3.Integrations;
using MalbersAnimations.InventorySystem.V3.Malbers;
using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Lets a rideable animal come through scene doors: saves it as a prefab in the project's own folder, since a new scene
    /// can only create what exists as an asset, and lists it by its id. The prefab itself has no id, so copies placed by hand
    /// are animals of their own.
    /// </summary>
    public static class InventoryV3AnimalPrefabs
    {
        public const string ListName = "Inventory Animals";

        /// <summary>A folder under the project's content folder (the suggested one until it's chosen), created when missing.</summary>
        internal static string ContentFolder(string name)
        {
            string root = InventoryV3HelperSettings.instance.ContentFolder;
            if (string.IsNullOrWhiteSpace(root)) root = InventoryV3ContentTypes.SuggestedContentFolder();
            return InventoryV3ContentTypes.EnsureFolder(root + "/" + name);
        }

        /// <summary>For tests: look for the animal list only here, never at the project's own.</summary>
        public static string[] SearchOnlyIn { get; set; }

        /// <summary>The project's animal list, or null before the first rideable animal.</summary>
        public static InventoryAnimalList List
        {
            get
            {
                string filter = "t:" + nameof(InventoryAnimalList);
                string[] found = SearchOnlyIn == null ? AssetDatabase.FindAssets(filter)
                    : AssetDatabase.FindAssets(filter, SearchOnlyIn.Where(AssetDatabase.IsValidFolder).DefaultIfEmpty("Assets/__None").ToArray());
                return found.Select(guid => AssetDatabase.LoadAssetAtPath<InventoryAnimalList>(AssetDatabase.GUIDToAssetPath(guid))).FirstOrDefault(value => value != null);
            }
        }

        public static InventoryAnimalList EnsureList()
        {
            InventoryAnimalList list = List;
            if (list != null) return list;
            list = ScriptableObject.CreateInstance<InventoryAnimalList>();
            AssetDatabase.CreateAsset(list, ContentFolder("Animals") + "/" + ListName + ".asset");
            return list;
        }

        /// <summary>The prefab an animal is created from in other scenes, or null.</summary>
        public static GameObject PrefabOf(InventoryCarrier carrier)
        {
            InventoryAnimalList list = carrier != null ? List : null;
            return list != null ? list.Find(carrier.CarrierId)?.prefab : null;
        }

        public static string Describe(GameObject animal) => PrefabOf(animal != null ? animal.GetComponent<InventoryCarrier>() : null) != null
            ? "Comes through scene doors with its rider: updates its prefab"
            : "Comes through scene doors with its rider: saved as a prefab in " + ContentFolderName;

        private static string ContentFolderName
        {
            get
            {
                string root = InventoryV3HelperSettings.instance.ContentFolder;
                return (string.IsNullOrWhiteSpace(root) ? InventoryV3ContentTypes.SuggestedContentFolder() : root) + "/Animals";
            }
        }

        /// <summary>Adds what the animal needs to travel, and saves or updates its prefab. Call inside an Undo group.</summary>
        public static List<InventoryV3CarrierSetupLine> Make(GameObject animal)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            InventoryCarrier carrier = animal.GetComponent<InventoryCarrier>();
            if (carrier == null) return lines;
            if (animal.GetComponent<MalbersAnimalTravel>() == null) Undo.AddComponent<MalbersAnimalTravel>(animal);

            GameObject outer = PrefabUtility.GetNearestPrefabInstanceRoot(animal);
            if (animal.transform.parent != null && PrefabUtility.IsPartOfPrefabInstance(animal.transform.parent) && outer != animal)
            {
                lines.Add(new InventoryV3CarrierSetupLine(false, $"{animal.name} is part of the prefab {outer.name}, so it can't have a prefab of its own and stays in this scene."));
                return lines;
            }

            string id = carrier.CarrierId;
            InventoryAnimalList list = EnsureList();
            GameObject prefab = list.Find(id)?.prefab;
            string path = prefab != null ? AssetDatabase.GetAssetPath(prefab)
                : AssetDatabase.GenerateUniqueAssetPath(ContentFolder("Animals") + "/" + InventoryV3ContentTypes.FileName(animal.name) + ".prefab");
            string outside = OutsideReferences(animal);

            bool itsOwn = prefab != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(animal) == path;
            if (itsOwn) PrefabUtility.ApplyPrefabInstance(animal, InteractionMode.UserAction);
            else prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(animal, path, InteractionMode.UserAction);
            if (prefab == null)
            {
                lines.Add(new InventoryV3CarrierSetupLine(false, $"{animal.name}'s prefab couldn't be saved, so it stays in this scene. The Console says why."));
                return lines;
            }

            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            SetId(prefab.GetComponent<InventoryCarrier>(), string.Empty);
            PrefabUtility.SavePrefabAsset(prefab);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            carrier = animal.GetComponent<InventoryCarrier>();
            SetId(carrier, id);
            PrefabUtility.RecordPrefabInstancePropertyModifications(carrier);

            Undo.RecordObject(list, "Inventory animals");
            list.EditorSet(id, carrier.DisplayName, prefab);
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssetIfDirty(list);
            lines.Add(new InventoryV3CarrierSetupLine(true, $"{carrier.DisplayName} comes through scene doors with its rider (prefab {prefab.name})"));
            if (outside != null)
                lines.Add(new InventoryV3CarrierSetupLine(false, $"{outside} on {animal.name} uses something else in this scene. A prefab can't keep that, so it's empty when {animal.name} arrives in another scene."));
            return lines;
        }

        private static void SetId(InventoryCarrier carrier, string id)
        {
            var serialized = new SerializedObject(carrier);
            serialized.FindProperty("carrierId").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // The first component that points at another object in the scene. Inventory V3's own find theirs again by themselves.
        private static string OutsideReferences(GameObject animal)
        {
            foreach (MonoBehaviour component in animal.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || (component.GetType().Namespace ?? string.Empty).Contains(".InventorySystem.V3")) continue;
                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Object value = property.objectReferenceValue;
                    GameObject owner = value is Component part ? part.gameObject : value as GameObject;
                    if (owner == null || EditorUtility.IsPersistent(owner) || owner.transform.IsChildOf(animal.transform)) continue;
                    return ObjectNames.NicifyVariableName(component.GetType().Name);
                }
            }
            return null;
        }
    }
}
