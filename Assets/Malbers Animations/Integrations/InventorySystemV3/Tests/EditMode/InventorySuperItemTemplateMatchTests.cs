using System.Linq;
using MalbersAnimations.Controller;
using MalbersAnimations.InventorySystem.V3.Editor;
using MalbersAnimations.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>
    /// Matching a character to Malbers' Super Item template is opt-in and keeps the user's own setup: a custom controller
    /// with the weapon layers is fine, One-Click Setup only reports, and modes are added, never replaced.
    /// </summary>
    public sealed class InventorySuperItemTemplateMatchTests
    {
        private const string V5Path = "Assets/Malbers Animations/Common/Human Anims/AC Human v5.controller";

        [SetUp]
        public void SetUp()
        {
            StageUtility.GoToMainStage();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            InventoryV3ProjectScanner.Invalidate();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            InventoryV3ProjectScanner.Invalidate();
            Undo.ClearAll();
        }

        /// <summary>The Human Player (Super Item) template in the scene; unpacked and renamed, it stands in for a customer's own character.</summary>
        private static GameObject Character(bool own)
        {
            GameObject template = InventoryV3SuperItemTemplateMatch.Template;
            if (template == null) Assert.Ignore("Animal Controller's Human Player (Super Item) isn't in this project.");
            var character = (GameObject)PrefabUtility.InstantiatePrefab(template);
            if (own)
            {
                PrefabUtility.UnpackPrefabInstance(character, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                character.name = "Harriette";
            }
            return character;
        }

        private static RuntimeAnimatorController V6 => InventoryV3SuperItemTemplateMatch.Template.GetComponent<Animator>().runtimeAnimatorController;

        private static RuntimeAnimatorController V5()
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(V5Path);
            if (controller == null) Assert.Ignore("AC Human v5 isn't in this project.");
            return controller;
        }

        [Test]
        public void TheTemplateItself_Matches()
        {
            GameObject character = Character(false);
            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(character);
            Assert.That(report.SameRig, Is.True);
            Assert.That(report.Reasons, Is.Empty);
            Assert.That(report.Offered, Is.EqualTo(InventoryV3TemplatePart.None));
        }

        [Test]
        public void ACopyOfTheV6Controller_Matches_AndSwitchingIsOnlyOffered()
        {
            GameObject character = Character(true);
            // An override controller stands in for a renamed duplicate or a rider controller built on v6.
            var copy = new AnimatorOverrideController(V6) { name = "AC Harriette v6 Rider 1" };
            character.GetComponent<Animator>().runtimeAnimatorController = copy;

            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(character);
            Assert.That(report.SameRig, Is.False, "An unpacked, renamed character isn't the template's prefab.");
            Assert.That(InventoryV3SuperItemTemplateMatch.Mismatch(character), Is.Null, "A controller with the v6 layers is fine.");
            Assert.That(report.Offered & InventoryV3TemplatePart.Animator, Is.Not.EqualTo(InventoryV3TemplatePart.None), "Switching to AC Human v6 is still offered.");
            Assert.That(report.Recommended & InventoryV3TemplatePart.Animator, Is.EqualTo(InventoryV3TemplatePart.None), "…but never ticked.");
        }

        [Test]
        public void AControllerWithoutTheWeaponLayers_IsReportedByLayer()
        {
            GameObject own = Character(true);
            own.GetComponent<Animator>().runtimeAnimatorController = V5();
            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(own);
            Assert.That(InventoryV3SuperItemTemplateMatch.Mismatch(own), Does.Contain("Mode (Left Arm)").And.Contain("layer"));
            Assert.That(report.Recommended & InventoryV3TemplatePart.Animator, Is.EqualTo(InventoryV3TemplatePart.None),
                "On the user's own character the Animator switch waits for them to tick it.");

            GameObject template = Character(false);
            template.GetComponent<Animator>().runtimeAnimatorController = V5();
            Assert.That(InventoryV3SuperItemTemplateMatch.Check(template).Recommended & InventoryV3TemplatePart.Animator, Is.Not.EqualTo(InventoryV3TemplatePart.None),
                "On the template's own rig it is ticked.");
        }

        [Test]
        public void AnotherRigsHandPlacement_IsNeverFlagged()
        {
            GameObject character = Character(true);
            Transform point = character.GetComponent<SuperItemManager>().EquipPoints.First(value => value?.Point?.Value != null).Point.Value;
            point.localPosition += new Vector3(0.1f, 0.05f, 0f);
            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(character);
            Assert.That(report.Reasons, Is.Empty, "Harriette's hands are her own.");
            Assert.That(report.Offered & InventoryV3TemplatePart.EquipGrip, Is.Not.EqualTo(InventoryV3TemplatePart.None), "The template's grip is offered…");
            Assert.That(report.Recommended & InventoryV3TemplatePart.EquipGrip, Is.EqualTo(InventoryV3TemplatePart.None), "…but never ticked.");
        }

        [Test]
        public void MatchingModes_AddsWhatsMissing_AndKeepsTheRest()
        {
            GameObject character = Character(true);
            MAnimal animal = character.GetComponent<MAnimal>();
            var before = animal.modes.Where(mode => mode?.ID != null).Select(mode => mode.ID).ToList();
            Mode removed = animal.modes.First(mode => mode?.ID != null && mode.Active);
            animal.modes.Remove(removed);

            InventoryV3TemplateMatchReport report = InventoryV3SuperItemTemplateMatch.Check(character);
            Assert.That(report.Recommended & InventoryV3TemplatePart.Modes, Is.Not.EqualTo(InventoryV3TemplatePart.None));
            Mode kept = animal.modes.First(mode => mode?.ID != null);
            InventoryV3SuperItemTemplateMatch.Apply(character, InventoryV3TemplatePart.Modes);

            Assert.That(animal.modes.Where(mode => mode?.ID != null).Select(mode => mode.ID), Is.EquivalentTo(before), "The missing mode is back.");
            Assert.That(animal.modes, Does.Contain(kept), "The character's own modes are the same objects, not replaced.");
            Assert.That(character.GetComponent<Animator>().runtimeAnimatorController, Is.SameAs(V6), "Only the picked part changed.");
        }

        [Test]
        public void OneClickSetup_OnTheUsersCharacter_OnlyReports()
        {
            GameObject character = Character(true);
            Animator animator = character.GetComponent<Animator>();
            animator.runtimeAnimatorController = V5();
            MAnimal animal = character.GetComponent<MAnimal>();
            int modes = animal.modes.Count;
            Transform point = character.GetComponent<SuperItemManager>().EquipPoints.First(value => value?.Point?.Value != null).Point.Value;
            Vector3 position = point.localPosition;

            InventoryV3OneClickResult result = InventoryV3OneClickSetup.Run(character, false);

            Assert.That(animator.runtimeAnimatorController, Is.SameAs(V5()), "The Animator is the user's.");
            Assert.That(animal.modes.Count, Is.EqualTo(modes), "Modes are untouched.");
            Assert.That(point.localPosition, Is.EqualTo(position), "Equip points are untouched.");
            Assert.That(result.Lines.Any(line => line.Label == "Weapons" && line.State == InventoryV3HelperState.Warn && line.Detail.Contains("Nothing was changed")), Is.True,
                string.Join("; ", result.Lines.Select(line => line.Label + ": " + line.Detail)));
        }

        [Test]
        public void IgnoringNeedsASavedScene()
        {
            GameObject character = Character(true);
            Assert.That(InventoryV3SuperItemTemplateMatch.SetIgnored(character, true), Is.False, "An unsaved scene can't remember the character.");
            Assert.That(InventoryV3SuperItemTemplateMatch.IsIgnored(character), Is.False);
        }
    }
}
