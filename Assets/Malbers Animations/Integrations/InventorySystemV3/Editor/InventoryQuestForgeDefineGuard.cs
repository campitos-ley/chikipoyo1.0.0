using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Keeps the QuestForge integration's symbol (<see cref="InventoryQuestForgeIntegrationMenu.Symbol"/>) honest:
    /// <list type="bullet">
    /// <item>QuestForge removed while the symbol is set: removes it so the project keeps compiling.</item>
    /// <item>QuestForge too old for this Inventory V3: keeps the integration off, so the project compiles, and says to update
    /// both in the Package Manager (a window once per QuestForge version, the Helper for as long as it lasts).</item>
    /// <item>QuestForge installed: turns the integration on for every platform (unless someone turned it off on purpose).</item>
    /// <item>On for some platforms only: adds it to the rest, so a console or mobile build doesn't silently drop Inventory
    /// V3's quest rewards and objectives.</item>
    /// </list>
    /// Runs when scripts reload and after files are imported or deleted. This assembly never references QuestForge, so it
    /// keeps compiling and running when QuestForge is missing.
    /// </summary>
    [InitializeOnLoad]
    public sealed class InventoryQuestForgeDefineGuard : AssetPostprocessor
    {
        static InventoryQuestForgeDefineGuard()
        {
            EditorApplication.delayCall += () => Repair(false);
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool scripts = false;
            foreach (string path in imported) if (path.EndsWith(".cs", System.StringComparison.OrdinalIgnoreCase)) { scripts = true; break; }
            if (!scripts && deleted.Length == 0 && movedFrom.Length == 0) return;
            InventoryQuestForgeIntegrationMenu.CheckAgain();
            Repair(false);
        }

        [MenuItem("Tools/Malbers Animations/Inventory V3/Integrations/Repair QuestForge Symbol")]
        private static void RepairFromMenu() => Repair(true);

        /// <summary>
        /// Removes the symbol when QuestForge is not installed or too old; with a QuestForge that fits, makes sure it's on for
        /// every platform (unless turned off on purpose). Returns true when it changed anything.
        /// </summary>
        public static bool Repair(bool report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return false;
            bool enabled = InventoryQuestForgeIntegrationMenu.IsEnabledAnywhere;
            bool installed = InventoryQuestForgeIntegrationMenu.IsInstalled;
            if (InventoryQuestForgeIntegrationMenu.IsOutdated) return KeepOff(report);
            if (installed && !InventoryQuestForgeIntegrationMenu.IsEnabledEverywhere &&
                (enabled || InventoryV3HelperSettings.instance.QuestForgeAutoEnable))
            {
                string[] missing = InventoryQuestForgeIntegrationMenu.MissingTargets();
                int changed = InventoryQuestForgeIntegrationMenu.EnableEverywhere();
                if (changed > 0)
                    Debug.Log(enabled
                        ? $"[Inventory V3] The QuestForge integration was on for some platforms only; turned it on for the rest ({string.Join(", ", missing)})."
                        : "[Inventory V3] QuestForge found: turned on the QuestForge integration for every platform. Turn it off from Tools > Malbers Animations > Inventory V3 > Integrations if you don't want it.");
                return changed > 0;
            }
            if (enabled && !installed)
            {
                InventoryQuestForgeIntegrationMenu.DisableBecauseMissing();
                Debug.LogWarning("[Inventory V3] QuestForge is no longer in the project, so the QuestForge integration was turned off " +
                                 "to keep the project compiling. Re-enable it from Tools > Malbers Animations > Inventory V3 > Integrations after reinstalling QuestForge.");
                return true;
            }
            if (!installed && InventoryQuestForgeIntegrationMenu.HasOldSymbol)
            {
                // Updated from 3.0 with QuestForge already gone: nothing of ours uses its symbol any more.
                InventoryQuestForgeIntegrationMenu.DisableBecauseMissing();
                return true;
            }
            if (report)
                Debug.Log(installed
                    ? $"[Inventory V3] QuestForge is installed and the integration is {(enabled ? "enabled" : "disabled")}. Nothing to repair."
                    : "[Inventory V3] QuestForge is not installed and the integration is off. Nothing to repair.");
            return false;
        }

        private static bool KeepOff(bool report)
        {
            bool wasOn = InventoryQuestForgeIntegrationMenu.IsEnabledAnywhere || InventoryQuestForgeIntegrationMenu.HasOldSymbol;
            if (wasOn) InventoryQuestForgeIntegrationMenu.DisableBecauseMissing();
            InventoryV3HelperSettings settings = InventoryV3HelperSettings.instance;
            string found = InventoryQuestForgeIntegrationMenu.QuestForgeName;
            bool tell = wasOn || (settings.QuestForgeAutoEnable && settings.QuestForgeUpdateAdvisedFor != found);
            if (tell || report)
                Debug.LogWarning("[Inventory V3] The QuestForge integration is off. " + InventoryQuestForgeIntegrationMenu.UpdateAdvice.Replace("\n\n", " "));
            if (!tell) return wasOn;
            settings.QuestForgeUpdateAdvisedFor = found;
            // Not from inside an import: the window would hold it up.
            EditorApplication.delayCall += InventoryQuestForgeIntegrationMenu.AdviseUpdate;
            return wasOn;
        }
    }
}
