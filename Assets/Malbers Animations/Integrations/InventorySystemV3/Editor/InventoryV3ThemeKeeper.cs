using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Keeps the customer's theme on the production screens template across updates. An update replaces
    /// InventoryV3ProductionUI_v2.prefab, which brings back the default (QuestForge) theme; the theme chosen before is kept in
    /// ProjectSettings/InventoryV3Helper.asset (outside the package) and put back here. A different theme set on the template
    /// by hand is remembered the same way.
    /// </summary>
    internal sealed class InventoryV3ThemeKeeper : AssetPostprocessor
    {
        private static bool queued;

        [InitializeOnLoadMethod]
        private static void OnLoad() => Queue();

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
                if (path == InventoryV3ProductionUIv2Setup.V2Path) { Queue(); return; }
        }

        private static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Check(); };
        }

        /// <summary>Puts the remembered theme back when the template was reset to the default one; otherwise remembers the template's theme.</summary>
        internal static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(InventoryV3ProductionUIv2Setup.V2Path) == null) return;

            InventoryUITheme onTemplate = InventoryV3ThemeAssets.PrefabTheme(InventoryV3ProductionUIv2Setup.V2Path);
            InventoryUITheme defaultTheme = InventoryV3ThemeAssets.QuestForgeTheme;
            InventoryV3HelperSettings settings = InventoryV3HelperSettings.instance;
            InventoryUITheme remembered = settings.ScreensTheme;

            if (onTemplate != null && onTemplate != defaultTheme)
            {
                settings.ScreensTheme = onTemplate; // set by hand or by the Helper: remember it
                return;
            }
            if (remembered == null || remembered == defaultTheme || onTemplate == remembered) return;

            InventoryV3ThemeAssets.ApplyToPrefabAsset(InventoryV3ProductionUIv2Setup.V2Path, remembered);
            Debug.Log($"[Inventory V3] The screens template came back with the default theme (usually after an update), so your theme " +
                      $"{remembered.name} was put back on it. To use the default theme, pick it on the Helper's Screens & Themes page.");
        }
    }
}
