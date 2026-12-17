// Last Change: 12/7/2026 10:15pm
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;


namespace MalbersAnimations
{
    // ─────────────────────────────────────────────────────────────────────────────
    //  Animator Sub-State Machine Copier
    //  Right-click any Animator Controller property field (e.g. the Animator
    //  component's "Controller" slot) to copy a sub-state machine, then right-click
    //  another controller field to paste it under any layer / sub-state machine.
    //
    //  Unlike Unity's own copy/paste it also brings:
    //  • the parameters the copied content uses (with their default values)
    //  • AnyState transitions that live OUTSIDE the sub-SM but point into it
    //    (they are added to the destination layer's root AnyState)
    //  • Entry transitions of the parent that point into it
    //  • transitions from outside states into it, and from it to outside states,
    //    re-linked to same-named states in the destination layer
    //
    //  • Paste   – adds it as a new sub-SM (name suffixed when taken)
    //  • Replace – swaps an existing sub-SM, removing every transition that
    //              pointed into the old one first
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary> SessionState-backed clipboard holding a reference to one sub-state machine of an Animator Controller. </summary>
    internal static class AnimatorSubSMClipboard
    {
        private const string CK_Path = "MalbersAnim.SubSMClip.CtrlPath";
        private const string CK_Layer = "MalbersAnim.SubSMClip.LayerIdx";
        private const string CK_SM = "MalbersAnim.SubSMClip.SMPath";

        /// <summary> Stores the controller path, layer index and child-index path of the copied sub-state machine. </summary>
        internal static void Copy(AnimatorController ctrl, int layerIndex, string smPath)
        {
            var path = AssetDatabase.GetAssetPath(ctrl);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning("Animator Sub-SM Copier: the controller is not saved as an asset – nothing copied.");
                return;
            }

            SessionState.SetString(CK_Path, path);
            SessionState.SetInt(CK_Layer, layerIndex);
            SessionState.SetString(CK_SM, smPath);

            AnimatorSubSMUtility.TryResolve(ctrl.layers[layerIndex].stateMachine, smPath, out _, out var sm, out _);
            Debug.Log($"Animator Sub-SM Copier: copied Sub-State Machine '{sm?.name}' from '{ctrl.name}' (layer '{ctrl.layers[layerIndex].name}').", ctrl);
        }

        /// <summary> Loads the stored sub-state machine, returning false when the clipboard is empty or stale. </summary>
        internal static bool Resolve(out AnimatorController ctrl, out int layerIndex, out string smPath, out AnimatorStateMachine sm)
        {
            sm = null;
            layerIndex = SessionState.GetInt(CK_Layer, -1);
            smPath = SessionState.GetString(CK_SM, "");
            ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(SessionState.GetString(CK_Path, ""));

            if (ctrl == null || (uint)layerIndex >= (uint)ctrl.layers.Length || string.IsNullOrEmpty(smPath)) return false;
            return AnimatorSubSMUtility.TryResolve(ctrl.layers[layerIndex].stateMachine, smPath, out _, out sm, out _);
        }

