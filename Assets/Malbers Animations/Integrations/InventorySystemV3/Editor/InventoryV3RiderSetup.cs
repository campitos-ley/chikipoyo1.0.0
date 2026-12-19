using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MalbersAnimations.Controller;
using MalbersAnimations.InventorySystem.V3.Integrations;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Sets the player up to ride, the way Horse AnimSet Pro's own rider is built: a riding copy of their animator, the rider
    /// component, its two helper objects and its controls. Everything goes on the player in the scene; Malbers' files and
    /// Inventory V3's player prefab are only read. Horse AnimSet Pro is optional, so it's only ever found by name.
    /// </summary>
    public static class InventoryV3RiderSetup
    {
        // Horse AnimSet Pro's "Cowboy (Combat)": the rider whose settings, controls and helper objects are copied.
        private const string RiderPrefabGuid = "f0327ffb5ff88344fb0ed8c19df246fd";
        private const string InputLinkType = "MInputLink";
        // Getting on is a tap of Interact and getting off a hold. "Call Mount" is the same hold, so it would also call the
        // animal at every chest: left out.
        private static readonly string[] Rows = { "Mount", "Dismount" };
        private static readonly string[] HelperObjects = { "Rider Audio", "On Start Mounting End Dismounting" };

        private static Type riderType;
        private static Type RiderType => riderType ??= TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
            .FirstOrDefault(type => type.FullName == InventoryV3IndependenceCheck.HorseAnimSetProNamespace + ".MRider");

        private static GameObject RiderPrefab => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(RiderPrefabGuid));

        /// <summary>The rider component on a character, or null.</summary>
        public static Component RiderOn(GameObject player) => player != null && RiderType != null ? player.GetComponentInChildren(RiderType, true) : null;

        /// <summary>True when the character has the rider component and an animator that can play riding.</summary>
        public static bool CanRide(GameObject player)
        {
            Component rider = RiderOn(player);
            return rider != null && InventoryV3RidingAnimator.HasRidingLayer(AnimatorOf(player)?.runtimeAnimatorController, LayerOf(rider));
        }

        /// <summary>True when the rider component is there but its animator has lost the riding layer.</summary>
        public static bool LostItsLayer(GameObject player) => RiderOn(player) != null && !CanRide(player);

        private static string LayerOf(Component rider)
        {
            string name = new SerializedObject(rider).FindProperty("MountLayer")?.stringValue;
            return string.IsNullOrEmpty(name) ? InventoryV3RidingAnimator.LayerName : name;
        }

        private static Animator AnimatorOf(GameObject player)
        {
            if (player == null) return null;
            Animator animator = player.GetComponent<Animator>();
            return animator != null ? animator : player.GetComponentInChildren<Animator>(true);
        }

        private static MonoBehaviour LinkOf(GameObject player) =>
            player.GetComponents<MonoBehaviour>().FirstOrDefault(value => value != null && value.GetType().Name == InputLinkType);

        /// <summary>Why <paramref name="player"/> can't be set up to ride, or null when they can (or already ride).</summary>
        public static string Problem(GameObject player)
        {
            if (RiderType == null || RiderPrefab == null) return InventoryV3RideableSetup.NotAvailable;
            if (player == null) return "There's no player in this scene.";
            if (player.GetComponent<MAnimal>() == null || player.GetComponent<CapsuleCollider>() == null || player.GetComponent<Rigidbody>() == null)
                return $"{player.name} isn't an Animal Controller character with a capsule collider and a rigidbody.";
            Animator animator = player.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                return $"{player.name} isn't a humanoid character, so the riding animations don't fit.";
            if (LinkOf(player) == null)
                return $"{player.name} uses the older Malbers Input. Add riding by hand: Horse AnimSet Pro's MRider component has Create Mount Inputs in its menu.";
            return InventoryV3RidingAnimator.Problem(animator.runtimeAnimatorController, player.name);
        }

        /// <summary>What <see cref="Make"/> would add, without changing anything.</summary>
        public static List<InventoryV3CarrierSetupLine> Preview(GameObject player)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            string problem = Problem(player);
            if (problem != null) { lines.Add(new InventoryV3CarrierSetupLine(false, problem)); return lines; }
            Animator animator = AnimatorOf(player);
            if (!InventoryV3RidingAnimator.HasRidingLayer(animator.runtimeAnimatorController))
                lines.Add(new InventoryV3CarrierSetupLine(true, $"A riding copy of {animator.runtimeAnimatorController.name}, in your own folder (Ctrl+Z leaves the file)"));
            if (RiderOn(player) == null) lines.Add(new InventoryV3CarrierSetupLine(true, "Horse AnimSet Pro's rider component"));
            lines.Add(new InventoryV3CarrierSetupLine(true, "Interact gets on, holding Interact gets off"));
            lines.Add(new InventoryV3CarrierSetupLine(true, "Arrives riding when they go through a scene door"));
            return lines;
        }

        /// <summary>
        /// Sets the player up to ride, or finishes one that's partly set up. Call inside an Undo group: everything in the scene
        /// is undoable. Checks first, so a player who can't be set up is left as they were.
        /// </summary>
        public static List<InventoryV3CarrierSetupLine> Make(GameObject player)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            string problem = Problem(player);
            if (problem != null) { lines.Add(new InventoryV3CarrierSetupLine(false, problem)); return lines; }
            using (new InventoryV3MalbersFilesGuard())
            {
                Animator animator = AnimatorOf(player);
                Component rider = RiderOn(player);
                if (!InventoryV3RidingAnimator.HasRidingLayer(animator.runtimeAnimatorController, rider != null ? LayerOf(rider) : InventoryV3RidingAnimator.LayerName))
                {
                    RuntimeAnimatorController riding = InventoryV3RidingAnimator.MakeOrFind(animator.runtimeAnimatorController);
                    if (riding == null)
                    {
                        lines.Add(new InventoryV3CarrierSetupLine(false, $"The riding animator couldn't be made, so {player.name} wasn't changed. The Console says why."));
                        return lines;
                    }
                    Use(animator, riding);
                    lines.Add(new InventoryV3CarrierSetupLine(true, $"{player.name} uses {riding.name}"));
                }

                if (rider == null)
                {
                    rider = AddRider(player, animator);
                    lines.Add(new InventoryV3CarrierSetupLine(true, $"{player.name} can ride"));
                }
                if (AddRows(player, rider)) lines.Add(new InventoryV3CarrierSetupLine(true, "Interact gets on, holding Interact gets off"));
                Connect(player, rider);
            }
            if (player.scene.IsValid()) EditorSceneManager.MarkSceneDirty(player.scene);
            return lines;
        }

        private static void Use(Animator animator, RuntimeAnimatorController controller)
        {
            Undo.RecordObject(animator, "Riding animator");
            animator.runtimeAnimatorController = controller;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            EditorUtility.SetDirty(animator);
        }

        /// <summary>Swaps an outdated riding animator for a new copy of the original as it is now. The old one is kept.</summary>
        public static string Refresh(GameObject player)
        {
            Animator animator = AnimatorOf(player);
            RuntimeAnimatorController original = animator != null ? InventoryV3RidingAnimator.OriginalOf(animator.runtimeAnimatorController) : null;
            if (original == null) return "This animator wasn't made by the Helper, so it was left alone.";
            string old = animator.runtimeAnimatorController.name;
            using (new InventoryV3MalbersFilesGuard())
            {
                RuntimeAnimatorController made = InventoryV3RidingAnimator.MakeOrFind(original, true);
                if (made == null) return "The new copy couldn't be made. " + InventoryV3RidingAnimator.Problem(original, player.name);
                Use(animator, made);
                EditorSceneManager.MarkSceneDirty(player.scene);
                return $"{player.name} uses {made.name} now. {old} is still in the project.";
            }
        }

        // ─── The rider component ──────────────────────────────────────────────

        private static Component AddRider(GameObject player, Animator animator)
        {
            GameObject source = RiderPrefab;
            // Its helper objects first, so the component's links to them find them.
            Transform home = player.transform.Find("Internal Components");
            foreach (string name in HelperObjects)
            {
                if (Child(player, name) != null) continue;
                Transform original = Child(source, name);
                if (original == null) continue;
                GameObject made = Object.Instantiate(original.gameObject, home != null ? home : player.transform, false);
                made.name = name;
                Undo.RegisterCreatedObjectUndo(made, "Make rider");
                foreach (MonoBehaviour part in made.GetComponentsInChildren<MonoBehaviour>(true)) Repoint(part, source, player);
            }

            Component rider = Undo.AddComponent(player, RiderType);
            EditorUtility.CopySerialized(source.GetComponentInChildren(RiderType, true), rider);
            Repoint(rider, source, player);
            var serialized = new SerializedObject(rider);
            Set(serialized, "RightHand", animator.GetBoneTransform(HumanBodyBones.RightHand));
            Set(serialized, "LeftHand", animator.GetBoneTransform(HumanBodyBones.LeftHand));
            Set(serialized, "animator", animator);
            Set(serialized, "m_rigidBody", player.GetComponent<Rigidbody>());
            Set(serialized, "m_root", player.transform);
            Set(serialized, "MainCollider", player.GetComponent<CapsuleCollider>());
            // It collects these itself when the game starts.
            SerializedProperty colliders = serialized.FindProperty("colliders");
            if (colliders != null) colliders.arraySize = 0;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(rider);
            return rider;
        }

        private static Transform Child(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        private static void Set(SerializedObject target, string path, Object value)
        {
            SerializedProperty property = target.FindProperty(path);
            if (property != null) property.objectReferenceValue = value;
        }

        // Links to parts of the copied rider become links to the player's part of the same name; event calls left with
        // nothing to call are removed.
        private static void Repoint(Component component, GameObject source, GameObject player)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_GameObject" || property.name == "m_Script") continue;
                Object value = property.objectReferenceValue;
                GameObject owner = value is Component part ? part.gameObject : value as GameObject;
                if (owner == null || owner.transform.root.gameObject != source) continue;
                GameObject mine = owner == source ? player : Child(player, owner.name)?.gameObject;
                property.objectReferenceValue = mine == null ? null : value is Component original ? (Object)mine.GetComponent(original.GetType()) : mine;
            }
            property = serialized.GetIterator();
            var calls = new List<string>();
            while (property.Next(true))
                if (property.name == "m_Calls" && property.isArray) calls.Add(property.propertyPath);
            foreach (string path in calls)
            {
                SerializedProperty list = serialized.FindProperty(path);
                for (int i = list.arraySize - 1; i >= 0; i--)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target")?.objectReferenceValue == null) list.DeleteArrayElementAtIndex(i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─── Controls ─────────────────────────────────────────────────────────

        // The input link's rows, by name: the component is in an assembly this one doesn't use.
        private static IList RowsOf(Component link, int map)
        {
            var maps = link.GetType().GetField("m_MapButtons")?.GetValue(link) as IList;
            if (maps == null || map >= maps.Count) return null;
            return maps[map].GetType().GetField("buttons")?.GetValue(maps[map]) as IList;
        }

        private static string NameOf(object row) => row.GetType().GetField("name")?.GetValue(row) as string ?? row.GetType().GetProperty("Name")?.GetValue(row) as string;

        private static bool AddRows(GameObject player, Component rider)
        {
            Component link = LinkOf(player);
            GameObject source = RiderPrefab;
            Component theirs = source.GetComponents<MonoBehaviour>().FirstOrDefault(value => value != null && value.GetType() == link.GetType());
            IList mine = RowsOf(link, 0), from = theirs != null ? RowsOf(theirs, 0) : null;
            if (mine == null || from == null) return false;
            var have = new HashSet<string>(mine.Cast<object>().Select(NameOf));
            List<object> missing = from.Cast<object>().Where(row => Rows.Contains(NameOf(row)) && !have.Contains(NameOf(row))).ToList();
            if (missing.Count == 0) return false;
            Undo.RecordObject(link, "Riding controls");
            foreach (object row in missing) mine.Add(JsonUtility.FromJson(JsonUtility.ToJson(row), row.GetType()));
            EditorUtility.SetDirty(link);
            Repoint(link, source, player);
            PrefabUtility.RecordPrefabInstancePropertyModifications(link);
            return true;
        }

        // ─── Arriving in a scene ──────────────────────────────────────────────

        private static void Connect(GameObject player, Component rider)
        {
            MalbersCarrierRiding riding = player.GetComponent<MalbersCarrierRiding>();
            if (riding == null) riding = Undo.AddComponent<MalbersCarrierRiding>(player);
            Undo.RecordObject(riding, "Arrive riding");
            riding.EditorSetAnimals(InventoryV3AnimalPrefabs.EnsureList());
            (MalbersCarrierRiding.AnimalEvent setMount, UnityEvent getOn, UnityEvent getOff) = riding.EditorEvents;
            if (setMount.GetPersistentEventCount() == 0 && Call<UnityAction<GameObject>>(rider, "Set_StoredMount", typeof(GameObject)) is UnityAction<GameObject> set)
                UnityEditor.Events.UnityEventTools.AddPersistentListener(setMount, set);
            if (getOn.GetPersistentEventCount() == 0 && Call<UnityAction>(rider, "Start_Mounted") is UnityAction on)
                UnityEditor.Events.UnityEventTools.AddPersistentListener(getOn, on);
            if (getOff.GetPersistentEventCount() == 0 && Call<UnityAction>(rider, "ForceDismount") is UnityAction off)
                UnityEditor.Events.UnityEventTools.AddPersistentListener(getOff, off);
            EditorUtility.SetDirty(riding);
            PrefabUtility.RecordPrefabInstancePropertyModifications(riding);
        }

        private static T Call<T>(Component rider, string method, params Type[] parameters) where T : Delegate
        {
            MethodInfo found = rider.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public, null, parameters, null);
            return found != null ? Delegate.CreateDelegate(typeof(T), rider, found) as T : null;
        }

        /// <summary>True when a riding player is also connected to arrive riding in this scene.</summary>
        public static bool ArrivesRiding(GameObject player)
        {
            MalbersCarrierRiding riding = player != null ? player.GetComponent<MalbersCarrierRiding>() : null;
            return riding != null && riding.Animals != null && riding.EditorEvents.setMount.GetPersistentEventCount() > 0 && riding.EditorEvents.getOn.GetPersistentEventCount() > 0;
        }

        // ─── The scenes the doors lead to ─────────────────────────────────────

        private static readonly Dictionary<string, (Hash128 hash, bool riding)> scenesChecked = new Dictionary<string, (Hash128, bool)>();

        /// <summary>The scenes this scene's doors lead to that have nothing to ride with yet, by path.</summary>
        public static List<string> ScenesWithoutRider(Scene scene)
        {
            var found = new List<string>();
            if (RiderType == null) return found;
            foreach (InventorySceneTransition door in Object.FindObjectsByType<InventorySceneTransition>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (door.gameObject.scene != scene || string.IsNullOrWhiteSpace(door.SceneName)) continue;
                string path = PathOf(door.SceneName);
                if (path != null && path != scene.path && !found.Contains(path) && !HasRider(path)) found.Add(path);
            }
            return found;
        }

        private static string PathOf(string sceneName)
        {
            foreach (EditorBuildSettingsScene listed in EditorBuildSettings.scenes)
                if (System.IO.Path.GetFileNameWithoutExtension(listed.path) == sceneName && System.IO.File.Exists(listed.path)) return listed.path;
            return null;
        }

        // From the scene file, without opening it: whether anything in it is a rider that arrives riding.
        private static bool HasRider(string path)
        {
            Hash128 hash = AssetDatabase.GetAssetDependencyHash(path);
            if (scenesChecked.TryGetValue(path, out (Hash128 hash, bool riding) known) && known.hash == hash) return known.riding;
            InventoryAnimalList list = InventoryV3AnimalPrefabs.List;
            bool riding = list != null && AssetDatabase.GetDependencies(path, true).Contains(AssetDatabase.GetAssetPath(list));
            scenesChecked[path] = (hash, riding);
            return riding;
        }

        /// <summary>Asks first, since it saves other scenes and Ctrl+Z can't undo that. Returns what it did, or null when not wanted.</summary>
        public static List<InventoryV3CarrierSetupLine> AskAndSetUpScenes(ICollection<string> paths)
        {
            string names = string.Join(", ", paths.Select(System.IO.Path.GetFileNameWithoutExtension));
            if (!EditorUtility.DisplayDialog("Set the player up to ride", $"This opens {names}, sets the player there up to ride, and saves. Ctrl+Z can't undo it.", "Set up and save", "Cancel")) return null;
            List<InventoryV3CarrierSetupLine> lines = SetUpScenes(paths);
            Debug.Log("[Inventory V3] " + string.Join(" · ", lines.Select(line => line.Text)));
            InventoryV3ProjectAuditService.Invalidate();
            return lines;
        }

        /// <summary>Opens each scene beside the open one, sets its player up to ride, saves it and closes it again.</summary>
        public static List<InventoryV3CarrierSetupLine> SetUpScenes(IEnumerable<string> paths)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            Scene active = SceneManager.GetActiveScene();
            foreach (string path in paths)
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    GameObject player = InventoryV3OneClickSetup.FindPlayer(scene, out _);
                    string problem = player == null ? "it has no player" : Problem(player);
                    if (problem != null) { lines.Add(new InventoryV3CarrierSetupLine(false, $"{scene.name}: {problem}")); continue; }
                    Make(player);
                    bool saved = EditorSceneManager.SaveScene(scene);
                    lines.Add(new InventoryV3CarrierSetupLine(saved, saved ? $"{scene.name}: {player.name} can ride" : $"{scene.name} couldn't be saved"));
                }
                finally
                {
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                    if (active.IsValid()) SceneManager.SetActiveScene(active);
                }
            }
            return lines;
        }
    }
}
