using System;
using System.Collections.Generic;
using System.Linq;
using MalbersAnimations.Controller;
using MalbersAnimations.IK;
using MalbersAnimations.Items;
using MalbersAnimations.Scriptables;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>The parts of Malbers' Super Item template a character can take, one by one.</summary>
    [Flags]
    public enum InventoryV3TemplatePart
    {
        None = 0,
        Animator = 1 << 0,
        Modes = 1 << 1,
        ActionConditions = 1 << 2,
        IK = 1 << 3,
        CameraTarget = 1 << 4,
        EquipAttach = 1 << 5,
        EquipGrip = 1 << 6,
    }

    /// <summary>How a character differs from its Super Item template, part by part. Reading it never changes anything.</summary>
    public sealed class InventoryV3TemplateMatchReport
    {
        public GameObject Character;
        public GameObject Template;
        /// <summary>The character is made from the template's own prefab, so it has the template's rig and proportions.</summary>
        public bool SameRig;
        /// <summary>Parts that differ and can be matched. Each has a line in <see cref="Lines"/>.</summary>
        public InventoryV3TemplatePart Offered;
        /// <summary>Offered parts ticked by default: those that only add what is missing (everything, on the template's own rig).</summary>
        public InventoryV3TemplatePart Recommended;
        /// <summary>What matching each offered part does, in words.</summary>
        public readonly Dictionary<InventoryV3TemplatePart, string> Lines = new Dictionary<InventoryV3TemplatePart, string>();
        /// <summary>Differences that keep Super Item weapons from working as Malbers intended. Empty when they work.</summary>
        public readonly List<string> Reasons = new List<string>();

        public bool Matches => Reasons.Count == 0;

        /// <summary>The offered parts in the order they are listed and applied.</summary>
        public IEnumerable<InventoryV3TemplatePart> Parts =>
            InventoryV3SuperItemTemplateMatch.Order.Where(part => (Offered & part) != 0);
    }

    /// <summary>
    /// Compares a Malbers character with the Animal Controller's Super Item template (Human Player, or Steve Player for a
    /// Steve) and, only when asked, gives it the parts it picks: weapon layers in the Animator, missing modes and abilities,
    /// action conditions, IK bone targets, camera states and the equip points' grip.
    ///
    /// The character's own setup is kept unless a part says otherwise. A controller counts as fine when it has the template
    /// controller's layers and parameters (a renamed copy, an override, a rider controller built on it), and modes, IK and
    /// camera parts are only ever added. Every change is undoable, and on a prefab instance it is an override in the scene:
    /// the prefab asset is never edited. Nothing here runs by itself: One-Click Setup and Health only report the difference.
    /// </summary>
    public static class InventoryV3SuperItemTemplateMatch
    {
        public const string TemplatePath = "Assets/Malbers Animations/Animal Controller/Human/Human Player (Super Item).prefab";
        /// <summary>Malbers' own Super Item Steve: the reference for characters made from the Steve prefabs.</summary>
        public const string SteveTemplatePath = "Assets/Malbers Animations/Animal Controller/Human/Steve Player (Super Item).prefab";
        public const string IssueId = "INV3-MALBERS-SUPERITEM-002";

        internal static readonly InventoryV3TemplatePart[] Order =
        {
            InventoryV3TemplatePart.Modes, InventoryV3TemplatePart.ActionConditions, InventoryV3TemplatePart.IK,
            InventoryV3TemplatePart.CameraTarget, InventoryV3TemplatePart.Animator, InventoryV3TemplatePart.EquipAttach,
            InventoryV3TemplatePart.EquipGrip,
        };

        public static GameObject Template => AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePath);

        private static bool IsSteve(GameObject character)
        {
            GameObject source = character != null ? PrefabUtility.GetCorrespondingObjectFromOriginalSource(character) : null;
            string path = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
            return path.Contains("/Steve") || character != null && character.name.StartsWith("Steve");
        }

        /// <summary>The template a character is matched to: Malbers' Super Item Steve for a Steve, else the Human Player.</summary>
        public static GameObject TemplateFor(GameObject character)
        {
            GameObject steveTemplate = IsSteve(character) ? AssetDatabase.LoadAssetAtPath<GameObject>(SteveTemplatePath) : null;
            return steveTemplate != null ? steveTemplate : Template;
        }

        /// <summary>True when the character is made from the template's prefab (or is a Steve matched to Malbers' Steve).</summary>
        public static bool SameRig(GameObject template, GameObject character)
        {
            if (template == null || character == null) return false;
            if (IsSteve(character) && AssetDatabase.GetAssetPath(template) == SteveTemplatePath) return true;
            Object source = PrefabUtility.GetCorrespondingObjectFromSource(character);
            while (source != null)
            {
                if (source == template) return true;
                source = PrefabUtility.GetCorrespondingObjectFromSource(source);
            }
            return false;
        }

        private static RuntimeAnimatorController ControllerOf(GameObject template) =>
            template != null && template.GetComponent<Animator>() != null ? template.GetComponent<Animator>().runtimeAnimatorController : null;

        private static string Name(Object value) => value != null ? value.name : "nothing";

        private static string Plural(int count, string one, string many) => count == 1 ? one : many;

        private static string Names(IReadOnlyList<string> names, int shown = 4) =>
            names.Count <= shown ? string.Join(", ", names) : string.Join(", ", names.Take(shown)) + $" and {names.Count - shown} more";

        // ─── Check ──────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Why this character doesn't work with Super Item weapons as Malbers intended, or null when it does (or isn't a
        /// Super Item character).
        /// </summary>
        public static string Mismatch(GameObject character)
        {
            InventoryV3TemplateMatchReport report = Check(character);
            return report.Matches ? null : string.Join("; ", report.Reasons);
        }

        /// <summary>Compares the character with its template, part by part.</summary>
        public static InventoryV3TemplateMatchReport Check(GameObject character)
        {
            var report = new InventoryV3TemplateMatchReport { Character = character, Template = TemplateFor(character) };
            GameObject template = report.Template;
            if (character == null || template == null || character.GetComponent<SuperItemManager>() == null) return report;
            Animator animator = character.GetComponent<Animator>();
            MAnimal animal = character.GetComponent<MAnimal>();
            MAnimal templateAnimal = template.GetComponent<MAnimal>();
            if (animator == null || animal == null || templateAnimal == null) return report;
            report.SameRig = SameRig(template, character);

            // Modes: only what's missing is added; the character's own modes and abilities are kept.
            List<string> modes = ModeGaps(templateAnimal, animal);
            if (modes.Count > 0)
            {
                Offer(report, InventoryV3TemplatePart.Modes, true, $"Add what's missing from the template's modes: {Names(modes)}. Your own modes are kept.");
                report.Reasons.Add($"its modes lack the template's {Names(modes)}");
            }

            SuperItemManager fromManager = template.GetComponent<SuperItemManager>(), toManager = character.GetComponent<SuperItemManager>();
            if (fromManager != null && fromManager.ActionConditions.Count > 0 && toManager.ActionConditions.Count == 0)
            {
                Offer(report, InventoryV3TemplatePart.ActionConditions, true,
                    "Copy the template's Super Item action conditions (yours are empty), so weapon actions wait for the right state.");
                report.Reasons.Add("its Super Item Manager has no action conditions");
            }

            string ik = IKGap(template, character);
            if (ik != null)
            {
                Offer(report, InventoryV3TemplatePart.IK, true, $"Add the template's missing IK ({ik}), so a bow turns the spine toward the aim. Your own IK is kept.");
                report.Reasons.Add($"its IK Manager lacks the template's {ik}");
            }

            List<string> cameraParts = MissingCameraTargetParts(template, character);
            if (cameraParts.Count > 0)
            {
                Offer(report, InventoryV3TemplatePart.CameraTarget, true, $"Add the camera target's {Names(cameraParts)} (camera settings, strafe and sprint camera states).");
                report.Reasons.Add("its camera target lacks the template's " + Names(cameraParts));
            }

            // A controller works when it has the template controller's weapon layers and parameters. Switching is offered
            // for any other controller, but only counts as a problem (and is only ticked on the template's own rig) when
            // parts are missing.
            RuntimeAnimatorController controller = ControllerOf(template);
            // A riding animator is that controller with riding added: switching back would stop the character riding.
            bool ridingCopy = InventoryV3RidingAnimator.HasRidingLayer(animator.runtimeAnimatorController) &&
                              MissingControllerParts(animator.runtimeAnimatorController, controller) == null;
            if (controller != null && animator.runtimeAnimatorController != controller && !ridingCopy)
            {
                string missing = MissingControllerParts(animator.runtimeAnimatorController, controller);
                Offer(report, InventoryV3TemplatePart.Animator, missing != null && report.SameRig,
                    $"Switch the Animator to {controller.name}. This replaces {Name(animator.runtimeAnimatorController)}" +
                    (missing != null ? ", which can't play Super Item weapons." : ", which already has the weapon layers."));
                if (missing != null) report.Reasons.Add(missing);
            }

            // Equip points: Super Item weapons expect Local Pos/Rot off. The grip pose only means something on the
            // template's own rig: another character's hands sit elsewhere, so its placement is never flagged.
            EquipGaps(template, character, out List<string> attach, out List<string> grip);
            if (attach.Count > 0)
            {
                Offer(report, InventoryV3TemplatePart.EquipAttach, report.SameRig,
                    $"Use the template's attach settings (Local Pos/Rot) on the {Names(attach)} equip {Plural(attach.Count, "point", "points")}.");
                report.Reasons.Add($"its equip points ({Names(attach)}) attach weapons differently from the template (Local Pos/Rot)");
            }
            if (grip.Count > 0)
            {
                Offer(report, InventoryV3TemplatePart.EquipGrip, report.SameRig,
                    $"Move the {Names(grip)} equip {Plural(grip.Count, "point", "points")} to the template's weapon grip. This replaces your own hand placement.");
                if (report.SameRig) report.Reasons.Add($"its equip points ({Names(grip)}) don't hold weapons in the template's grip");
            }
            return report;
        }

        private static void Offer(InventoryV3TemplateMatchReport report, InventoryV3TemplatePart part, bool recommended, string line)
        {
            report.Offered |= part;
            if (recommended) report.Recommended |= part;
            report.Lines[part] = line;
        }

        // ─── Apply ──────────────────────────────────────────────────────────────────────────────────────────────

        [MenuItem("Tools/Malbers Animations/Inventory V3/Maintenance/Match Super Item Template On Selected Player")]
        private static void FromMenu()
        {
            GameObject character = Selection.activeGameObject != null && Selection.activeGameObject.GetComponentInParent<MAnimal>() != null
                ? Selection.activeGameObject.GetComponentInParent<MAnimal>().gameObject
                : null;
            if (character == null) Debug.Log("[Inventory V3] Select a Malbers character first.");
            else InventoryV3SuperItemTemplateMatchWindow.Open(character);
        }

        /// <summary>Gives the character the picked parts of its template. Returns what it did, in words.</summary>
        public static string Apply(GameObject character, InventoryV3TemplatePart parts)
        {
            if (character == null) return "No character.";
            InventoryV3TemplateMatchReport report = Check(character);
            GameObject template = report.Template;
            if (template == null) return "The Super Item template was not found.";
            Animator animator = character.GetComponent<Animator>();
            MAnimal animal = character.GetComponent<MAnimal>();
            SuperItemManager manager = character.GetComponent<SuperItemManager>();
            if (animator == null || animal == null || manager == null) return $"{character.name} is not a Malbers Super Item character.";
            parts &= report.Offered;
            if (parts == InventoryV3TemplatePart.None) return $"Nothing to change on {character.name}.";

            int group = Undo.GetCurrentGroup();
            var done = new List<string>();

            if ((parts & InventoryV3TemplatePart.Modes) != 0)
            {
                int added = AddModes(template.GetComponent<MAnimal>(), animal, template, character);
                done.Add($"{added} missing mode{(added == 1 ? "" : "s")} and abilit{(added == 1 ? "y" : "ies")}");
            }
            if ((parts & InventoryV3TemplatePart.ActionConditions) != 0)
            {
                CopyConditions(template.GetComponent<SuperItemManager>(), manager, template, character);
                done.Add("the Super Item action conditions");
            }
            if ((parts & InventoryV3TemplatePart.IK) != 0)
            {
                string ik = AddIK(template, character);
                if (ik != null) done.Add(ik);
            }
            if ((parts & InventoryV3TemplatePart.CameraTarget) != 0)
            {
                int cameraParts = CopyCameraTarget(template, character);
                if (cameraParts > 0) done.Add($"{cameraParts} camera target part{(cameraParts == 1 ? "" : "s")} (camera settings, strafe and sprint camera states)");
            }
            RuntimeAnimatorController controller = ControllerOf(template);
            if ((parts & InventoryV3TemplatePart.Animator) != 0 && controller != null)
            {
                Undo.RecordObject(animator, "Match Super Item template");
                animator.runtimeAnimatorController = controller;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                done.Add("Animator on " + controller.name);
            }
            bool attach = (parts & InventoryV3TemplatePart.EquipAttach) != 0, grip = (parts & InventoryV3TemplatePart.EquipGrip) != 0;
            if (attach || grip)
            {
                int points = CopyEquipPoints(template, character, attach, grip);
                if (points > 0) done.Add($"the template's {(attach && grip ? "attach settings and grip" : attach ? "attach settings" : "grip")} on {points} equip point{(points == 1 ? "" : "s")}");
            }

            Undo.SetCurrentGroupName("Match Super Item template");
            Undo.CollapseUndoOperations(group);
            if (character.scene.IsValid()) EditorSceneManager.MarkSceneDirty(character.scene);
            return $"{character.name} took from the {template.name} template: " + string.Join(", ", done) + ".";
        }

        // ─── Ignoring a character ───────────────────────────────────────────────────────────────────────────────

        // Remembered in the Helper's project settings (shared through version control) by the character's scene object id.
        private static string IgnoreKey(GameObject character)
        {
            if (character == null || EditorUtility.IsPersistent(character)) return null;
            GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(character);
            return id.identifierType == 0 || id.assetGUID.Empty() ? null : id.ToString();
        }

        /// <summary>True when the user said this character differs from the template on purpose.</summary>
        public static bool IsIgnored(GameObject character)
        {
            string key = IgnoreKey(character);
            return key != null && InventoryV3HelperSettings.instance.IsTemplateMatchIgnored(key);
        }

        /// <summary>Stops (or resumes) template warnings for this character. False when it can't be remembered (an unsaved scene).</summary>
        public static bool SetIgnored(GameObject character, bool ignored)
        {
            string key = IgnoreKey(character);
            if (key == null) return false;
            InventoryV3HelperSettings.instance.SetTemplateMatchIgnored(key, ignored);
            return true;
        }

        // ─── Animator ───────────────────────────────────────────────────────────────────────────────────────────

        private static AnimatorController Resolve(RuntimeAnimatorController controller)
        {
            while (controller is AnimatorOverrideController overrides) controller = overrides.runtimeAnimatorController;
            return controller as AnimatorController;
        }

        /// <summary>What the character's controller lacks of the template's (layers and parameters), or null when it has them all.</summary>
        public static string MissingControllerParts(RuntimeAnimatorController own, RuntimeAnimatorController template)
        {
            AnimatorController from = Resolve(template), to = Resolve(own);
            if (from == null) return null;
            if (own == null) return "its Animator has no controller";
            if (to == null || to == from) return null; // a controller we can't read is not guessed at
            var layers = new HashSet<string>(to.layers.Select(layer => layer.name));
            var parameters = new HashSet<string>(to.parameters.Select(parameter => parameter.name));
            List<string> missingLayers = from.layers.Select(layer => layer.name).Where(name => !layers.Contains(name)).ToList();
            List<string> missingParameters = from.parameters.Select(parameter => parameter.name).Where(name => !parameters.Contains(name)).ToList();
            if (missingLayers.Count == 0 && missingParameters.Count == 0) return null;
            var parts = new List<string>();
            if (missingLayers.Count > 0) parts.Add($"the {Names(missingLayers)} {Plural(missingLayers.Count, "layer", "layers")}");
            if (missingParameters.Count > 0) parts.Add($"the {Names(missingParameters)} {Plural(missingParameters.Count, "parameter", "parameters")}");
            return $"its Animator Controller ({own.name}) lacks {string.Join(" and ", parts)} of {from.name}";
        }

        // ─── Modes ──────────────────────────────────────────────────────────────────────────────────────────────

        // An ability is the same when its index is. A mode the character has but turned off is its own choice, left alone.
        private static List<Ability> MissingAbilities(Mode template, Mode own) =>
            (template.Abilities ?? new List<Ability>())
            .Where(ability => ability != null && (own.Abilities == null || !own.Abilities.Any(value => value != null && value.Index.Value == ability.Index.Value)))
            .ToList();

        private static List<string> ModeGaps(MAnimal from, MAnimal to)
        {
            var gaps = new List<string>();
            foreach (Mode mode in from.modes)
            {
                if (mode?.ID == null || !mode.Active) continue;
                Mode own = to.modes.FirstOrDefault(value => value?.ID == mode.ID);
                if (own == null) { gaps.Add($"{mode.ID.name} mode"); continue; }
                int missing = MissingAbilities(mode, own).Count;
                if (missing > 0) gaps.Add($"{missing} {mode.ID.name} {Plural(missing, "ability", "abilities")}");
            }
            return gaps;
        }

        [Serializable]
        private sealed class ModesCopy
        {
            public List<Mode> modes = new List<Mode>();
        }

        [Serializable]
        private sealed class AbilitiesCopy
        {
            public List<Ability> abilities = new List<Ability>();
        }

        // Deep copies (abilities hold managed references, so a JSON round trip through Unity's own serializer is the
        // faithful copy) of the modes and abilities the character lacks, then references into the template are remapped.
        private static int AddModes(MAnimal from, MAnimal to, GameObject template, GameObject character)
        {
            if (from == null || to == null) return 0;
            Undo.RecordObject(to, "Match Super Item template");
            int added = 0;
            foreach (Mode mode in from.modes)
            {
                if (mode?.ID == null || !mode.Active) continue;
                Mode own = to.modes.FirstOrDefault(value => value?.ID == mode.ID);
                if (own == null)
                {
                    var copy = new ModesCopy();
                    EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(new ModesCopy { modes = new List<Mode> { mode } }), copy);
                    to.modes.Add(copy.modes[0]);
                    added++;
                    continue;
                }
                List<Ability> missing = MissingAbilities(mode, own);
                if (missing.Count == 0) continue;
                var abilities = new AbilitiesCopy();
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(new AbilitiesCopy { abilities = missing }), abilities);
                own.Abilities ??= new List<Ability>();
                own.Abilities.AddRange(abilities.abilities);
                added += missing.Count;
            }
            EditorUtility.SetDirty(to);
            RemapField(to, "modes", template, character);
            return added;
        }

        [Serializable]
        private sealed class ConditionsCopy
        {
            public MalbersAnimations.Conditions.Conditions2 conditions;
        }

        private static int CopyConditions(SuperItemManager from, SuperItemManager to, GameObject template, GameObject character)
        {
            if (from == null || to == null) return 0;
            string json = EditorJsonUtility.ToJson(new ConditionsCopy { conditions = from.ActionConditions });
            var copy = new ConditionsCopy();
            EditorJsonUtility.FromJsonOverwrite(json, copy);
            Undo.RecordObject(to, "Match Super Item template");
            to.ActionConditions = copy.conditions;
            EditorUtility.SetDirty(to);
            return RemapField(to, "ActionConditions", template, character);
        }

        // ─── IK ─────────────────────────────────────────────────────────────────────────────────────────────────

        // A Super Item weapon's runtime IK finds the bones it bends by tag in the IK Manager's Global Targets: a bow twists
        // the spine and clavicles toward the aim through them. Characters made before Super Item list only the head and
        // hand goals, so the bow is held wherever the animation leaves it, off the crosshair.
        private static List<IDPair<IKTag, TransformReference>> MissingTargets(IKManager from, IKManager to) =>
            (from.GlobalTargets ?? new List<IDPair<IKTag, TransformReference>>())
            .Where(target => target?.ID != null && (to.GlobalTargets == null || !to.GlobalTargets.Any(value => value?.ID == target.ID)))
            .ToList();

        private static List<IKSet> MissingSets(IKManager from, IKManager to) =>
            (from.sets ?? new List<IKSet>())
            .Where(set => set != null && (to.sets == null || !to.sets.Any(value => value != null && value.Name == set.Name)))
            .ToList();

        private static string IKGap(GameObject template, GameObject character)
        {
            IKManager from = template != null ? template.GetComponent<IKManager>() : null;
            IKManager to = character != null ? character.GetComponent<IKManager>() : null;
            if (from == null || to == null) return null;
            int targets = MissingTargets(from, to).Count;
            List<string> sets = MissingSets(from, to).Select(set => set.Name).ToList();
            var parts = new List<string>();
            if (targets > 0) parts.Add($"{targets} bone {Plural(targets, "target", "targets")}");
            if (sets.Count > 0) parts.Add($"the {Names(sets)} {Plural(sets.Count, "set", "sets")}");
            return parts.Count == 0 ? null : string.Join(" and ", parts);
        }

        [Serializable]
        private sealed class IKCopy
        {
            public List<IDPair<IKTag, TransformReference>> targets = new List<IDPair<IKTag, TransformReference>>();
            public List<IKSet> sets = new List<IKSet>();
        }

        private static string AddIK(GameObject template, GameObject character)
        {
            IKManager from = template.GetComponent<IKManager>(), to = character.GetComponent<IKManager>();
            if (from == null || to == null) return null;
            var missing = new IKCopy { targets = MissingTargets(from, to), sets = MissingSets(from, to) };
            if (missing.targets.Count == 0 && missing.sets.Count == 0) return null;
            var copy = new IKCopy();
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(missing), copy);
            Undo.RecordObject(to, "Match Super Item template");
            to.GlobalTargets ??= new List<IDPair<IKTag, TransformReference>>();
            to.GlobalTargets.AddRange(copy.targets);
            to.sets ??= new List<IKSet>();
            to.sets.AddRange(copy.sets);
            EditorUtility.SetDirty(to);
            int moved = RemapField(to, "GlobalTargets", template, character) + RemapField(to, "sets", template, character);
            return $"the template's missing IK ({copy.targets.Count} bone target{(copy.targets.Count == 1 ? "" : "s")}, {copy.sets.Count} set{(copy.sets.Count == 1 ? "" : "s")}, {moved} reference{(moved == 1 ? "" : "s")} moved to {character.name}'s own bones)";
        }

        // ─── Camera target ──────────────────────────────────────────────────────────────────────────────────────

        // The camera follows Player Core/CM Main Target. Malbers' Super Item characters give it what tells the camera rig
        // how to behave: an event raiser for the default camera settings, and the strafe and sprint camera states.
        private const string CameraTargetPath = "Player Core/CM Main Target";

        private static List<string> MissingCameraTargetParts(GameObject template, GameObject character)
        {
            var missing = new List<string>();
            Transform from = template != null ? template.transform.Find(CameraTargetPath) : null;
            Transform to = character != null ? character.transform.Find(CameraTargetPath) : null;
            if (from == null || to == null) return missing;
            foreach (Transform child in from)
                if (to.Find(child.name) == null) missing.Add(child.name);
            foreach (MonoBehaviour behaviour in from.GetComponents<MonoBehaviour>())
                if (behaviour != null && to.GetComponent(behaviour.GetType()) == null) missing.Add(behaviour.GetType().Name);
            return missing;
        }

        private static int CopyCameraTarget(GameObject template, GameObject character)
        {
            Transform from = template.transform.Find(CameraTargetPath);
            Transform to = character.transform.Find(CameraTargetPath);
            if (from == null || to == null) return 0;
            int copied = 0;
            var added = new List<Component>();
            foreach (MonoBehaviour behaviour in from.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null || to.GetComponent(behaviour.GetType()) != null) continue;
                Component component = Undo.AddComponent(to.gameObject, behaviour.GetType());
                EditorUtility.CopySerialized(behaviour, component);
                added.Add(component);
                copied++;
            }
            foreach (Transform child in from)
            {
                if (to.Find(child.name) != null) continue;
                GameObject copy = Object.Instantiate(child.gameObject, to);
                copy.name = child.name;
                copy.transform.SetLocalPositionAndRotation(child.localPosition, child.localRotation);
                Undo.RegisterCreatedObjectUndo(copy, "Match Super Item template");
                added.AddRange(copy.GetComponents<Component>());
                copied++;
            }
            // Anything that pointed inside the template now points at the character's own object with the same path.
            foreach (Component component in added)
            {
                if (component == null || component is Transform) continue;
                var serialized = new SerializedObject(component);
                SerializedProperty it = serialized.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    Object value = it.objectReferenceValue;
                    GameObject owner = value as GameObject ?? (value as Component)?.gameObject;
                    if (owner == null || owner.transform.root != template.transform) continue;
                    it.objectReferenceValue = Remap(value, owner, template, character);
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            return copied;
        }

        // ─── Equip points ───────────────────────────────────────────────────────────────────────────────────────

        // An equip point is a child of the character that HumanoidParent moves onto a hand bone when play starts. With
        // Local Pos/Rot on it snaps onto the bone's bare axes (the Weapon Manager's setup: each weapon carried its own grip
        // offset); Super Item weapons expect it off, so the point keeps the grip pose it was placed in around the hand.
        private static readonly string[] AttachFields = { "LocalPos", "LocalRot" };
        // The grip itself: the point's pose around the hand and HumanoidParent's offsets.
        private static readonly string[] GripFields = { "PosOffset", "RotOffset" };

        private static IEnumerable<(Transform Template, Transform Own, string Name)> EquipPointPairs(GameObject template, GameObject character)
        {
            SuperItemManager from = template != null ? template.GetComponent<SuperItemManager>() : null;
            SuperItemManager to = character != null ? character.GetComponent<SuperItemManager>() : null;
            if (from?.EquipPoints == null || to?.EquipPoints == null) yield break;
            foreach (SEquipPoint point in from.EquipPoints)
            {
                if (point?.ID == null || point.Point?.Value == null) continue;
                SEquipPoint own = to.EquipPoints.FirstOrDefault(value => value?.ID == point.ID);
                if (own?.Point?.Value == null) continue;
                yield return (point.Point.Value, own.Point.Value, point.ID.name);
            }
        }

        private static bool FieldsDiffer(Component from, Component to, string[] fields) =>
            from != null && to != null && fields.Any(field => Constant(from, field) != Constant(to, field));

        private static bool PoseDiffers(Transform from, Transform to, GameObject template, GameObject character) =>
            to.parent == character.transform && from.parent == template.transform &&
            (Vector3.Distance(from.localPosition, to.localPosition) > 0.01f || Quaternion.Angle(from.localRotation, to.localRotation) > 1f);

        private static void EquipGaps(GameObject template, GameObject character, out List<string> attach, out List<string> grip)
        {
            attach = new List<string>();
            grip = new List<string>();
            foreach ((Transform from, Transform to, string name) in EquipPointPairs(template, character))
            {
                Component fromAttach = Attach(from), toAttach = Attach(to);
                if (FieldsDiffer(fromAttach, toAttach, AttachFields)) attach.Add(name);
                if (FieldsDiffer(fromAttach, toAttach, GripFields) || PoseDiffers(from, to, template, character)) grip.Add(name);
            }
        }

        private static int CopyEquipPoints(GameObject template, GameObject character, bool attach, bool grip)
        {
            int copied = 0;
            foreach ((Transform from, Transform to, string _) in EquipPointPairs(template, character))
            {
                Component fromAttach = Attach(from), toAttach = Attach(to);
                bool attachDiffers = attach && FieldsDiffer(fromAttach, toAttach, AttachFields);
                bool gripDiffers = grip && (FieldsDiffer(fromAttach, toAttach, GripFields) || PoseDiffers(from, to, template, character));
                if (!attachDiffers && !gripDiffers) continue;
                // In the editor the point is still a child of the character root, where the template places it too.
                if (gripDiffers && to.parent == character.transform && from.parent == template.transform)
                {
                    Undo.RecordObject(to, "Match Super Item template");
                    to.SetLocalPositionAndRotation(from.localPosition, from.localRotation);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(to);
                }
                if (fromAttach != null && toAttach != null)
                {
                    var source = new SerializedObject(fromAttach);
                    var target = new SerializedObject(toAttach);
                    IEnumerable<string> fields = (attachDiffers ? AttachFields : Array.Empty<string>()).Concat(gripDiffers ? GripFields : Array.Empty<string>());
                    foreach (string field in fields)
                    {
                        SerializedProperty a = source.FindProperty(field), b = target.FindProperty(field);
                        if (a == null || b == null) continue;
                        CopyValue(a.Copy(), b.Copy());
                    }
                    target.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(toAttach);
                }
                copied++;
            }
            return copied;
        }

        private static Component Attach(Transform point) =>
            point != null ? point.GetComponents<MonoBehaviour>().FirstOrDefault(value => value != null && value.GetType().Name == "HumanoidParent") : null;

        // A Malbers reference field (BoolReference, Vector3Reference) as text, to compare the template's with the character's.
        private static string Constant(Component component, string field)
        {
            SerializedProperty property = new SerializedObject(component).FindProperty(field);
            if (property == null) return string.Empty;
            var values = new List<string>();
            SerializedProperty end = property.GetEndProperty();
            SerializedProperty it = property.Copy();
            bool enter = true;
            while (it.Next(enter) && !SerializedProperty.EqualContents(it, end))
            {
                enter = true;
                switch (it.propertyType)
                {
                    case SerializedPropertyType.Boolean: values.Add(it.boolValue.ToString()); break;
                    case SerializedPropertyType.Vector3: values.Add(it.vector3Value.ToString("F3")); enter = false; break;
                    case SerializedPropertyType.Float: values.Add(it.floatValue.ToString("F3")); break;
                    case SerializedPropertyType.ObjectReference: values.Add(it.objectReferenceValue != null ? it.objectReferenceValue.name : "-"); break;
                }
            }
            return string.Join("|", values);
        }

        // Copies a (nested) value property by walking both in step; the two sides have the same type.
        private static void CopyValue(SerializedProperty from, SerializedProperty to)
        {
            SerializedProperty fromEnd = from.GetEndProperty();
            bool enter = true;
            do
            {
                switch (from.propertyType)
                {
                    case SerializedPropertyType.Boolean: to.boolValue = from.boolValue; break;
                    case SerializedPropertyType.Float: to.floatValue = from.floatValue; break;
                    case SerializedPropertyType.Integer: to.intValue = from.intValue; break;
                    case SerializedPropertyType.Vector3: to.vector3Value = from.vector3Value; break;
                    case SerializedPropertyType.ObjectReference: to.objectReferenceValue = from.objectReferenceValue; break;
                }
                enter = from.propertyType != SerializedPropertyType.Vector3;
            } while (from.Next(enter) && to.Next(enter) && !SerializedProperty.EqualContents(from, fromEnd));
        }

        // ─── Remapping ──────────────────────────────────────────────────────────────────────────────────────────

        // Points anything in a copied field that referred to the template's own objects (its collider, a child audio
        // source, a bone) at the character's object with the same path and type.
        private static int RemapField(Component to, string field, GameObject template, GameObject character)
        {
            var target = new SerializedObject(to);
            int remapped = 0;
            SerializedProperty copied = target.FindProperty(field);
            if (copied == null) return 0;
            SerializedProperty end = copied.GetEndProperty();
            SerializedProperty it = copied.Copy();
            while (it.Next(true) && !SerializedProperty.EqualContents(it, end))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                Object value = it.objectReferenceValue;
                GameObject owner = value as GameObject ?? (value as Component)?.gameObject;
                if (owner == null || owner.transform.root != template.transform) continue;
                it.objectReferenceValue = Remap(value, owner, template, character);
                remapped++;
            }
            target.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(to);
            return remapped;
        }

        private static Object Remap(Object value, GameObject owner, GameObject template, GameObject character)
        {
            string path = AnimationUtility.CalculateTransformPath(owner.transform, template.transform);
            Transform match = string.IsNullOrEmpty(path) ? character.transform : character.transform.Find(path);
            // A child the character keeps elsewhere: the first descendant with that name.
            if (match == null)
                match = character.GetComponentsInChildren<Transform>(true).FirstOrDefault(value2 => value2.name == owner.name);
            if (match == null) return null;
            return value is GameObject ? match.gameObject : (Object)match.GetComponent(value.GetType());
        }
    }
}
