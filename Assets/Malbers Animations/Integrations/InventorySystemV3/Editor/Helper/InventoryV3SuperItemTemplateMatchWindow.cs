using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// The opt-in for matching a character to Malbers' Super Item template: lists each part that differs, ticks the ones
    /// that only add what's missing, and leaves the ones that replace the user's own setup (the Animator, the equip-point
    /// grip) unticked unless the character is made from the template's own prefab. It can also ignore the character.
    /// </summary>
    public sealed class InventoryV3SuperItemTemplateMatchWindow : EditorWindow
    {
        private InventoryV3TemplateMatchReport report;
        private InventoryV3TemplatePart selected;
        private bool changed;
        private Vector2 scroll;

        /// <summary>Shows the choices for <paramref name="character"/> and waits. True when it changed the character or its ignore state.</summary>
        public static bool Open(GameObject character)
        {
            if (character == null) return false;
            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(character);
            if (report.Template == null)
            {
                EditorUtility.DisplayDialog("Match Super Item template", "Animal Controller's Super Item template (Human Player (Super Item)) isn't in this project.", "OK");
                return false;
            }
            if (report.Offered == InventoryV3TemplatePart.None)
            {
                EditorUtility.DisplayDialog("Match Super Item template", $"{character.name} already matches the {report.Template.name} template. Nothing to change.", "OK");
                return false;
            }
            var window = CreateInstance<InventoryV3SuperItemTemplateMatchWindow>();
            window.report = report;
            window.selected = report.Recommended;
            window.titleContent = new GUIContent("Match Super Item Template");
            int lines = 0;
            foreach (InventoryV3TemplatePart _ in report.Parts) lines++;
            var size = new Vector2(520f, Mathf.Min(620f, 210f + lines * 48f));
            Rect main = EditorGUIUtility.GetMainWindowPosition();
            window.position = new Rect(main.center - size / 2f, size);
            window.minSize = new Vector2(420f, 220f);
            window.ShowModalUtility();
            return window.changed;
        }

        private void OnGUI()
        {
            if (report?.Character == null) { Close(); return; }
            GameObject character = report.Character;
            bool ignored = InventoryV3SuperItemTemplateMatch.IsIgnored(character);

            GUILayout.Space(8);
            EditorGUILayout.LabelField($"Match {character.name} to Malbers' Super Item template", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{report.Template.name} is set up so Super Item weapons pose and play their actions as Malbers intended. " +
                                       $"Tick what {character.name} should take from it. Nothing else changes, and Ctrl+Z undoes it.", EditorStyles.wordWrappedLabel);
            GUILayout.Space(4);
            if (report.Matches)
                EditorGUILayout.HelpBox($"{character.name} already works with Super Item weapons. These are optional.", MessageType.Info);
            else
                EditorGUILayout.HelpBox("Why: " + string.Join("; ", report.Reasons) + ".", MessageType.Warning);
            if (ignored) EditorGUILayout.HelpBox($"The Helper doesn't warn about {character.name}: you said it differs on purpose.", MessageType.None);

            GUILayout.Space(4);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (InventoryV3TemplatePart part in report.Parts)
            {
                bool on = (selected & part) != 0;
                bool now = EditorGUILayout.ToggleLeft(report.Lines[part], on, EditorStyles.wordWrappedLabel);
                if (now != on) selected = now ? selected | part : selected & ~part;
                if ((report.Recommended & part) == 0)
                    EditorGUILayout.LabelField("Replaces your own setup.", EditorStyles.miniLabel);
                GUILayout.Space(4);
            }
            EditorGUILayout.EndScrollView();

            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(ignored ? "Warn me again" : "Ignore for this character", GUILayout.Width(170)))
                {
                    if (InventoryV3SuperItemTemplateMatch.SetIgnored(character, !ignored)) { changed = true; Close(); }
                    else EditorUtility.DisplayDialog("Match Super Item template", "Save the scene first, so the Helper can remember this character.", "OK");
                    GUIUtility.ExitGUI();
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Cancel", GUILayout.Width(80))) { Close(); GUIUtility.ExitGUI(); }
                using (new EditorGUI.DisabledScope(selected == InventoryV3TemplatePart.None))
                {
                    if (GUILayout.Button("Match", GUILayout.Width(80)))
                    {
                        Debug.Log("[Inventory V3] " + InventoryV3SuperItemTemplateMatch.Apply(character, selected), character);
                        changed = true;
                        Close();
                        GUIUtility.ExitGUI();
                    }
                }
            }
            GUILayout.Space(8);
        }
    }
}
