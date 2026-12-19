using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    public static class InventoryQuestForgeIntegrationMenu
    {
        /// <summary>
        /// Switches Inventory V3's QuestForge scripts on. Only set once QuestForge is known to be new enough: 3.0 used
        /// <see cref="ProjectSymbol"/>, which an updated project still has on, and the scripts would stop compiling before
        /// anything could check which QuestForge is there.
        /// </summary>
        public const string Symbol = "MALBERS_INVENTORYV3_QUESTFORGE";
        /// <summary>3.0's symbol, kept in step for a project's own scripts that use it. Nothing in Inventory V3 does.</summary>
        public const string ProjectSymbol = "MALBERS_QUESTFORGE";

        /// <summary>The oldest QuestForge this Inventory V3 works with.</summary>
        public const string MinimumQuestForge = "2.1";

        /// <summary>
        /// What Inventory V3 uses that older QuestForge versions don't have: the script, and the declaration to find in it.
        /// Looked for instead of a version number, because the scripts need these to compile.
        /// </summary>
        public static readonly (string script, string pattern)[] Needs =
        {
            ("IQuestCompletionCost", @"\binterface\s+IQuestCompletionCost\b"),
            ("QuestManager", @"\bpublic\s+bool\s+CanStartQuest\s*\("),
            ("ReputationNotificationManager", @"\bstatic\s+bool\s+IsShowingReputation\b"),
        };

        // Each answer is a few project searches and the Helper asks many times, so they are kept for a moment.
        private static double checkedAt = -1;
        private static bool installed, compatible;
        private static string version;

        /// <summary>Forgets what was found, after scripts were imported or removed.</summary>
        public static void CheckAgain() => checkedAt = -1;

        private static void Check()
        {
            double now = EditorApplication.timeSinceStartup;
            if (checkedAt >= 0 && now - checkedAt < 2.0) return;
            installed = AssetDatabase.FindAssets("QuestRewardBase t:MonoScript").Length > 0;
            compatible = installed && IsNewEnough(ReadQuestForgeScript);
            version = installed ? VersionIn(ReadQuestForgeScript("QuestForgeVersion")) : string.Empty;
            checkedAt = now;
        }

        public static bool IsInstalled { get { Check(); return installed; } }

        /// <summary>QuestForge is here, but older than this Inventory V3 works with, so the integration stays off.</summary>
        public static bool IsOutdated { get { Check(); return installed && !compatible; } }

        /// <summary>The QuestForge in the project, for messages: "QuestForge 2.1", or "an older QuestForge" when it doesn't say.</summary>
        public static string QuestForgeName { get { Check(); return string.IsNullOrEmpty(version) ? "an older QuestForge" : "QuestForge " + version; } }

        /// <summary>Whether QuestForge has everything in <see cref="Needs"/>. <paramref name="read"/> gives a script's text, or null.</summary>
        public static bool IsNewEnough(Func<string, string> read) =>
            Needs.All(need => { string text = read(need.script); return text != null && Regex.IsMatch(text, need.pattern); });

        /// <summary>The release number in QuestForge's version script, or empty.</summary>
        public static string VersionIn(string text) =>
            text == null ? string.Empty : Regex.Match(text, "\\bNumber\\s*=\\s*\"([^\"]+)\"").Groups[1].Value;

        // By file name and namespace, since another asset may have a QuestManager too.
        private static string ReadQuestForgeScript(string script)
        {
            foreach (string guid in AssetDatabase.FindAssets(script + " t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path) != script + ".cs") continue;
                try
                {
                    string text = File.ReadAllText(path);
                    if (text.Contains("namespace MalbersAnimations.QuestForge")) return text;
                }
                catch (IOException) { }
            }
            return null;
        }

        /// <summary>What to do about a QuestForge that is too old.</summary>
        public static string UpdateAdvice =>
            $"This project has {QuestForgeName}. This version of Inventory V3 works with QuestForge {MinimumQuestForge} or newer.\n\n" +
            "Please update both QuestForge and Inventory V3 to their latest versions in the Package Manager (My Assets). " +
            "The integration then turns itself on.\n\n" +
            "Until then it stays off. Everything else in Inventory V3 and QuestForge keeps working, and quest settings already in your scenes are kept.";

        /// <summary>Says QuestForge needs updating and offers the Package Manager.</summary>
        public static void AdviseUpdate()
        {
            if (Application.isBatchMode) return;
            if (EditorUtility.DisplayDialog("Update QuestForge and Inventory V3", UpdateAdvice, "Open Package Manager", "Later")) OpenPackageManager();
        }

        public static void OpenPackageManager() => UnityEditor.PackageManager.UI.Window.Open(string.Empty);

        /// <summary>On for the selected platform (what the editor compiles right now).</summary>
        public static bool IsEnabled
        {
            get
            {
                NamedBuildTarget target = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
                return PlayerSettings.GetScriptingDefineSymbols(target)
                    .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Contains(Symbol);
            }
        }

        /// <summary>3.0's symbol is still on for some platform.</summary>
        public static bool HasOldSymbol => Targets().Any(t => t.HasOldSymbol);

        /// <summary>On for at least one platform.</summary>
        public static bool IsEnabledAnywhere => Targets().Any(t => t.HasSymbol);

        /// <summary>On for every platform. A build for a platform without it drops Inventory V3's quest rewards and objectives.</summary>
        public static bool IsEnabledEverywhere => Targets().All(t => t.HasSymbol);

        /// <summary>The platforms the integration is off for (empty when it's on everywhere or nowhere).</summary>
        public static string[] MissingTargets()
        {
            var all = Targets().ToList();
            return all.Any(t => t.HasSymbol) ? all.Where(t => !t.HasSymbol).Select(t => t.Name).ToArray() : new string[0];
        }

        private struct TargetState
        {
            public string Name;
            public bool HasSymbol;
            public bool HasOldSymbol;
        }

        private static System.Collections.Generic.IEnumerable<TargetState> Targets()
        {
            foreach (BuildTargetGroup group in Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (group == BuildTargetGroup.Unknown || IsObsolete(group)) continue;
                NamedBuildTarget target;
                try { target = NamedBuildTarget.FromBuildTargetGroup(group); }
                catch { continue; }
                string current;
                try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
                catch { continue; }
                yield return new TargetState
                {
                    Name = group.ToString(),
                    HasSymbol = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Contains(Symbol),
                    HasOldSymbol = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Contains(ProjectSymbol)
                };
            }
        }

        /// <summary>Turns the integration on for every platform (no dialog). Used by the automatic repair.</summary>
        public static int EnableEverywhere() => SetForAllTargets(true);

        [MenuItem("Tools/Malbers Animations/Inventory V3/Integrations/Enable QuestForge")]
        public static void Enable()
        {
            if (!IsInstalled)
            {
                Debug.LogError("[Inventory V3] QuestForge was not found; the integration symbol was not enabled.");
                return;
            }
            if (IsOutdated)
            {
                InventoryV3HelperSettings.instance.QuestForgeAutoEnable = true; // wanted, so it comes on after the update
                Debug.LogWarning("[Inventory V3] The QuestForge integration was not turned on. " + UpdateAdvice.Replace("\n\n", " "));
                AdviseUpdate();
                return;
            }
            InventoryV3HelperSettings.instance.QuestForgeAutoEnable = true;
            int changedTargets = SetForAllTargets(true);
            Debug.Log($"[Inventory V3] QuestForge integration enabled across build targets ({changedTargets} target group(s) changed).");
        }

        [MenuItem("Tools/Malbers Animations/Inventory V3/Integrations/Disable QuestForge")]
        public static void Disable()
        {
            // Turned off on purpose: don't switch it back on by itself. (The repair after QuestForge is removed doesn't
            // count; it calls DisableBecauseMissing.)
            InventoryV3HelperSettings.instance.QuestForgeAutoEnable = false;
            DisableBecauseMissing();
        }

        /// <summary>Turns the integration off without remembering it as the user's choice (QuestForge was removed).</summary>
        public static void DisableBecauseMissing()
        {
            int changedTargets = SetForAllTargets(false);
            Debug.Log($"[Inventory V3] QuestForge integration disabled across build targets ({changedTargets} target group(s) changed).");
        }

        public static bool ConfirmAndEnable()
        {
            if (!IsInstalled)
            {
                EditorUtility.DisplayDialog("QuestForge not detected",
                    "Install or restore QuestForge before turning this on. Inventory V3 remains fully compilable with the optional integration disabled.", "OK");
                return false;
            }
            if (IsOutdated)
            {
                Enable(); // explains, and turns nothing on
                return false;
            }
            if (IsEnabledEverywhere) return true;
            if (!EditorUtility.DisplayDialog("Enable Inventory V3 + QuestForge?",
                    $"Found {QuestForgeName}, which works with this Inventory V3. Keep both on their latest versions in the Package Manager.\n\n" +
                    $"This adds {Symbol} to every valid installed build target and triggers a Unity script recompile.", "Enable and Recompile", "Cancel")) return false;
            Enable();
            return true;
        }

        public static bool ConfirmAndDisable()
        {
            if (!IsEnabledAnywhere) return true;
            if (!EditorUtility.DisplayDialog("Disable Inventory V3 + QuestForge?",
                    $"This removes {Symbol} from every valid installed build target and triggers a Unity script recompile. Inventory V3's dependency-free fallbacks remain available, and it won't turn the integration back on by itself.", "Disable and Recompile", "Cancel")) return false;
            Disable();
            return true;
        }

        private static int SetForAllTargets(bool enabled)
        {
            int changedTargets = 0;
            foreach (BuildTargetGroup group in Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (group == BuildTargetGroup.Unknown || IsObsolete(group)) continue;

                NamedBuildTarget target;
                try { target = NamedBuildTarget.FromBuildTargetGroup(group); }
                catch { continue; }

                string current;
                try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
                catch { continue; }

                string[] values = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                string[] wanted = values.Where(value => value != Symbol && value != ProjectSymbol).ToArray();
                if (enabled) wanted = values.Union(new[] { ProjectSymbol, Symbol }).ToArray();
                if (wanted.Length == values.Length) continue;

                string updated = string.Join(";", wanted);
                try
                {
                    PlayerSettings.SetScriptingDefineSymbols(target, updated);
                    changedTargets++;
                }
                catch
                {
                    // Platform support for this target group is not installed.
                }
            }

            return changedTargets;
        }

        // A group is obsolete only when every name it has is: iOS shares its value with the obsolete alias "iPhone", and
        // group.ToString() returns "iPhone", so checking that one name would skip iOS.
        private static bool IsObsolete(BuildTargetGroup group)
        {
            foreach (var field in typeof(BuildTargetGroup).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (!Equals(field.GetValue(null), group)) continue;
                if (!field.IsDefined(typeof(ObsoleteAttribute), false)) return false;
            }
            return true;
        }
    }
}