        /// <summary> Empties the clipboard. </summary>
        internal static void Clear()
        {
            SessionState.EraseString(CK_Path);
            SessionState.EraseInt(CK_Layer);
            SessionState.EraseString(CK_SM);
        }
    }

    /// <summary> Path helpers for addressing sub-state machines by child index ("2/0" = 3rd child, then its 1st child). </summary>
    internal static class AnimatorSubSMUtility
    {
        /// <summary> Yields every nested sub-state machine with a readable label and its child-index path. </summary>
        internal static IEnumerable<(AnimatorStateMachine sm, string label, string path)> Enumerate(AnimatorStateMachine root, string label = "", string path = "")
        {
            var children = root.stateMachines;
            for (int i = 0; i < children.Length; i++)
            {
                var c = children[i].stateMachine;
                var l = label.Length == 0 ? Safe(c.name) : $"{label}  ▸  {Safe(c.name)}";
                var p = path.Length == 0 ? i.ToString() : $"{path}/{i}";
                yield return (c, l, p);
                foreach (var x in Enumerate(c, l, p)) yield return x;
            }
        }

        /// <summary> Walks a child-index path from the layer root; an empty path resolves to the root itself. </summary>
        internal static bool TryResolve(AnimatorStateMachine root, string path, out AnimatorStateMachine parent, out AnimatorStateMachine sm, out Vector3 position)
        {
            parent = null; sm = root; position = Vector3.zero;
            if (root == null) return false;
            if (string.IsNullOrEmpty(path)) return true;

            foreach (var part in path.Split('/'))
            {
                var children = sm.stateMachines;
                if (!int.TryParse(part, out int i) || (uint)i >= (uint)children.Length) { sm = null; return false; }
                parent = sm;
                position = children[i].position;
                sm = children[i].stateMachine;
            }
            return true;
        }

        /// <summary> Returns the root plus every nested sub-state machine. </summary>
        internal static List<AnimatorStateMachine> All(AnimatorStateMachine root)
        {
            var list = new List<AnimatorStateMachine> { root };
            list.AddRange(Enumerate(root).Select(e => e.sm));
            return list;
        }

        /// <summary> Fills the sets with every state and state machine inside sm (sm included). </summary>
        internal static void CollectSubtree(AnimatorStateMachine sm, HashSet<AnimatorState> states, HashSet<AnimatorStateMachine> sms)
        {
            foreach (var m in All(sm))
            {
                sms.Add(m);
                foreach (var s in m.states) states.Add(s.state);
            }
        }

        /// <summary> Strips '/' so a name never splits a menu item into a sub-menu. </summary>
        internal static string Safe(string name) => string.IsNullOrEmpty(name) ? "(unnamed)" : name.Replace('/', '∕');
    }

    /// <summary> Injects Copy / Paste / Replace Sub-State Machine entries into the context menu of any AnimatorController property field. </summary>
    internal static class AnimatorSubSMContextMenu
    {
        /// <summary> Subscribes to Unity's property context menu callback on editor load. </summary>
        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.contextualPropertyMenu -= OnPropertyContextMenu;
            EditorApplication.contextualPropertyMenu += OnPropertyContextMenu;
        }

        /// <summary> Builds the Sub-State Machine copy / paste entries for the right-clicked controller. </summary>
        private static void OnPropertyContextMenu(GenericMenu menu, SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference) return;
            if (property.objectReferenceValue is not AnimatorController ctrl) return;
            if (ctrl.layers.Length == 0) return;

            menu.AddSeparator("");
            AddCopyItems(menu, ctrl, "Copy Sub-State Machine/");
            AddPasteItems(menu, ctrl, "");
        }

        /// <summary> Adds one Copy entry per nested sub-state machine, grouped by layer. </summary>
        internal static void AddCopyItems(GenericMenu menu, AnimatorController ctrl, string prefix)
        {
            var layers = ctrl.layers;
            bool any = false;

            for (int li = 0; li < layers.Length; li++)
            {
                int layer = li;
                foreach (var (_, label, path) in AnimatorSubSMUtility.Enumerate(layers[li].stateMachine))
                {
                    var p = path;
                    menu.AddItem(new GUIContent($"{prefix}{li} - {AnimatorSubSMUtility.Safe(layers[li].name)}/{label}"), false,
                        () => AnimatorSubSMClipboard.Copy(ctrl, layer, p));
                    any = true;
                }
            }

            if (!any) menu.AddDisabledItem(new GUIContent($"{prefix}(no Sub-State Machines)"));
        }

        /// <summary> Adds the Paste (any layer / sub-SM as parent) and Replace (same-named sub-SM) entries. </summary>
        internal static void AddPasteItems(GenericMenu menu, AnimatorController dest, string prefix)
        {
            if (!AnimatorSubSMClipboard.Resolve(out var src, out int srcLayer, out var srcPath, out var srcSM))
            {
                menu.AddDisabledItem(new GUIContent($"{prefix}Paste Sub-State Machine  ─  clipboard empty"));
                return;
            }

            var clipName = AnimatorSubSMUtility.Safe(srcSM.name);
            var layers = dest.layers;

            for (int li = 0; li < layers.Length; li++)
            {
                int layer = li;
                var layerLabel = $"{li} - {AnimatorSubSMUtility.Safe(layers[li].name)}";

                menu.AddItem(new GUIContent($"{prefix}Paste Sub-State Machine [{clipName}]/{layerLabel}/(Layer Root)"), false,
                    () => AnimatorLayerCopy.PasteSubStateMachine(src, srcLayer, srcPath, dest, layer, "", false));

                foreach (var (sm, label, path) in AnimatorSubSMUtility.Enumerate(layers[li].stateMachine))
                {
                    var p = path;
                    menu.AddItem(new GUIContent($"{prefix}Paste Sub-State Machine [{clipName}]/{layerLabel}/{label}"), false,
                        () => AnimatorLayerCopy.PasteSubStateMachine(src, srcLayer, srcPath, dest, layer, p, false));

                    if (sm.name == srcSM.name)
                        menu.AddItem(new GUIContent($"{prefix}Replace Sub-State Machine [{clipName}]/{layerLabel}/{label}"), false,
                            () => AnimatorLayerCopy.PasteSubStateMachine(src, srcLayer, srcPath, dest, layer, p, true));
                }
            }

            menu.AddItem(new GUIContent($"{prefix}Clear Sub-State Machine Clipboard"), false, AnimatorSubSMClipboard.Clear);
        }

        // ─── Project window (right-click a .controller asset) ──────────────────────
        //  "Copy Animator Sub-State Machine/<layer>/<sub-SM>" and "Paste Animator Sub-State Machine To/<layer>/<parent>"
        //  are per-selection sub-menus built by AnimatorAssetDynamicMenu
        private const string AssetMenu = "Assets/Malbers Animations/";

        /// <summary> Pastes the clipboard sub-SM into the selected controller at the same layer / parent it had in the source. </summary>
        [MenuItem(AssetMenu + "Paste Animator Sub-State Machine", false, 1103)]
        private static void PasteToAsset()
        {
            if (Selection.activeObject is AnimatorController dest
             && AnimatorSubSMClipboard.Resolve(out var src, out int srcLayer, out var srcPath, out _)
             && FindMatchingTarget(src, srcLayer, srcPath, dest, out int layer, out var parentPath, out _))
                AnimatorLayerCopy.PasteSubStateMachine(src, srcLayer, srcPath, dest, layer, parentPath, false);
        }

        /// <summary> Enables Paste Animator Sub-State Machine only when a controller is selected and the clipboard is valid. </summary>
        [MenuItem(AssetMenu + "Paste Animator Sub-State Machine", true)]
        private static bool PasteToAssetValidate()
            => Selection.activeObject is AnimatorController && AnimatorSubSMClipboard.Resolve(out _, out _, out _, out _);

        /// <summary> Replaces the same-named sub-SM found at the matching layer / parent of the selected controller. </summary>
        [MenuItem(AssetMenu + "Replace Animator Sub-State Machine", false, 1104)]
        private static void ReplaceInAsset()
        {
            if (Selection.activeObject is AnimatorController dest
             && AnimatorSubSMClipboard.Resolve(out var src, out int srcLayer, out var srcPath, out _)
             && FindMatchingTarget(src, srcLayer, srcPath, dest, out int layer, out _, out var replacePath)
             && replacePath != null)
                AnimatorLayerCopy.PasteSubStateMachine(src, srcLayer, srcPath, dest, layer, replacePath, true);
        }

        /// <summary> Enables Replace only when the selected controller has a same-named sub-SM at the matching place. </summary>
        [MenuItem(AssetMenu + "Replace Animator Sub-State Machine", true)]
        private static bool ReplaceInAssetValidate()
            => Selection.activeObject is AnimatorController dest
            && AnimatorSubSMClipboard.Resolve(out var src, out int srcLayer, out var srcPath, out _)
            && FindMatchingTarget(src, srcLayer, srcPath, dest, out _, out _, out var replacePath)
            && replacePath != null;

        /// <summary> Mirrors the source location in dest: same layer index (else 0), then the deepest parent path matched by name.
        /// replacePath is the same-named sub-SM under that parent, or null. </summary>
        private static bool FindMatchingTarget(AnimatorController src, int srcLayer, string srcPath, AnimatorController dest,
            out int layer, out string parentPath, out string replacePath)
        {
            layer = (uint)srcLayer < (uint)dest.layers.Length ? srcLayer : 0;
            parentPath = ""; replacePath = null;
            if (dest.layers.Length == 0) return false;

            // Names of the source's ancestors (layer root excluded) and its own name
            var names = new List<string>();
            var sm = src.layers[srcLayer].stateMachine;
            foreach (var part in srcPath.Split('/'))
            {
                sm = sm.stateMachines[int.Parse(part)].stateMachine;
                names.Add(sm.name);
            }
            var ownName = names[^1];
            names.RemoveAt(names.Count - 1);

            // Walk the same names down the destination layer as far as they exist
            var cur = dest.layers[layer].stateMachine;
            foreach (var n in names)
            {
                var children = cur.stateMachines;
                int i = System.Array.FindIndex(children, c => c.stateMachine.name == n);
                if (i < 0) break;
                cur = children[i].stateMachine;
                parentPath = parentPath.Length == 0 ? i.ToString() : $"{parentPath}/{i}";
            }

            int r = System.Array.FindIndex(cur.stateMachines, c => c.stateMachine.name == ownName);
            if (r >= 0) replacePath = parentPath.Length == 0 ? r.ToString() : $"{parentPath}/{r}";
            return true;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    //  Sub-State Machine copy (shares the layer copier's structure / transition core)
    /// <summary> Builds real Project-window sub-menus (Copy Layer / Copy Sub-SM / Paste Sub-SM To) for the selected controller asset. </summary>
    /// <remarks> MenuItem attributes are static, so the items are added through Unity's internal Menu.AddMenuItem and rebuilt on selection change. </remarks>
    internal static class AnimatorAssetDynamicMenu
    {
        private const string Root = "Assets/Malbers Animations/";
        private static readonly string[] Roots =
        {
            Root + "Copy Animator Layer",
            Root + "Copy Animator Sub-State Machine",
            Root + "Paste Animator Sub-State Machine To",
        };

        private static readonly List<string> _added = new();
        private static System.Reflection.MethodInfo _add, _remove, _update;

        /// <summary> Resolves the internal menu API and rebuilds on every selection change. </summary>
        [InitializeOnLoadMethod]
        private static void Hook()
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            _add = typeof(UnityEditor.Menu).GetMethod("AddMenuItem", F);
            _remove = typeof(UnityEditor.Menu).GetMethod("RemoveMenuItem", F);
            _update = typeof(EditorUtility).GetMethod("Internal_UpdateAllMenus", F);
            if (_add == null || _remove == null) return;   // API not available in this Unity version: the Animator field context menu still works

            Selection.selectionChanged -= Rebuild;
            Selection.selectionChanged += Rebuild;
            EditorApplication.delayCall += Rebuild;
        }

        /// <summary> Removes the previous items and adds the ones for the currently selected controller. </summary>
        internal static void Rebuild()
        {
            if (_add == null) return;

            foreach (var n in _added) Remove(n);
            foreach (var n in Roots) Remove(n);
            _added.Clear();

            if (Selection.activeObject is AnimatorController ctrl && ctrl.layers.Length > 0)
            {
                var layers = ctrl.layers;
                for (int i = 0; i < layers.Length; i++)
                {
                    int index = i;
                    Add($"{Roots[0]}/{i} - {Clean(layers[i].name)}", 1100, () => AnimatorLayerClipboard.Copy(ctrl, index));
                }

                AddFromGenericMenu(Roots[1], 1102, m => AnimatorSubSMContextMenu.AddCopyItems(m, ctrl, ""));
                if (AnimatorSubSMClipboard.Resolve(out _, out _, out _, out _))
                    AddFromGenericMenu(Roots[2], 1105, m => AnimatorSubSMContextMenu.AddPasteItems(m, ctrl, ""));
            }

            _update?.Invoke(null, null);
        }

        /// <summary> Mirrors the enabled items of a GenericMenu as menu items under root (keeps one source of truth for labels / actions). </summary>
        private static void AddFromGenericMenu(string root, int priority, System.Action<GenericMenu> fill)
        {
            var menu = new GenericMenu();
            fill(menu);

            var items = typeof(GenericMenu).GetField("m_MenuItems", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(menu) as System.Collections.IList;
            if (items == null) return;

            foreach (var item in items)
            {
                var t = item.GetType();
                var content = t.GetField("content")?.GetValue(item) as GUIContent;
                var func = t.GetField("func")?.GetValue(item) as GenericMenu.MenuFunction;
                bool separator = (bool)(t.GetField("separator")?.GetValue(item) ?? false);
                if (separator || content == null || func == null) continue;

                // Paste To only lists the paste targets – Replace / Clear stay on their own items
                var text = content.text;
                if (root == Roots[2])
                {
                    if (!text.StartsWith("Paste Sub-State Machine")) continue;
                    text = text.Substring(text.IndexOf('/') + 1);
                }

                Add($"{root}/{Clean(text, keepSlashes: true)}", priority, () => func());
            }
        }

        /// <summary> Adds one menu item; the action runs, then the menus are rebuilt (clipboard / structure may have changed). </summary>
        private static void Add(string name, int priority, System.Action action)
        {
            System.Action run = () => { action(); EditorApplication.delayCall += Rebuild; };
            System.Func<bool> valid = () => true;
            _add.Invoke(null, new object[] { name, "", false, priority, run, valid });
            _added.Add(name);
        }

        /// <summary> Removes a menu item or sub-menu, ignoring ones that do not exist. </summary>
        private static void Remove(string name)
        {
            try { _remove.Invoke(null, new object[] { name }); } catch { }
        }

        /// <summary> Strips characters Unity reads as menu hotkeys (and '/', unless the text is already a menu path). </summary>
        private static string Clean(string s, bool keepSlashes = false)
        {
            if (string.IsNullOrEmpty(s)) return "(unnamed)";
            s = s.Replace('%', '٪').Replace('#', '＃').Replace('&', '＆');
            return keepSlashes ? s : s.Replace('/', '∕');
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    internal partial class AnimatorLayerCopy
    {
        private int _tIncoming, _tRemoved;

        /// <summary> Copies a sub-state machine under a destination layer / sub-SM, or replaces the destination sub-SM when replace is true. </summary>
        internal static void PasteSubStateMachine(AnimatorController src, int srcLayer, string srcPath,
            AnimatorController dest, int destLayer, string destPath, bool replace)
        {
            if (src == null || dest == null) return;
            if ((uint)srcLayer >= (uint)src.layers.Length || (uint)destLayer >= (uint)dest.layers.Length) return;

            var srcRoot = src.layers[srcLayer].stateMachine;
            var destRoot = dest.layers[destLayer].stateMachine;

            if (!AnimatorSubSMUtility.TryResolve(srcRoot, srcPath, out var srcParent, out var srcSM, out var srcPos) || srcParent == null)
            {
                Debug.LogWarning("Animator Sub-SM Copier: the copied Sub-State Machine no longer exists.");
                return;
            }
            if (!AnimatorSubSMUtility.TryResolve(destRoot, destPath, out var destPathParent, out var destTarget, out var destPos))
            {
                Debug.LogWarning("Animator Sub-SM Copier: the destination Sub-State Machine no longer exists.");
                return;
            }

            // Never paste into (or replace) the subtree being copied
            var srcStates = new HashSet<AnimatorState>();
            var srcSMs = new HashSet<AnimatorStateMachine>();
            AnimatorSubSMUtility.CollectSubtree(srcSM, srcStates, srcSMs);
            if (srcSMs.Contains(destTarget))
            {
                Debug.LogWarning($"Animator Sub-SM Copier: cannot {(replace ? "replace" : "paste into")} '{destTarget.name}' – it is part of the copied Sub-State Machine '{srcSM.name}'.");
                return;
            }

            if (replace)
            {
                var oldStates = new HashSet<AnimatorState>();
                var oldSMs = new HashSet<AnimatorStateMachine>();
                AnimatorSubSMUtility.CollectSubtree(destTarget, oldStates, oldSMs);
                if (oldSMs.Contains(srcSM))
                {
                    Debug.LogWarning($"Animator Sub-SM Copier: cannot replace '{destTarget.name}' – it contains the copied Sub-State Machine '{srcSM.name}'.");
                    return;
                }
            }

            Undo.RegisterCompleteObjectUndo(dest, replace ? "Replace Sub-State Machine" : "Paste Sub-State Machine");
            new AnimatorLayerCopy().RunSubSM(src, srcRoot, srcParent, srcSM, srcPos, srcStates, srcSMs,
                dest, destRoot, replace ? destPathParent : destTarget, replace ? destTarget : null, replace ? destPos : srcPos);
        }

        /// <summary> Performs the sub-state machine copy once source and destination are resolved and validated. </summary>
        private void RunSubSM(AnimatorController src, AnimatorStateMachine srcRoot, AnimatorStateMachine srcParent,
            AnimatorStateMachine srcSM, Vector3 position, HashSet<AnimatorState> srcStates, HashSet<AnimatorStateMachine> srcSMs,
            AnimatorController dest, AnimatorStateMachine destRoot, AnimatorStateMachine destParent, AnimatorStateMachine replaced, Vector3 destPosition)
        {
            _dest = dest;

            // 1. Gather the transitions that live OUTSIDE the copied subtree but point into it (before anything changes)
            var outerAny = new List<AnimatorStateTransition>();
            var outerState = new List<(AnimatorState from, AnimatorStateTransition t)>();
            int outerSkipped = 0;

            foreach (var sm in AnimatorSubSMUtility.All(srcRoot))
            {
                if (srcSMs.Contains(sm)) continue;

                outerAny.AddRange(sm.anyStateTransitions.Where(t => PointsInto(t, srcStates, srcSMs)));

                foreach (var child in sm.states)
                    foreach (var t in child.state.transitions)
                        if (PointsInto(t, srcStates, srcSMs)) outerState.Add((child.state, t));

                foreach (var child in sm.stateMachines)
                    if (!srcSMs.Contains(child.stateMachine))
                        outerSkipped += sm.GetStateMachineTransitions(child.stateMachine).Count(t => PointsInto(t, srcStates, srcSMs));
            }
            var outerEntry = srcParent.entryTransitions.Where(t => PointsInto(t, srcStates, srcSMs)).ToList();

            // 2. Replace: clear every reference to the old sub-SM, then remove it
            bool isReplace = replaced != null;
            if (isReplace)
            {
                var oldName = replaced.name;                    // the object is destroyed by RemoveStateMachine
                RemoveReferencesTo(destRoot, destParent, replaced);
                destParent.RemoveStateMachine(replaced);
                _log.Add($"   − Removed old Sub-State Machine '{oldName}' ({_tRemoved} transitions pointing into it)");
            }

            // 3. Name lookup of the destination layer – fallback for transitions crossing the subtree border
            _destStatesByName = new Dictionary<string, AnimatorState>();
            _destSMsByName = new Dictionary<string, AnimatorStateMachine>();
            foreach (var sm in AnimatorSubSMUtility.All(destRoot))
            {
                if (sm != destRoot) _destSMsByName.TryAdd(sm.name, sm);
                foreach (var child in sm.states) _destStatesByName.TryAdd(child.state.name, child.state);
            }

            // 4. Structure + internal transitions
            var newName = UniqueChildName(destParent, srcSM.name);
            var dstSM = destParent.AddStateMachine(newName, destPosition);
            CopyStateMachineStructure(srcSM, dstSM);
            CopyTransitionsRecursive(srcSM, dstSM);

            // 5. The copied sub-SM's own outgoing transitions (stored on its parent)
            foreach (var t in srcParent.GetStateMachineTransitions(srcSM))
            {
                var newT = ResolveSMTrans(t, destParent, dstSM);
                if (newT != null)
                {
                    ApplyBaseTrans(t, newT);
                    _tSM++;
                    _log.Add($"   [Sub-SM]    '{srcSM.name}'  →  '{DestLabel(t)}'  {FmtConds(t.conditions)}");
                }
                else _log.Add($"⚠  Sub-SM transition from '{srcSM.name}' to '{DestLabel(t)}' has no match in the destination – skipped.");
            }

            // 6. Incoming transitions from outside the subtree
            foreach (var t in outerAny)
            {
                var newT = ResolveAnyStateTrans(t, destRoot);           // AnyState is layer-wide: keep them on the layer root
                if (newT == null) continue;
                ApplyStateTrans(t, newT);
                _tAny++; _tIncoming++;
                _log.Add($"   [AnyState]  (outer) '{destRoot.name}'  →  '{DestLabel(t)}'  {FmtConds(t.conditions)}");
            }

            foreach (var t in outerEntry)
            {
                var newT = ResolveEntryTrans(t, destParent);
                if (newT == null) continue;
                ApplyBaseTrans(t, newT);
                _tEntry++; _tIncoming++;
                _log.Add($"   [Entry]     (outer) '{destParent.name}'  →  '{DestLabel(t)}'  {FmtConds(t.conditions)}");
            }

            foreach (var (from, t) in outerState)
            {
                if (!_destStatesByName.TryGetValue(from.name, out var dstFrom))
                {
                    _log.Add($"⚠  Incoming transition from '{from.name}' skipped – the destination layer has no state with that name.");
                    continue;
                }
                var newT = ResolveStateTrans(t, dstFrom);
                if (newT == null) continue;
                ApplyStateTrans(t, newT);
                _tState++; _tIncoming++;
                _log.Add($"   [State]     (outer) '{from.name}'  →  '{DestLabel(t)}'  {FmtConds(t.conditions)}");
            }

            if (outerSkipped > 0)
                _log.Add($"⚠  {outerSkipped} transition(s) from other Sub-State Machines into '{srcSM.name}' were not copied.");

            // 7. Parameters used by the copied content
            if (src != dest) CopyUsedParameters(src, dest);

            EditorUtility.SetDirty(dest);
            AssetDatabase.SaveAssets();

            var summary =
                $"Animator Sub-SM Copier: {(isReplace ? "replaced" : "pasted")} '{srcSM.name}' ({src.name})  →  '{newName}' under '{destParent.name}' ({dest.name})\n" +
                $"   States: {_stateMap.Count}   Sub-SMs: {_smMap.Count}   Parameters used: {_usedParams.Count}\n" +
                $"   Transitions — State: {_tState}   AnyState: {_tAny}   Entry: {_tEntry}   Sub-SM: {_tSM}   (from outside: {_tIncoming})";

            Debug.Log(_log.Count > 0 ? $"{summary}\n{string.Join("\n", _log)}" : summary, dest);
        }

        /// <summary> True when a transition's destination is one of the given states / state machines. </summary>
        private static bool PointsInto(AnimatorTransitionBase t, HashSet<AnimatorState> states, HashSet<AnimatorStateMachine> sms)
            => (t.destinationState != null && states.Contains(t.destinationState))
            || (t.destinationStateMachine != null && sms.Contains(t.destinationStateMachine));

        /// <summary> Removes every transition in the layer that points into (or leaves) the sub-SM about to be replaced. </summary>
        private void RemoveReferencesTo(AnimatorStateMachine layerRoot, AnimatorStateMachine parent, AnimatorStateMachine replaced)
        {
            var states = new HashSet<AnimatorState>();
            var sms = new HashSet<AnimatorStateMachine>();
            AnimatorSubSMUtility.CollectSubtree(replaced, states, sms);

            foreach (var sm in AnimatorSubSMUtility.All(layerRoot))
            {
                if (sms.Contains(sm)) continue;

                foreach (var t in sm.anyStateTransitions.Where(t => PointsInto(t, states, sms)).ToArray()) { sm.RemoveAnyStateTransition(t); _tRemoved++; }
                foreach (var t in sm.entryTransitions.Where(t => PointsInto(t, states, sms)).ToArray()) { sm.RemoveEntryTransition(t); _tRemoved++; }

                foreach (var child in sm.states)
                    foreach (var t in child.state.transitions.Where(t => PointsInto(t, states, sms)).ToArray()) { child.state.RemoveTransition(t); _tRemoved++; }

                foreach (var child in sm.stateMachines)
                {
                    var trans = sm.GetStateMachineTransitions(child.stateMachine);
                    var keep = child.stateMachine == replaced ? new AnimatorTransition[0] : trans.Where(t => !PointsInto(t, states, sms)).ToArray();
                    if (keep.Length != trans.Length) sm.SetStateMachineTransitions(child.stateMachine, keep);
                }
            }
        }

        /// <summary> Returns baseName, suffixed with a number when the parent already has a sub-SM with that name. </summary>
        private static string UniqueChildName(AnimatorStateMachine parent, string baseName)
        {
            var used = new HashSet<string>(parent.stateMachines.Select(c => c.stateMachine.name));
            if (!used.Contains(baseName)) return baseName;

            for (int i = 1; ; i++)
            {
                var candidate = $"{baseName} {i}";
                if (!used.Contains(candidate)) return candidate;
            }
        }

        /// <summary> Adds the source parameters the copied content uses and the destination lacks, with their default values. </summary>
        private void CopyUsedParameters(AnimatorController src, AnimatorController dst)
        {
            var dstParams = dst.parameters;
            var srcParams = src.parameters;

            foreach (var p in srcParams)
            {
                if (!_usedParams.Contains(p.name)) continue;

                var ex = dstParams.FirstOrDefault(d => d.name == p.name);
                if (ex != null)
                {
                    if (ex.type != p.type)
                        _log.Add($"⚠  Parameter type mismatch: '{p.name}'  ({ex.type} in dest vs {p.type} in source) – skipped.");
                    continue;
                }

                dst.AddParameter(new AnimatorControllerParameter
                {
                    name = p.name,
                    type = p.type,
                    defaultBool = p.defaultBool,
                    defaultFloat = p.defaultFloat,
                    defaultInt = p.defaultInt,
                });
                _log.Add($"   + Parameter  '{p.name}'  ({p.type})");
            }

            foreach (var name in _usedParams)
                if (!srcParams.Any(p => p.name == name) && !dst.parameters.Any(p => p.name == name))
                    _log.Add($"⚠  Parameter '{name}' is used by the copied content but exists in neither controller.");
        }
    }
}
#endif
