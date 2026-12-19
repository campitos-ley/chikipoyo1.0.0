using System.Collections.Generic;
using System.IO;
using System.Linq;
using MalbersAnimations.Controller;
using MalbersAnimations.InventorySystem.V3.Integrations;
using MalbersAnimations.InventorySystem.V3.Malbers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>The Helper's "Make this animal a carrier" presets.</summary>
    public enum InventoryV3CarrierPreset
    {
        RidingHorse,
        PackAnimal,
        Companion
    }

    /// <summary>One line of what the setup did or found.</summary>
    public readonly struct InventoryV3CarrierSetupLine
    {
        public InventoryV3CarrierSetupLine(bool ok, string text) { Ok = ok; Text = text; }
        public bool Ok { get; }
        public string Text { get; }
    }

    /// <summary>
    /// Makes any Animal Controller animal carry things in one Undo step: its own bag, gear slots, a prompt, encumbrance,
    /// gear bonuses on its Stats, gear visuals by bone name, and its bags kept on its body when it falls. Also ships the
    /// Horse and Pack animal gear profiles (MOUNT_SADDLEBAGS_PLAN, MS05 and MS14).
    /// </summary>
    public static class InventoryV3CarrierSetup
    {
        public const string AnimalsFolder = "Data/Equipment/Animals";
        public const string HorseProfileName = "Horse Gear Profile";
        public const string PackProfileName = "Pack Animal Gear Profile";

        /// <summary>The shipped animal slots: id, name, the bone it attaches to (Animal Controller's own skeleton names).</summary>
        public static readonly (string id, string label, string bone)[] Slots =
        {
            ("mount-saddle", "Saddle", "Spine1"),
            ("mount-head", "Head", "Head"),
            ("mount-body", "Barding", "Spine1"),
            ("mount-hoof-front-left", "Front Left Hoof", "L Hand"),
            ("mount-hoof-front-right", "Front Right Hoof", "R Hand"),
            ("mount-hoof-back-left", "Back Left Hoof", "L Foot"),
            ("mount-hoof-back-right", "Back Right Hoof", "R Foot"),
            ("mount-pack", "Pack", "Spine"),
        };

        public static string Folder => InventoryV3PackagePaths.Combine(AnimalsFolder);

        public static (int slots, float kg, InventoryCarrierKind kind, float reach) Defaults(InventoryV3CarrierPreset preset)
        {
            switch (preset)
            {
                case InventoryV3CarrierPreset.PackAnimal: return (32, 200f, InventoryCarrierKind.PackAnimal, 4f);
                case InventoryV3CarrierPreset.Companion: return (6, 20f, InventoryCarrierKind.Companion, 3f);
                default: return (24, 120f, InventoryCarrierKind.RidingHorse, 4f);
            }
        }

        public static string Describe(InventoryV3CarrierPreset preset)
        {
            switch (preset)
            {
                case InventoryV3CarrierPreset.PackAnimal: return "Pack animal · big bags, a pack saddle, a pack and shoes";
                case InventoryV3CarrierPreset.Companion: return "Companion · a small bag, no gear";
                default: return "Riding horse · saddle, head, barding, shoes and a pack";
            }
        }

        // ─── Shipped slots and profiles ───────────────────────────────────────────────────────────────────────

        public static InventoryEquipmentSlotDefinition SlotAsset(string id) =>
            AssetDatabase.LoadAssetAtPath<InventoryEquipmentSlotDefinition>(Folder + "/" + id + ".asset");

        public static InventoryEquipmentProfile Profile(InventoryV3CarrierPreset preset)
        {
            if (preset == InventoryV3CarrierPreset.Companion) return null;
            string name = preset == InventoryV3CarrierPreset.PackAnimal ? PackProfileName : HorseProfileName;
            return AssetDatabase.LoadAssetAtPath<InventoryEquipmentProfile>(Folder + "/" + name + ".asset");
        }

        /// <summary>Creates the animal slots and the Horse and Pack animal profiles when they are missing. Never edits existing ones.</summary>
        public static void EnsureProfiles()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                string parent = Path.GetDirectoryName(Folder)?.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(Folder));
            }
            foreach ((string id, string label, string bone) in Slots)
            {
                if (SlotAsset(id) != null) continue;
                var slot = ScriptableObject.CreateInstance<InventoryEquipmentSlotDefinition>();
                slot.EditorSetData(id, label, InventoryEquipmentSlot.None, InventoryEquipmentPresentationMode.UnskinnedPrefab, bone, true);
                AssetDatabase.CreateAsset(slot, Folder + "/" + id + ".asset");
            }
            EnsureProfile(HorseProfileName, Slots.Select(slot => slot.id));
            EnsureProfile(PackProfileName, new[] { "mount-saddle", "mount-pack", "mount-hoof-front-left", "mount-hoof-front-right", "mount-hoof-back-left", "mount-hoof-back-right" });
            AssetDatabase.SaveAssets();
        }

        private static void EnsureProfile(string name, IEnumerable<string> ids)
        {
            string path = Folder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<InventoryEquipmentProfile>(path) != null) return;
            var profile = ScriptableObject.CreateInstance<InventoryEquipmentProfile>();
            profile.EditorSetSlots(ids.Select(SlotAsset).Where(slot => slot != null));
            AssetDatabase.CreateAsset(profile, path);
        }

        // ─── Make this animal a carrier ───────────────────────────────────────────────────────────────────────

        /// <summary>Why <paramref name="animal"/> can't become a carrier, or null when it can.</summary>
        public static string Problem(GameObject animal)
        {
            if (animal == null) return "Select the animal in the Hierarchy.";
            if (!animal.scene.IsValid()) return "Select the animal in the scene, not a prefab in the Project.";
            if (animal.GetComponentInParent<InventoryV3Controller>() != null) return "That's the inventory itself. Select the animal.";
            if (animal.GetComponentInParent<MAnimal>() == null && animal.GetComponentInChildren<MAnimal>() == null)
                return "No Animal Controller (MAnimal) on it. Select an Animal Controller animal.";
            return null;
        }

        /// <summary>The preset a carrier was made with.</summary>
        public static InventoryV3CarrierPreset PresetOf(InventoryCarrier carrier)
        {
            switch (carrier != null ? carrier.CarrierKind : InventoryCarrierKind.RidingHorse)
            {
                case InventoryCarrierKind.PackAnimal: return InventoryV3CarrierPreset.PackAnimal;
                case InventoryCarrierKind.Companion: return InventoryV3CarrierPreset.Companion;
                default: return InventoryV3CarrierPreset.RidingHorse;
            }
        }

        // An animal that already has bags of this kind keeps their size (it may have been changed on the Inspector); only
        // choosing a different preset brings that preset's size.
        private static bool KeepsItsBag(InventoryCarrier carrier, InventoryV3CarrierPreset preset) => carrier != null && PresetOf(carrier) == preset;

        /// <summary>What Make would add or find, without changing anything. <paramref name="rideable"/> adds riding (Horse AnimSet Pro).</summary>
        public static List<InventoryV3CarrierSetupLine> Preview(GameObject animal, InventoryV3CarrierPreset preset, bool rideable = false)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            string problem = Problem(animal);
            if (problem != null) { lines.Add(new InventoryV3CarrierSetupLine(false, problem)); return lines; }
            GameObject root = Root(animal);
            (int slots, float kg, _, _) = Defaults(preset);
            InventoryCarrier current = root.GetComponent<InventoryCarrier>();
            if (KeepsItsBag(current, preset))
                lines.Add(new InventoryV3CarrierSetupLine(true, $"Keeps its bag: {current.BaseSlots} slots, {Kilograms(current.BaseCarryWeight)}"));
            else
                lines.Add(new InventoryV3CarrierSetupLine(true, current != null
                    ? $"Bag changes from {current.BaseSlots} slots, {Kilograms(current.BaseCarryWeight)} to {slots} slots, {Kilograms(kg)}"
                    : $"Inventory Carrier: {slots} slots, {Kilograms(kg)}"));
            InventoryEquipmentProfile profile = Profile(preset);
            if (preset != InventoryV3CarrierPreset.Companion)
            {
                lines.Add(new InventoryV3CarrierSetupLine(true, preset == InventoryV3CarrierPreset.PackAnimal
                    ? "Gear: Pack animal profile (saddle, pack, shoes)" : "Gear: Horse profile (saddle, head, barding, shoes, pack)"));
                foreach ((string id, string label, string bone) in Slots)
                {
                    if (profile != null && profile.Find(id) == null) continue;
                    if (preset == InventoryV3CarrierPreset.PackAnimal && (id == "mount-head" || id == "mount-body")) continue;
                    bool found = FindBone(root.transform, bone) != null;
                    lines.Add(new InventoryV3CarrierSetupLine(found, found ? $"{label} shows on bone '{bone}'" : $"{label}: no bone named '{bone}'. It shows on the animal's root instead."));
                }
            }
            lines.Add(new InventoryV3CarrierSetupLine(true, "World prompt: Open saddlebags"));
            lines.Add(new InventoryV3CarrierSetupLine(true, "Slows to a walk when overloaded"));
            Stats stats = root.GetComponentInChildren<Stats>(true);
            lines.Add(new InventoryV3CarrierSetupLine(stats != null, stats != null
                ? "Gear bonuses go to its Stats (" + string.Join(", ", stats.stats.Where(stat => stat != null).Select(stat => stat.Name).Take(4)) + ")"
                : "No Stats on this animal: gear still works, but gives no stat bonuses."));
            if (stats != null) lines.Add(new InventoryV3CarrierSetupLine(true, "Bags stay on its body when its Health reaches 0"));
            if (rideable) lines.AddRange(InventoryV3RideableSetup.Preview(root));
            if (InventoryV3RideableSetup.Available && (rideable || InventoryV3RideableSetup.MountOf(root) != null))
                lines.Add(new InventoryV3CarrierSetupLine(true, InventoryV3AnimalPrefabs.Describe(root)));
            return lines;
        }

        private static string Kilograms(float kg) => kg > 0f ? kg.ToString("0") + " kg" : "no weight limit";

        /// <summary>
        /// Makes <paramref name="animal"/> a carrier, or repairs one (a carrier of the same preset keeps its bag size and
        /// options). <paramref name="rideable"/> also makes it rideable with Horse AnimSet Pro, and <paramref name="rider"/> (the
        /// scene's player, or null) is set up to ride it. One Undo step. Returns what it did.
        /// </summary>
        public static List<InventoryV3CarrierSetupLine> Make(GameObject animal, InventoryV3CarrierPreset preset, string displayName = null, bool rideable = false, GameObject rider = null)
        {
            string problem = Problem(animal);
            if (problem != null) return new List<InventoryV3CarrierSetupLine> { new InventoryV3CarrierSetupLine(false, problem) };
            EnsureProfiles();
            bool riding = InventoryV3RideableSetup.Available && (rideable || rider != null || InventoryV3RideableSetup.MountOf(Root(animal)) != null);
            if (!riding) return MakeCarrier(animal, preset, displayName, rideable, null);
            using (new InventoryV3MalbersFilesGuard()) return MakeCarrier(animal, preset, displayName, rideable, rider);
        }

        private static List<InventoryV3CarrierSetupLine> MakeCarrier(GameObject animal, InventoryV3CarrierPreset preset, string displayName, bool rideable, GameObject rider)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();

            GameObject root = Root(animal);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Make " + root.name + " a carrier");

            InventoryV3Controller core = Object.FindObjectsByType<InventoryV3Controller>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(controller => controller.gameObject.scene == root.scene);
            InventoryChestCoordinator coordinator = core != null ? core.GetComponentInChildren<InventoryChestCoordinator>(true) ?? core.GetComponentInParent<InventoryChestCoordinator>() : null;
            if (coordinator == null) coordinator = Object.FindAnyObjectByType<InventoryChestCoordinator>(FindObjectsInactive.Include);

            InventoryCarrier carrier = root.GetComponent<InventoryCarrier>();
            bool existed = carrier != null;
            if (carrier == null) carrier = Undo.AddComponent<InventoryCarrier>(root);
            else Undo.RecordObject(carrier, "Make carrier");
            (int slots, float kg, InventoryCarrierKind kind, float reach) = Defaults(preset);
            bool keep = existed && KeepsItsBag(carrier, preset);
            bool overflow = keep ? carrier.OverflowWhenFull : preset != InventoryV3CarrierPreset.Companion;
            GameObject actor = keep && carrier.StatActor != root ? carrier.StatActor : null;
            if (keep) (slots, kg, reach) = (carrier.BaseSlots, carrier.BaseCarryWeight, carrier.Reach);
            string id = !string.IsNullOrWhiteSpace(carrier.CarrierId) ? carrier.CarrierId : InventoryPersistentIds.New();
            string name = !string.IsNullOrWhiteSpace(displayName) ? displayName : existed ? carrier.DisplayName : root.name;
            InventoryEquipmentProfile profile = keep && carrier.GearProfile != null ? carrier.GearProfile : Profile(preset);
            List<InventorySeedEntry> seeds = existed ? carrier.EditorStartingItems() : null;
            List<InventoryItemDefinition> worn = existed ? carrier.EditorStartingGear() : null;
            carrier.EditorConfigure(id, name, kind, slots, kg, profile, core != null ? core.Catalog : null, coordinator, seeds, worn);
            carrier.EditorSetOptions(reach, overflow, actor);
            EditorUtility.SetDirty(carrier);
            lines.Add(new InventoryV3CarrierSetupLine(true, $"{(existed ? "Updated" : "Added")} Inventory Carrier ({slots} slots, {Kilograms(kg)}, id {id.Substring(0, Mathf.Min(8, id.Length))})"));
            if (core == null) lines.Add(new InventoryV3CarrierSetupLine(false, "No Inventory V3 in this scene yet: add it, then run this again so the bags can open."));

            // The prompt lives on its own child, so the animal's other interactions (petting, riding) stay its own.
            Transform promptTransform = root.transform.Find("Saddlebags");
            GameObject prompt = promptTransform != null ? promptTransform.gameObject : null;
            if (prompt == null)
            {
                prompt = new GameObject("Saddlebags");
                Undo.RegisterCreatedObjectUndo(prompt, "Saddlebags prompt");
                Undo.SetTransformParent(prompt.transform, root.transform, "Saddlebags prompt");
                prompt.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                prompt.transform.localRotation = Quaternion.identity;
            }
            int itemLayer = LayerMask.NameToLayer("Item");
            if (itemLayer >= 0) prompt.layer = itemLayer;
            SphereCollider sphere = prompt.GetComponent<SphereCollider>();
            if (sphere == null) sphere = Undo.AddComponent<SphereCollider>(prompt);
            sphere.isTrigger = true;
            sphere.radius = 1.4f;
            InventoryWorldInteractable interaction = prompt.GetComponent<InventoryWorldInteractable>();
            if (interaction == null) interaction = Undo.AddComponent<InventoryWorldInteractable>(prompt);
            Undo.RecordObject(interaction, "Saddlebags prompt");
            interaction.EditorConfigure(InventoryInteractionKind.Carrier, "Open saddlebags", "Move items between your bag and the animal's.", carrier);
            EditorUtility.SetDirty(interaction);
            MalbersWorldInteractionBridge bridge = prompt.GetComponent<MalbersWorldInteractionBridge>();
            if (bridge == null) bridge = Undo.AddComponent<MalbersWorldInteractionBridge>(prompt);
            Undo.RecordObject(bridge, "Saddlebags prompt");
            bridge.EditorConfigure(interaction, core != null ? core.GetComponentInChildren<InventoryInteractionPresenter>(true) : Object.FindAnyObjectByType<InventoryInteractionPresenter>(FindObjectsInactive.Include));
            EditorUtility.SetDirty(bridge);
            lines.Add(new InventoryV3CarrierSetupLine(true, "Added the world prompt: Open saddlebags"));

            MAnimal mAnimal = root.GetComponentInChildren<MAnimal>(true);
            MalbersEncumbranceBridge encumbrance = root.GetComponent<MalbersEncumbranceBridge>();
            if (encumbrance == null) encumbrance = Undo.AddComponent<MalbersEncumbranceBridge>(root);
            Undo.RecordObject(encumbrance, "Carrier encumbrance");
            encumbrance.EditorConfigureCarrier(carrier, mAnimal);
            EditorUtility.SetDirty(encumbrance);
            lines.Add(new InventoryV3CarrierSetupLine(true, "Overloaded: walks, no sprint (Ground speed set)"));

            Stats stats = root.GetComponentInChildren<Stats>(true);
            if (stats != null)
            {
                MalbersInventoryStatReceiver receiver = stats.GetComponent<MalbersInventoryStatReceiver>();
                if (receiver == null) receiver = Undo.AddComponent<MalbersInventoryStatReceiver>(stats.gameObject);
                Undo.RecordObject(receiver, "Carrier stats");
                receiver.EditorConfigure(stats);
                EditorUtility.SetDirty(receiver);
                lines.Add(new InventoryV3CarrierSetupLine(true, "Gear bonuses go to its Stats"));
                MalbersCarrierFallen fallen = root.GetComponent<MalbersCarrierFallen>();
                if (fallen == null) fallen = Undo.AddComponent<MalbersCarrierFallen>(root);
                Undo.RecordObject(fallen, "Carrier fallen");
                fallen.EditorConfigure(carrier, stats);
                EditorUtility.SetDirty(fallen);
                lines.Add(new InventoryV3CarrierSetupLine(true, "Bags stay on its body when it falls"));
            }
            else lines.Add(new InventoryV3CarrierSetupLine(false, "No Stats on this animal: gear gives no stat bonuses."));

            if (profile != null)
            {
                MalbersEquipmentBridge visuals = root.GetComponent<MalbersEquipmentBridge>();
                if (visuals == null) visuals = Undo.AddComponent<MalbersEquipmentBridge>(root);
                Undo.RecordObject(visuals, "Carrier gear visuals");
                visuals.EditorConfigureCarrier(carrier, root.transform, root.transform);
                EditorUtility.SetDirty(visuals);
                int found = profile.Slots.Count(slot => slot != null && FindBone(root.transform, slot.CharacterAnchorName) != null);
                lines.Add(new InventoryV3CarrierSetupLine(found == profile.Slots.Count,
                    $"Gear shows on the animal: {found} of {profile.Slots.Count} slots found their bone" +
                    (found < profile.Slots.Count ? "; the rest show on its root" : string.Empty)));
            }

            // Riding: the player gets the hold-to-open shortcut. It only does something with a riding system.
            MalbersInventoryPlayerBridge player = Object.FindAnyObjectByType<MalbersInventoryPlayerBridge>(FindObjectsInactive.Include);
            if (player != null && player.GetComponent<MalbersCarrierRiding>() == null)
            {
                Undo.AddComponent<MalbersCarrierRiding>(player.gameObject);
                lines.Add(new InventoryV3CarrierSetupLine(true, $"{player.name} can hold B while riding to open the bags (needs a riding system)"));
            }

            if (rideable) lines.AddRange(InventoryV3RideableSetup.Make(root));
            if (InventoryV3RideableSetup.MountOf(root) != null) lines.AddRange(InventoryV3AnimalPrefabs.Make(root));
            if (rider != null) lines.AddRange(InventoryV3RiderSetup.Make(rider));

            EditorSceneManager.MarkSceneDirty(root.scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = root;
            return lines;
        }

        /// <summary>The object that holds the MAnimal, so selecting a child bone still sets up the animal.</summary>
        public static GameObject Root(GameObject selected)
        {
            MAnimal animal = selected.GetComponentInParent<MAnimal>();
            if (animal == null) animal = selected.GetComponentInChildren<MAnimal>();
            return animal != null ? animal.gameObject : selected;
        }

        public static Transform FindBone(Transform root, string name)
        {
            if (root == null || string.IsNullOrWhiteSpace(name)) return null;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }
    }
}
