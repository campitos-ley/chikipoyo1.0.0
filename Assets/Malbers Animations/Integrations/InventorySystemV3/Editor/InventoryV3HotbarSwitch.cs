using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// Switches the hotbar on or off in the editor (the Helper's Screens &amp; Themes page): the loadout's Hotbar setting and
    /// the hotbar's own object on the HUD, as one undoable step. Turning it on rebuilds the screens when the hotbar was
    /// deleted. The saved hotbar is never touched.
    /// </summary>
    public static class InventoryV3HotbarSwitch
    {
        /// <summary>Turns the hotbar on or off. Returns what happened, in words.</summary>
        public static string Set(InventoryLoadoutController loadout, bool on)
        {
            if (loadout == null) return "No inventory in this scene.";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            var serialized = new SerializedObject(loadout);
            serialized.Update();
            serialized.FindProperty("hotbarEnabled").boolValue = on;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(loadout);

            Transform root = loadout.HotbarRoot();
            if (root != null && root != loadout.transform && root.gameObject.activeSelf != on)
            {
                Undo.RecordObject(root.gameObject, on ? "Turn the hotbar on" : "Turn the hotbar off");
                root.gameObject.SetActive(on);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root.gameObject);
            }

            string result = on
                ? "The hotbar is on: it shows on the HUD, keys 1 to 0 and the D-pad use it, and Add to hotbar is back."
                : "The hotbar is off: it's hidden, its keys are free for your game, and Add to hotbar is hidden. Equipping and using items from the bag still work, and the saved hotbar is kept.";
            if (on && (serialized.FindProperty("hotbarViews")?.arraySize ?? 0) == 0)
            {
                InventoryV3SetupReport report = InventoryV3ProductionUISetupPlanner.Execute(loadout.gameObject);
                result += report.Succeeded ? " Its slots were missing, so the inventory screens were rebuilt." : " Its slots are missing: repair the inventory screens.";
            }

            Undo.SetCurrentGroupName(on ? "Turn the hotbar on" : "Turn the hotbar off");
            Undo.CollapseUndoOperations(group);
            if (loadout.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(loadout.gameObject.scene);
            return result;
        }
    }
}
