using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// The demo's Can Fly content (CAN_FLY_PLAN). Data: the Wind Gem, a consumable that applies Can Fly (each gem adds 30 s
    /// of flight, up to 2 minutes). Scene: the Flight Range, switched off like the other demo traps until you turn it on. It
    /// has an Updraft pad that tops up Can Fly while you stand in it and a Net Trap that leaves you Grounded. Beside it (always
    /// on) is a Sky Chest of Wind Gems. Idempotent: anything already there (switched off or not) is left alone.
    /// </summary>
    public static class InventoryV3DemoFlight
    {
        private static readonly string Root = InventoryV3QuestForgeThemeAssets.Root;
        private static readonly string Data = Root + "/Data";

        public const string WindGemId = "malbers.v3.demo.wind-gem";
        public const string RangeName = "Flight Range";
        public const string SkyChestName = "Sky Chest";

        /// <summary>The Wind Gem and its Use action. Returns how many assets changed.</summary>
        public static int ApplyData()
        {
            InventoryStatusEffectDefinition canFly = InventoryV3StatusEffectLibrary.Get(InventoryStatusEffectPreset.CanFly);
            if (canFly == null) return 0;
            InventoryV3DemoStatusEffects.ImportItemIcons();
            int changed = 0;
            InventoryItemDefinition gem = InventoryV3DemoStatusEffects.EnsureItem("WindGem", WindGemId, "Wind Gem",
                "A gem with a breeze trapped inside. Use it to fly for 30 seconds; more gems add more time (up to 2 minutes). " +
                "The time only runs out while you fly. When it ends in the air, you fall.",
                "WindGem", InventoryItemCategory.Consumable, InventoryItemRarity.Uncommon, true, 0.1f, 50, 15, InventoryEquipmentSlot.None, null, ref changed);
            if (gem == null) return changed;
            if (InventoryV3DemoStatusEffects.EnsureUseEffect("WindGem", "ApplyCanFly", new InventoryStatusEffectApplication(canFly), false)) changed++;

            var catalog = AssetDatabase.LoadAssetAtPath<InventoryItemCatalog>(Data + "/InventoryV3DemoCatalog.asset");
            if (catalog != null && !catalog.Items.Contains(gem))
            {
                catalog.EditorSetItems(catalog.Items.Where(value => value != null).Concat(new[] { gem }).ToList());
                EditorUtility.SetDirty(catalog);
                changed++;
            }
            return changed;
        }

        /// <summary>The Flight Range (off until you turn it on). Returns what it added.</summary>
        public static List<string> ApplyScene()
        {
            var report = new List<string>();
            if (EnsureRange()) report.Add("Flight Range (off; turn it on to try Can Fly)");
            return report;
        }

        private static Vector3 Anchor()
        {
            GameObject bag = GameObject.Find("Practice Dummy Bag 1");
            if (bag != null) return bag.transform.position + new Vector3(0f, 0f, 14f);
            return InventoryV3DemoStatusEffects.CuriositiesChestPosition + new Vector3(4f, 0f, 10f);
        }

        private static bool EnsureRange()
        {
            if (InventoryV3DemoStatusEffects.FindEvenIfOff(RangeName) != null) return false;
            InventoryStatusEffectDefinition canFly = InventoryV3StatusEffectLibrary.Get(InventoryStatusEffectPreset.CanFly);
            InventoryStatusEffectDefinition grounded = InventoryV3StatusEffectLibrary.Get(InventoryStatusEffectPreset.Grounded);
            if (canFly == null || grounded == null) return false;

            var range = new GameObject(RangeName);
            Undo.RegisterCreatedObjectUndo(range, RangeName);
            GameObject group = GameObject.Find("Practice Targets");
            if (group != null) range.transform.SetParent(group.transform, true);
            range.transform.position = Anchor();
            // The updraft gives 3 s of flight a second while you stand in it (Can Fly adds time, up to its 2 minutes).
            Pad(range.transform, "Updraft (Can Fly)", new Vector3(-3f, 0f, 0f), new InventoryStatusEffectApplication(canFly, 1f, 3f), InventoryV3EffectPrefabs.Evasive);
            Pad(range.transform, "Net Trap (Grounded)", new Vector3(3f, 0f, 0f), new InventoryStatusEffectApplication(grounded), InventoryV3EffectPrefabs.Dust);
            EnsureSkyChest(range.transform);
            // Off by default, like the other demo traps: turn it on in the Hierarchy to try Can Fly.
            range.SetActive(false);
            return true;
        }

        private static void Pad(Transform parent, string name, Vector3 offset, InventoryStatusEffectApplication application, InventoryV3EffectPrefabs.Style look)
        {
            var pad = new GameObject(name);
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = offset;
            var box = pad.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.2f, 2.5f, 2.2f);
            box.center = new Vector3(0f, 1.25f, 0f);
            var zone = pad.AddComponent<InventoryStatusEffectZone>();
            zone.Configure(new[] { application }, 1f);
            GameObject prefab = InventoryV3DemoStatusEffects.LoadAura(look);
            if (prefab == null) return;
            var aura = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pad.transform);
            aura.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            aura.transform.localScale = new Vector3(2f, 0.4f, 2f);
        }

        private static void EnsureSkyChest(Transform range)
        {
            InventoryItemDefinition gem = InventoryV3DemoStatusEffects.FindItem(WindGemId);
            if (gem == null) return;
            var options = InventoryV3PeripheralOptions.DefaultForUi(InventoryV3PeripheralKind.StorageChest);
            options.CustomName = SkyChestName;
            options.Placement = InventoryV3PlacementMode.Origin;
            options.StartingItems.Add(new InventorySeedEntry(gem, 5));
            InventoryV3SetupPlan plan = InventoryV3PeripheralSetupPlanner.Build(InventoryV3PeripheralKind.StorageChest, null, options);
            if (plan.HasConflicts || !plan.HasExecutableChanges) return;
            InventoryV3SetupReport result = InventoryV3SetupExecutor.Execute(plan);
            GameObject created = Selection.activeGameObject;
            if (!result.Succeeded || created == null || created == range.gameObject) return;
            // Beside the range, not in it: a chest under a switched-off parent never sets up its container, and the gems
            // are worth having even with the range off.
            created.transform.SetParent(range.parent, true);
            created.transform.position = range.position + new Vector3(0f, 0f, -3f);
        }
    }
}
