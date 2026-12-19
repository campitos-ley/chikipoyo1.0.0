using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Keeps Malbers' own files exactly as they were while it is open. Loading their prefabs marks some as changed (their
    /// components fill in new fields), and the next project save, which Animal Controller's layer tool does by itself, would
    /// then rewrite them. Anything already marked before is put back as it was.
    /// </summary>
    internal sealed class InventoryV3MalbersFilesGuard : IDisposable
    {
        private const string MalbersRoot = "Assets/Malbers Animations/";
        private readonly List<Object> before;

        public InventoryV3MalbersFilesGuard()
        {
            before = Changed();
            foreach (Object asset in before) EditorUtility.ClearDirty(asset);
        }

        public void Dispose()
        {
            foreach (Object asset in Changed()) EditorUtility.ClearDirty(asset);
            foreach (Object asset in before) if (asset != null) EditorUtility.SetDirty(asset);
        }

        private static List<Object> Changed()
        {
            string ours = InventoryV3PackagePaths.Combine(string.Empty).TrimEnd('/') + "/";
            return Resources.FindObjectsOfTypeAll<Object>().Where(value => value != null && EditorUtility.IsPersistent(value) && EditorUtility.IsDirty(value)).Where(value =>
            {
                string path = AssetDatabase.GetAssetPath(value);
                return path.StartsWith(MalbersRoot, StringComparison.Ordinal) && !path.StartsWith(ours, StringComparison.Ordinal);
            }).ToList();
        }
    }

    /// <summary>
    /// The player's riding animator: a copy of the animator they have, in the project's own folder, with Horse AnimSet Pro's
    /// riding layer added by Animal Controller's layer copy tool. The animator it's made from is only read. The copy
    /// remembers what it was made from, so it's reused in other scenes and Health can tell when the original has changed.
    /// </summary>
    public static class InventoryV3RidingAnimator
    {
        // Horse AnimSet Pro's "Mount v2" controller, which holds only the riding layer.
        private const string LayerGuid = "cd625b3f866b30e4786bfc70accb7e8a";
        public const string LayerName = "Mounted";
        private const string SideParameter = "MountSide";
        private const string Mark = "inventory-v3-riding|";

        private static MethodInfo paste;

        // Animal Controller's "Paste Animator Layer". It isn't public, so it's found by name; without it riding can't be added.
        private static MethodInfo Paste => paste ??= AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("MalbersAnimations.AnimatorLayerCopy")).FirstOrDefault(type => type != null)
            ?.GetMethod("PasteAsNewLayer", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(AnimatorController), typeof(int), typeof(AnimatorController) }, null);

        private static AnimatorController Source => AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(LayerGuid));

        public static bool ToolAvailable => Paste != null;

        public static AnimatorController Resolve(RuntimeAnimatorController controller)
        {
            for (int i = 0; i < 8 && controller is AnimatorOverrideController overrides; i++) controller = overrides.runtimeAnimatorController;
            return controller as AnimatorController;
        }

        public static bool HasRidingLayer(RuntimeAnimatorController controller, string layer = LayerName)
        {
            AnimatorController resolved = Resolve(controller);
            return resolved != null && resolved.layers.Any(value => value.name == layer);
        }

        /// <summary>Why riding can't be added to this animator, or null when it can. <paramref name="character"/> is for the wording.</summary>
        public static string Problem(RuntimeAnimatorController controller, string character)
        {
            if (HasRidingLayer(controller)) return null;
            AnimatorController own = Resolve(controller), source = Source;
            if (source == null) return InventoryV3RideableSetup.NotAvailable;
            if (!ToolAvailable) return "Update Animal Controller to set up riding here: this version has no Copy Animator Layer tool.";
            if (own == null) return $"{character} has no Animator Controller riding could be added to.";
            Dictionary<string, AnimatorControllerParameterType> mine = own.parameters.GroupBy(value => value.name).ToDictionary(group => group.Key, group => group.First().type);
            Dictionary<string, AnimatorControllerParameterType> theirs = source.parameters.GroupBy(value => value.name).ToDictionary(group => group.Key, group => group.First().type);
            bool fits = Used(source).All(name => name == SideParameter || !theirs.ContainsKey(name) || mine.TryGetValue(name, out AnimatorControllerParameterType type) && type == theirs[name]);
            return fits ? null : $"{character}'s animator isn't based on Malbers' human animator, so riding can't be added to it.";
        }

        // Every setting the riding layer reads.
        private static HashSet<string> Used(AnimatorController controller)
        {
            var used = new HashSet<string>();
            void Motions(Motion motion)
            {
                if (!(motion is BlendTree tree)) return;
                if (tree.blendType != BlendTreeType.Direct) used.Add(tree.blendParameter);
                if (tree.blendType != BlendTreeType.Simple1D && tree.blendType != BlendTreeType.Direct) used.Add(tree.blendParameterY);
                foreach (ChildMotion child in tree.children)
                {
                    if (tree.blendType == BlendTreeType.Direct) used.Add(child.directBlendParameter);
                    Motions(child.motion);
                }
            }
            void Conditions(IEnumerable<AnimatorTransitionBase> transitions)
            {
                foreach (AnimatorTransitionBase transition in transitions)
                    foreach (AnimatorCondition condition in transition.conditions) used.Add(condition.parameter);
            }
            void Machine(AnimatorStateMachine machine)
            {
                Conditions(machine.anyStateTransitions);
                Conditions(machine.entryTransitions);
                foreach (ChildAnimatorState child in machine.states)
                {
                    AnimatorState state = child.state;
                    Motions(state.motion);
                    Conditions(state.transitions);
                    if (state.speedParameterActive) used.Add(state.speedParameter);
                    if (state.timeParameterActive) used.Add(state.timeParameter);
                    if (state.mirrorParameterActive) used.Add(state.mirrorParameter);
                    if (state.cycleOffsetParameterActive) used.Add(state.cycleOffsetParameter);
                }
                foreach (ChildAnimatorStateMachine child in machine.stateMachines) Machine(child.stateMachine);
            }
            AnimatorControllerLayer layer = controller.layers.FirstOrDefault(value => value.name == LayerName);
            if (layer != null) Machine(layer.stateMachine);
            used.Remove(string.Empty);
            return used;
        }

        // ─── Making it ────────────────────────────────────────────────────────

        private static string Folder => InventoryV3AnimalPrefabs.ContentFolder("Animators");

        /// <summary>
        /// The riding copy of <paramref name="current"/>: one already made from it, or a new one. Null when it can't be made
        /// (see <see cref="Problem"/>). <paramref name="fresh"/> always makes a new one and leaves the old one alone.
        /// </summary>
        public static RuntimeAnimatorController MakeOrFind(RuntimeAnimatorController current, bool fresh = false)
        {
            AnimatorController own = Resolve(current);
            if (own == null || Problem(current, own.name) != null) return null;
            if (HasRidingLayer(current)) return current;
            AnimatorController riding = fresh ? null : Made(own);
            if (riding == null) riding = Copy(own);
            if (riding == null || !(current is AnimatorOverrideController overrides)) return riding;

            // Their clips swapped in by an override controller: the same override, over the riding copy.
            AnimatorOverrideController existing = fresh ? null : MadeOverride(overrides, riding);
            if (existing != null) return existing;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{overrides.name} Riding.overrideController");
            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrides.GetOverrides(clips);
            var copy = new AnimatorOverrideController(riding);
            copy.ApplyOverrides(clips.Where(pair => pair.Value != null).ToList());
            AssetDatabase.CreateAsset(copy, path);
            Remember(path, overrides);
            return copy;
        }

        private static AnimatorController Copy(AnimatorController own)
        {
            AnimatorController source = Source;
            int index = Array.FindIndex(source.layers, layer => layer.name == LayerName);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{own.name} Riding.controller");
            if (index < 0 || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(own), path)) return null;
            var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            Paste.Invoke(null, new object[] { source, index, copy });

            List<AnimatorControllerLayer> layers = copy.layers.ToList();
            AnimatorControllerLayer mounted = layers.LastOrDefault();
            if (mounted == null || mounted.name != LayerName)
            {
                AssetDatabase.DeleteAsset(path);
                return null;
            }
            RestoreScripts(source.layers[index].stateMachine, mounted.stateMachine);
            // Right above the movement layer, so arm poses and attacks still play over it.
            layers.RemoveAt(layers.Count - 1);
            layers.Insert(Mathf.Min(1, layers.Count), mounted);
            copy.layers = layers.ToArray();
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssetIfDirty(copy);
            Remember(path, own);
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        }

        // The tool copies the scripts on states but not those on groups of states (the random riding idle and death).
        private static void RestoreScripts(AnimatorStateMachine from, AnimatorStateMachine to)
        {
            if (to.behaviours.Length == 0)
                foreach (StateMachineBehaviour script in from.behaviours)
                    if (script != null) EditorUtility.CopySerialized(script, to.AddStateMachineBehaviour(script.GetType()));
            foreach (ChildAnimatorStateMachine child in from.stateMachines)
            {
                AnimatorStateMachine match = to.stateMachines.Select(value => value.stateMachine).FirstOrDefault(value => value.name == child.stateMachine.name);
                if (match != null) RestoreScripts(child.stateMachine, match);
            }
        }

        // ─── Where it came from ───────────────────────────────────────────────

        private static void Remember(string path, Object original)
        {
            string source = AssetDatabase.GetAssetPath(original);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer == null) return;
            importer.userData = Mark + AssetDatabase.AssetPathToGUID(source) + "|" + Contents(source);
            importer.SaveAndReimport();
        }

        private static string Contents(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return string.Empty;
            using (MD5 md5 = MD5.Create())
                return BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path))).Replace("-", string.Empty);
        }

        private static bool Origin(Object copy, out string sourcePath, out string contents)
        {
            sourcePath = contents = null;
            AssetImporter importer = copy != null ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(copy)) : null;
            if (importer == null || !(importer.userData ?? string.Empty).StartsWith(Mark, StringComparison.Ordinal)) return false;
            string[] parts = importer.userData.Split('|');
            if (parts.Length < 3) return false;
            sourcePath = AssetDatabase.GUIDToAssetPath(parts[1]);
            contents = parts[2];
            return !string.IsNullOrEmpty(sourcePath);
        }

        private static AnimatorController Made(AnimatorController own) =>
            InFolder("t:AnimatorController").Select(AssetDatabase.LoadAssetAtPath<AnimatorController>)
                .FirstOrDefault(value => value != null && HasRidingLayer(value) && MadeFrom(value, own));

        private static AnimatorOverrideController MadeOverride(AnimatorOverrideController own, AnimatorController riding) =>
            InFolder("t:AnimatorOverrideController").Select(AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>)
                .FirstOrDefault(value => value != null && value.runtimeAnimatorController == riding && MadeFrom(value, own));

        private static bool MadeFrom(Object copy, Object own) => Origin(copy, out string source, out string contents) &&
            source == AssetDatabase.GetAssetPath(own) && contents == Contents(source);

        private static IEnumerable<string> InFolder(string filter) =>
            AssetDatabase.IsValidFolder(Folder) ? AssetDatabase.FindAssets(filter, new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath) : Enumerable.Empty<string>();

        /// <summary>The animator a riding copy was made from, or null when it isn't one of ours.</summary>
        public static RuntimeAnimatorController OriginalOf(RuntimeAnimatorController riding) =>
            Origin(riding, out string path, out _) ? AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path) : null;

        /// <summary>True when the animator a riding copy was made from has changed since (an Animal Controller update).</summary>
        public static bool IsOutdated(RuntimeAnimatorController riding) =>
            Origin(riding, out string path, out string contents) && contents.Length > 0 && contents != Contents(path);
    }
}
