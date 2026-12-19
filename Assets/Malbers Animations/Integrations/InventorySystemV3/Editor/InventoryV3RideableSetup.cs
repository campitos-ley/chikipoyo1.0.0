using System;
using System.Collections.Generic;
using System.Linq;
using MalbersAnimations.Controller;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Makes an animal rideable with Horse AnimSet Pro, the way its own horses are built: its Montura prefab (the Mount, the
    /// mount triggers, the seat, the feet and knee targets and the camera point) sized to the animal and tied to its spine, and
    /// an input link the rider drives it with. Horse AnimSet Pro is optional, so it's only ever found by name: nothing here
    /// compiles against it, and without it this does nothing and says so.
    /// </summary>
    public static class InventoryV3RideableSetup
    {
        // Horse AnimSet Pro's own prefabs, found by GUID so moved folders still work.
        private const string MountPrefabGuid = "d20147f4881611b4eb7ab5c8933b0298";
        private const string HorsePrefabGuid = "b3128c97455faa7469488d4d4207e515";
        private const string InputLinkType = "MInputLink";
        // The Montura prefab's seat sits on a horse's back at this height.
        private const float HorseSeatHeight = 1.6f;
        private const float LowSeat = 1.45f;
        // Below this a seated person's boots reach the ground.
        private const float ShortSeat = 1.25f;
        // The prefab's side triggers: this far from the middle, which is this far out from a horse's side.
        private const float HorseTriggerSide = 0.45f, TriggerGap = 0.15f;
        private static readonly string[] SpineBones = { "Spine1", "Spine 1", "Spine_1", "Spine", "Spine2", "Pelvis", "CG" };

        private static Type mountType;

        private static Type MountType => mountType ??= Find("Mount");

        private static Type Find(string name) =>
            TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(type => type.FullName == InventoryV3IndependenceCheck.HorseAnimSetProNamespace + "." + name);

        private static GameObject Prefab(string guid) => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));

        /// <summary>True when Horse AnimSet Pro's riding system and its mount prefab are in the project.</summary>
        public static bool Available => MountType != null && Prefab(MountPrefabGuid) != null;

        public const string NotAvailable = "Riding needs Horse AnimSet Pro, which isn't in this project. The bags still work on foot.";

        /// <summary>The animal's Mount component, or null when nobody can ride it yet.</summary>
        public static Component MountOf(GameObject animal) => animal != null && MountType != null ? animal.GetComponentInChildren(MountType, true) : null;

        /// <summary>Whether the scene's player can ride, for the page. Null without Horse AnimSet Pro or a player.</summary>
        public static InventoryV3CarrierSetupLine? PlayerLine(GameObject player)
        {
            if (MountType == null || player == null) return null;
            return InventoryV3RiderSetup.CanRide(player)
                ? new InventoryV3CarrierSetupLine(true, player.name + " is a rider and can ride it")
                : new InventoryV3CarrierSetupLine(false, player.name + " can't ride it yet");
        }

        /// <summary>What <see cref="Make"/> would add, without changing anything.</summary>
        public static List<InventoryV3CarrierSetupLine> Preview(GameObject animal)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            if (!Available) { lines.Add(new InventoryV3CarrierSetupLine(false, NotAvailable)); return lines; }
            if (MountOf(animal) != null) { lines.Add(new InventoryV3CarrierSetupLine(true, "Already rideable: its Mount stays as it is")); return lines; }
            Transform spine = Spine(animal);
            lines.Add(new InventoryV3CarrierSetupLine(true, "Rideable: Horse AnimSet Pro's Mount, with a seat, mount triggers and a camera point"));
            lines.Add(new InventoryV3CarrierSetupLine(spine != null, spine != null
                ? $"The seat follows bone '{spine.name}', {Seat(animal, spine, out _).y - animal.transform.position.y:0.0} m up"
                : "No spine bone found: the seat stays on the animal's root. Move Mount Base in the Hierarchy."));
            float height = Seat(animal, spine, out _).y - animal.transform.position.y;
            if (height < ShortSeat)
                lines.Add(new InventoryV3CarrierSetupLine(false, $"It's a small animal: at {height:0.0} m up, a rider's feet can touch the ground. Scale it up first if that looks wrong"));
            lines.Add(new InventoryV3CarrierSetupLine(true, animal.GetComponent<IInputSource>() != null
                ? "The rider drives it with the input link it has" : "An input link, so the rider can drive it"));
            if (animal.GetComponent<PlayerInput>() != null)
                lines.Add(new InventoryV3CarrierSetupLine(true, "It's a player-controlled animal: its own controls are switched off until someone rides it"));
            return lines;
        }

        /// <summary>Makes the animal rideable. Call inside an Undo group; every change is undoable.</summary>
        public static List<InventoryV3CarrierSetupLine> Make(GameObject animal)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            if (!Available) { lines.Add(new InventoryV3CarrierSetupLine(false, NotAvailable)); return lines; }
            if (MountOf(animal) != null) { lines.Add(new InventoryV3CarrierSetupLine(true, "Already rideable")); return lines; }
            MAnimal controller = animal.GetComponent<MAnimal>();
            if (controller == null) { lines.Add(new InventoryV3CarrierSetupLine(false, "No Animal Controller (MAnimal) on " + animal.name)); return lines; }

            Transform spine = Spine(animal);
            Vector3 seat = Seat(animal, spine, out float halfWidth);
            float size = Mathf.Clamp((seat.y - animal.transform.position.y) / HorseSeatHeight, 0.45f, 2.5f);

            var montura = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(MountPrefabGuid), animal.scene);
            Undo.RegisterCreatedObjectUndo(montura, "Make rideable");
            Transform parent = animal.transform.Find("Internal Components");
            Undo.SetTransformParent(montura.transform, parent != null ? parent : animal.transform, "Make rideable");
            montura.transform.SetPositionAndRotation(animal.transform.position, animal.transform.rotation);
            // The rider keeps human size on a scaled animal.
            Vector3 scale = montura.transform.parent.lossyScale;
            montura.transform.localScale = new Vector3(Inverse(scale.x), Inverse(scale.y), Inverse(scale.z));

            Transform seatPoint = Child(montura, "Mount Base");
            if (seatPoint != null) seatPoint.position = seat;
            Transform triggers = Child(montura, "Mount Triggers");
            if (triggers != null)
            {
                // Beside the body, as far out as they are on a horse: a wide, low animal would otherwise hide them inside it.
                triggers.localScale = new Vector3((halfWidth + TriggerGap) / HorseTriggerSide, size, size);
                // The trigger over the back gets on by itself when the rider drops onto it. On a low animal it reaches a person
                // standing beside it, so there it waits for the button like the others.
                if (seat.y - animal.transform.position.y < LowSeat)
                    foreach (MonoBehaviour trigger in triggers.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (trigger == null) continue;
                        var each = new SerializedObject(trigger);
                        SerializedProperty auto = each.FindProperty("AutoMount.ConstantValue");
                        if (auto == null || !auto.boolValue) continue;
                        auto.boolValue = false;
                        each.ApplyModifiedProperties();
                    }
            }
            Transform view = Child(montura, "CM Mount Camera State");
            if (view != null) view.position = seat + Vector3.up * 0.65f;

            Component mount = montura.GetComponentInChildren(MountType, true);
            var serialized = new SerializedObject(mount);
            Set(serialized, "Animal", controller);
            serialized.ApplyModifiedProperties();

            // The prefab leaves these for each horse: the bone its seat follows, and what the riding camera looks at.
            if (seatPoint != null) FillCalls(seatPoint.GetComponents<MonoBehaviour>(), "SetParent", spine != null ? spine : animal.transform);
            if (view != null) FillCalls(view.GetComponents<MonoBehaviour>(), null, view);
            lines.Add(new InventoryV3CarrierSetupLine(true, spine != null ? $"Rideable: the seat follows bone '{spine.name}'" : "Rideable: the seat follows the animal's root"));

            lines.AddRange(EnsureInput(animal, controller));
            return lines;
        }

        // ─── Input ────────────────────────────────────────────────────────────

        // A mount's input link waits switched off; the Mount hands it the rider's controls and switches it on. The horse's own
        // link has the right rows (speed up and down, sprint, jump), so a missing one is copied from it.
        private static List<InventoryV3CarrierSetupLine> EnsureInput(GameObject animal, MAnimal controller)
        {
            var lines = new List<InventoryV3CarrierSetupLine>();
            var own = animal.GetComponent<PlayerInput>();
            var link = animal.GetComponent<IInputSource>() as MonoBehaviour;
            if (link != null)
            {
                if (own != null)
                {
                    Undo.RecordObject(own, "Make rideable");
                    own.enabled = false;
                    EditorUtility.SetDirty(own);
                }
                Undo.RecordObject(link, "Make rideable");
                link.enabled = false;
                EditorUtility.SetDirty(link);
                lines.Add(new InventoryV3CarrierSetupLine(true, "The rider drives it"));
                return lines;
            }

            GameObject horse = Prefab(HorsePrefabGuid);
            Component source = horse != null ? horse.GetComponents<MonoBehaviour>().FirstOrDefault(value => value != null && value.GetType().Name == InputLinkType) : null;
            if (source == null)
            {
                lines.Add(new InventoryV3CarrierSetupLine(false, "No input link could be copied from Horse AnimSet Pro's horse. Add an MInput Link to the animal so the rider can drive it."));
                return lines;
            }
            Component added = Undo.AddComponent(animal, source.GetType());
            EditorUtility.CopySerialized(source, added);
            // Its rows call the horse's MAnimal: point them at this animal.
            var serialized = new SerializedObject(added);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || !(property.objectReferenceValue is Component target) || target.gameObject != horse) continue;
                property.objectReferenceValue = target is MAnimal ? controller : animal.GetComponent(target.GetType());
            }
            serialized.ApplyModifiedProperties();
            if (added is Behaviour behaviour) behaviour.enabled = false;
            EditorUtility.SetDirty(added);
            lines.Add(new InventoryV3CarrierSetupLine(true, "The rider drives it (input link added)"));
            return lines;
        }

        // ─── Measuring ────────────────────────────────────────────────────────

        private static Transform Spine(GameObject animal) =>
            SpineBones.Select(name => InventoryV3CarrierSetup.FindBone(animal.transform, name)).FirstOrDefault(bone => bone != null);

        // On top of the back over the spine bone, measured on the animal's own mesh; a share of the spine's height without one.
        private static Vector3 Seat(GameObject animal, Transform spine, out float halfWidth)
        {
            Vector3 ground = animal.transform.position;
            Vector3 bone = spine != null ? spine.position : ground + Vector3.up * HorseSeatHeight;
            float height = Mathf.Max(0.2f, bone.y - ground.y);
            float top = bone.y + height * 0.25f;
            float found = float.NegativeInfinity;
            float near = Mathf.Max(0.08f, height * 0.12f);
            float widest = 0f;
            foreach (SkinnedMeshRenderer skin in animal.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.sharedMesh == null || !skin.enabled) continue;
                var baked = new Mesh();
                try
                {
                    skin.BakeMesh(baked, true);
                    Matrix4x4 toWorld = skin.transform.localToWorldMatrix;
                    foreach (Vector3 vertex in baked.vertices)
                    {
                        Vector3 point = toWorld.MultiplyPoint3x4(vertex);
                        Vector3 local = Quaternion.Inverse(animal.transform.rotation) * (point - bone);
                        // How wide the body is around the seat (not the legs below it).
                        if (Mathf.Abs(local.z) < height * 0.25f && Mathf.Abs(local.y) < height * 0.3f) widest = Mathf.Max(widest, Mathf.Abs(local.x));
                        // Straight above the bone, and no higher than a back can be (not the neck, mane or a raised tail).
                        if (Mathf.Abs(local.x) > near || Mathf.Abs(local.z) > near || local.y < 0f || local.y > height * 0.6f) continue;
                        found = Mathf.Max(found, point.y);
                    }
                }
                finally { Object.DestroyImmediate(baked); }
            }
            halfWidth = Mathf.Clamp(widest > 0f ? widest : height * 0.25f, 0.15f, 1.5f);
            return new Vector3(bone.x, found > bone.y ? found : top, bone.z);
        }

        // ─── Small helpers ────────────────────────────────────────────────────

        private static float Inverse(float value) => Mathf.Abs(value) < 0.0001f ? 1f : 1f / value;

        private static Transform Child(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        private static void Set(SerializedObject target, string path, Object value)
        {
            SerializedProperty property = target.FindProperty(path);
            if (property != null) property.objectReferenceValue = value;
        }

        // Fills a saved event call's empty Transform argument (only calls to method, when given).
        private static void FillCalls(IEnumerable<MonoBehaviour> components, string method, Transform value)
        {
            foreach (MonoBehaviour component in components)
            {
                if (component == null) continue;
                var serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                bool changed = false;
                while (property.Next(true))
                {
                    if (property.name != "m_ObjectArgument" || property.objectReferenceValue != null) continue;
                    string arguments = property.propertyPath.Substring(0, property.propertyPath.LastIndexOf('.'));
                    string type = serialized.FindProperty(arguments + ".m_ObjectArgumentAssemblyTypeName")?.stringValue ?? string.Empty;
                    string called = serialized.FindProperty(arguments.Substring(0, arguments.LastIndexOf('.')) + ".m_MethodName")?.stringValue ?? string.Empty;
                    if (!type.StartsWith("UnityEngine.Transform", StringComparison.Ordinal) || (method != null && called != method)) continue;
                    property.objectReferenceValue = value;
                    changed = true;
                }
                if (changed) serialized.ApplyModifiedProperties();
            }
        }
    }
}
