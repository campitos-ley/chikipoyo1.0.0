using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MalbersAnimations.InventorySystem.V3.Editor
{
    /// <summary>
    /// The demo's animal gear (MOUNT_SADDLEBAGS_PLAN, MS-D12): eight items the Weapon Smith sells, and Bramble, a wolf
    /// from Animal Controller that carries things, in the demo scene. Simple shapes stand in for gear meshes.
    /// Safe to run again: it only adds what is missing.
    /// </summary>
    public static class InventoryV3DemoAnimalGear
    {
        private static readonly string Root = InventoryV3PackagePaths.Root;
        private static readonly string Data = Root + "/Data";
        public static readonly string ItemFolder = Data + "/Items/Animal Gear";
        public static readonly string ActionFolder = Data + "/ItemActions";
        public static readonly string PrefabFolder = Root + "/Prefabs/Equipment/Animal Gear";
        public static readonly string IconFolder = Root + "/Art/Icons";
        public const string WolfPrefabPath = "Assets/Malbers Animations/Animal Controller/Wolf Lite/Wolf  (Pet).prefab";
        public const string AnimalName = "Bramble";
        public const string IdPrefix = "malbers.v3.demo.animal.";

        private sealed class Spec
        {
            public string File, Id, Name, Description, Slot, Icon, Visual;
            public InventoryItemRarity Rarity;
            public float Weight;
            public int Buy, Sell;
            public InventoryStatBlock Stats;
            public int PackSlots;
            public float PackWeight;
            public string[] AlsoCovers;
        }

        private static readonly Spec[] Specs =
        {
            new Spec { File = "WornSaddle", Id = "worn-saddle", Name = "Worn Saddle", Description = "A plain leather saddle. It does the job.",
                Slot = "mount-saddle", Icon = "Saddle", Visual = "Saddle", Rarity = InventoryItemRarity.Common, Weight = 7f, Buy = 40, Sell = 12,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Stamina", 10f) }) },
            new Spec { File = "RidersSaddle", Id = "riders-saddle", Name = "Rider's Saddle", Description = "Padded and well fitted. The animal tires more slowly.",
                Slot = "mount-saddle", Icon = "Saddle", Visual = "Saddle", Rarity = InventoryItemRarity.Rare, Weight = 9f, Buy = 160, Sell = 50,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Stamina", 25f) }) },
            new Spec { File = "QuiltedBarding", Id = "quilted-barding", Name = "Quilted Barding", Description = "Padded cloth over the body. Cheap protection.",
                Slot = "mount-body", Icon = "Barding", Visual = "Barding", Rarity = InventoryItemRarity.Uncommon, Weight = 12f, Buy = 90, Sell = 28,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Health", 25f) }) },
            new Spec { File = "IronBarding", Id = "iron-barding", Name = "Iron Barding", Description = "Riveted plates over padding. Heavy, and very hard to cut through.",
                Slot = "mount-body", Icon = "Barding", Visual = "IronBarding", Rarity = InventoryItemRarity.Rare, Weight = 20f, Buy = 260, Sell = 80,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Health", 50f) }) },
            new Spec { File = "IronChanfron", Id = "iron-chanfron", Name = "Iron Chanfron", Description = "An iron face plate. Turns a blade aimed at the head.",
                Slot = "mount-head", Icon = "Chanfron", Visual = "Chanfron", Rarity = InventoryItemRarity.Uncommon, Weight = 4f, Buy = 70, Sell = 22,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Health", 15f) }) },
            new Spec { File = "IronHorseshoes", Id = "iron-horseshoes", Name = "Iron Horseshoes", Description = "One set for all four feet. Long days on the road wear them down.",
                Slot = "mount-hoof-front-left", Icon = "Horseshoe", Rarity = InventoryItemRarity.Common, Weight = 2f, Buy = 35, Sell = 10,
                Stats = new InventoryStatBlock(new[] { new InventoryStatBonus("Stamina", 15f) }),
                AlsoCovers = new[] { "mount-hoof-front-right", "mount-hoof-back-left", "mount-hoof-back-right" } },
            new Spec { File = "SmallPack", Id = "small-pack", Name = "Small Pack", Description = "Two saddlebags. Room for a little more.",
                Slot = "mount-pack", Icon = "Pack", Visual = "SmallPack", Rarity = InventoryItemRarity.Common, Weight = 2f, Buy = 45, Sell = 14,
                Stats = new InventoryStatBlock(), PackSlots = 8, PackWeight = 20f },
            new Spec { File = "LargePack", Id = "large-pack", Name = "Large Pack", Description = "Big panniers and a roll on top. Room for a lot more.",
                Slot = "mount-pack", Icon = "Pack", Visual = "LargePack", Rarity = InventoryItemRarity.Uncommon, Weight = 3f, Buy = 120, Sell = 36,
                Stats = new InventoryStatBlock(), PackSlots = 16, PackWeight = 40f },
        };

        [MenuItem("Tools/Malbers Animations/Inventory V3/Demo/Apply Demo Animal Gear")]
        private static void FromMenu()
        {
            Debug.Log("[Inventory V3] " + ApplyData());
            Debug.Log("[Inventory V3] " + ApplyScene());
        }

        public static InventoryItemDefinition Item(string file) => AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>($"{ItemFolder}/{file}.asset");

        /// <summary>The items, icons, pack actions, stand-in meshes, catalog entries and shop stock.</summary>
        public static string ApplyData()
        {
            var report = new List<string>();
            InventoryV3CarrierSetup.EnsureProfiles();
            EnsureFolder(ItemFolder);
            EnsureFolder(PrefabFolder);
            var items = new List<InventoryItemDefinition>();
            foreach (Spec spec in Specs)
            {
                InventoryItemDefinition item = EnsureItem(spec, report);
                if (item != null) items.Add(item);
            }
            AddToCatalog(items, report);
            foreach (InventoryItemDefinition item in items) AddToSmith(item, Specs.First(spec => IdPrefix + spec.Id == item.ItemId).Buy, report);
            AssetDatabase.SaveAssets();
            return "Demo animal gear: " + (report.Count > 0 ? string.Join(", ", report) : "already up to date") + ".";
        }

        /// <summary>Bramble in the open demo scene: the Animal Controller wolf, made a carrier, wearing a saddle and a small pack.</summary>
        public static string ApplyScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.path.Contains("InventoryV3Demo")) return "Open the Inventory V3 demo scene first.";
            GameObject existing = scene.GetRootGameObjects().FirstOrDefault(go => go.name == AnimalName);
            if (existing != null && existing.GetComponent<InventoryCarrier>() != null) return AnimalName + " is already in the scene.";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPrefabPath);
            if (prefab == null) return "Animal Controller's Wolf (Pet) prefab wasn't found.";

            GameObject animal = existing;
            if (animal == null)
            {
                animal = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(animal, "Add " + AnimalName);
                animal.name = AnimalName;
                animal.transform.position = new Vector3(-3f, 0f, 4.5f);
                animal.transform.rotation = Quaternion.LookRotation(new Vector3(3f, 0f, -4.5f).normalized, Vector3.up);
            }
            List<InventoryV3CarrierSetupLine> lines = InventoryV3CarrierSetup.Make(animal, InventoryV3CarrierPreset.RidingHorse, AnimalName);
            InventoryCarrier carrier = animal.GetComponent<InventoryCarrier>();
            if (carrier == null) return "Couldn't make " + AnimalName + " a carrier: " + string.Join(" · ", lines.Select(line => line.Text));

            // Something in the bags, a saddle and a small pack on.
            var seeds = new List<InventorySeedEntry>();
            foreach (string file in new[] { "IronOre", "WoodLog", "RedApple" })
            {
                InventoryItemDefinition seed = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>($"{Data}/Items/{file}.asset");
                if (seed != null) seeds.Add(new InventorySeedEntry(seed, seed.Stackable ? 6 : 1));
            }
            var worn = new List<InventoryItemDefinition> { Item("WornSaddle"), Item("SmallPack") }.Where(item => item != null).ToList();
            Undo.RecordObject(carrier, "Bramble's starting gear");
            carrier.EditorConfigure(carrier.CarrierId, AnimalName, InventoryCarrierKind.RidingHorse, 16, 90f, carrier.GearProfile, carrier.Catalog,
                carrier.Coordinator, seeds, worn);
            EditorUtility.SetDirty(carrier);
            EditorSceneManager.MarkSceneDirty(scene);
            return AnimalName + " is in the demo scene: " + string.Join(" · ", lines.Where(line => line.Ok).Select(line => line.Text));
        }

        // ─── Items ──────────────────────────────────────────────────────────────────────────────────────────────

        private static InventoryItemDefinition EnsureItem(Spec spec, List<string> report)
        {
            string path = $"{ItemFolder}/{spec.File}.asset";
            var item = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(path);
            if (item != null) return item;
            InventoryEquipmentSlotDefinition slot = InventoryV3CarrierSetup.SlotAsset(spec.Slot);
            if (slot == null) return null;
            Sprite icon = EnsureIcon("Animal" + spec.Icon, Glyph(spec.Icon), report);
            GameObject prefab = spec.Visual != null ? EnsureVisual(spec.Visual, report) : null;
            item = ScriptableObject.CreateInstance<InventoryItemDefinition>();
            item.EditorSetData(IdPrefix + spec.Id, spec.Name, spec.Description, icon, InventoryItemCategory.Armour, spec.Rarity,
                false, 1, spec.Weight, false, true, string.Empty, InventoryEquipmentSlot.None, true, true, spec.Buy, spec.Sell, 0, false,
                null, prefab, null, slot, null, "ANIMAL GEAR");
            item.EditorSetWorkbenchRules(0, 0, false, 0, false, true, spec.Stats);
            if (spec.AlsoCovers != null) item.EditorSetAlsoCovers(spec.AlsoCovers.Select(InventoryV3CarrierSetup.SlotAsset).Where(value => value != null));
            if (spec.PackSlots > 0)
            {
                string actionPath = $"{ActionFolder}/Animal {spec.Name}.asset";
                var pack = AssetDatabase.LoadAssetAtPath<InventoryCarrierPackAction>(actionPath);
                if (pack == null)
                {
                    pack = ScriptableObject.CreateInstance<InventoryCarrierPackAction>();
                    pack.EditorSetData(spec.PackSlots, spec.PackWeight);
                    AssetDatabase.CreateAsset(pack, actionPath);
                }
                item.EditorSetActions(null, new InventoryItemAction[] { pack }, null, null, null);
            }
            AssetDatabase.CreateAsset(item, path);
            report.Add(spec.Name);
            return item;
        }

        private static void AddToCatalog(List<InventoryItemDefinition> added, List<string> report)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<InventoryItemCatalog>(Data + "/InventoryV3DemoCatalog.asset");
            if (catalog == null) return;
            var items = catalog.Items.Where(value => value != null).ToList();
            int before = items.Count;
            foreach (InventoryItemDefinition item in added) if (!items.Contains(item)) items.Add(item);
            if (items.Count == before) return;
            catalog.EditorSetItems(items);
            EditorUtility.SetDirty(catalog);
            report.Add("listed in the demo catalog");
        }

        private static void AddToSmith(InventoryItemDefinition item, int price, List<string> report)
        {
            var smith = AssetDatabase.LoadAssetAtPath<InventoryVendorDefinition>(Data + "/Vendors/WeaponSmith.asset");
            var gold = AssetDatabase.LoadAssetAtPath<InventoryCurrencyDefinition>(Data + "/Currencies/Gold.asset");
            if (smith == null || item == null || gold == null || smith.Stock.Any(entry => entry != null && entry.Item == item)) return;
            var stock = smith.Stock.Where(entry => entry != null).ToList();
            stock.Add(new InventoryVendorEntryDefinition(item, 2, InventoryCurrencyRequirementMode.Any, new[] { new InventoryCurrencyPrice(gold, price) }));
            smith.EditorSetData(smith.VendorId, smith.DisplayName, stock);
            EditorUtility.SetDirty(smith);
            report.Add($"the Weapon Smith sells {item.DisplayName}");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ─── Stand-in meshes (Animal Controller's quadruped bones point backwards and down) ──────────────────────

        // Turns a child so it sits upright on a spine bone whose right axis points back and up axis points down.
        private static readonly Quaternion OnSpine = Quaternion.LookRotation(new Vector3(-1f, 0f, 0f), new Vector3(0f, -1f, 0f));
        private static readonly Quaternion OnHead = Quaternion.LookRotation(new Vector3(0f, 1f, 0f), new Vector3(-1f, 0f, 0f));

        private static GameObject EnsureVisual(string name, List<string> report)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var leather = AssetDatabase.LoadAssetAtPath<Material>(Data + "/Materials/LootLeather.mat");
            var iron = AssetDatabase.LoadAssetAtPath<Material>(Data + "/Materials/PickupSteel.mat");
            var brass = AssetDatabase.LoadAssetAtPath<Material>(Data + "/Materials/ChestBrass.mat");
            var root = new GameObject(name);
            var body = new GameObject("Shape");
            body.transform.SetParent(root.transform, false);
            switch (name)
            {
                case "Saddle":
                    body.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.13f, 0f), OnSpine);
                    Part(body, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.05f, 0.36f), leather);
                    Part(body, PrimitiveType.Cube, new Vector3(0f, 0.04f, -0.15f), new Vector3(0.24f, 0.07f, 0.05f), leather);
                    Part(body, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0.16f), new Vector3(0.05f, 0.05f, 0.05f), brass);
                    Part(body, PrimitiveType.Cube, new Vector3(0.18f, -0.14f, 0f), new Vector3(0.02f, 0.26f, 0.05f), leather);
                    Part(body, PrimitiveType.Cube, new Vector3(-0.18f, -0.14f, 0f), new Vector3(0.02f, 0.26f, 0.05f), leather);
                    break;
                case "Barding":
                case "IronBarding":
                    body.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.02f, 0f), OnSpine);
                    Part(body, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.38f, 0.22f, 0.38f), name == "IronBarding" ? iron : leather,
                        Quaternion.Euler(90f, 0f, 0f));
                    break;
                case "Chanfron":
                    body.transform.SetLocalPositionAndRotation(new Vector3(-0.06f, 0.1f, 0f), OnHead);
                    Part(body, PrimitiveType.Cube, Vector3.zero, new Vector3(0.13f, 0.02f, 0.24f), iron, Quaternion.Euler(-20f, 0f, 0f));
                    break;
                case "SmallPack":
                case "LargePack":
                    bool large = name == "LargePack";
                    body.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.06f, 0f), OnSpine);
                    float size = large ? 0.2f : 0.14f;
                    Part(body, PrimitiveType.Cube, new Vector3(0.17f, -0.06f, 0f), new Vector3(0.08f, size, size * 1.2f), leather);
                    Part(body, PrimitiveType.Cube, new Vector3(-0.17f, -0.06f, 0f), new Vector3(0.08f, size, size * 1.2f), leather);
                    if (large) Part(body, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.1f, 0.18f, 0.1f), leather, Quaternion.Euler(0f, 0f, 90f));
                    break;
            }
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            report.Add(name + " mesh");
            return saved;
        }

        private static void Part(GameObject parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent.transform, false);
            part.transform.SetLocalPositionAndRotation(position, rotation ?? Quaternion.identity);
            part.transform.localScale = scale;
            if (material != null) part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // ─── Icons (white glyphs, like the shipped ones) ────────────────────────────────────────────────────────

        private const int IconSize = 256;

        private static Func<float, float, bool> Glyph(string name)
        {
            switch (name)
            {
                case "Saddle": return SaddleGlyph;
                case "Barding": return BardingGlyph;
                case "Chanfron": return ChanfronGlyph;
                case "Horseshoe": return HorseshoeGlyph;
                default: return PackGlyph;
            }
        }

        private static Sprite EnsureIcon(string file, Func<float, float, bool> glyph, List<string> report)
        {
            string path = $"{IconFolder}/{file}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[IconSize * IconSize];
            const int samples = 4;
            for (int y = 0; y < IconSize; y++)
            for (int x = 0; x < IconSize; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                    if (glyph((x + (sx + 0.5f) / samples) / IconSize, (y + (sy + 0.5f) / samples) / IconSize)) inside++;
                pixels[y * IconSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(inside * 255f / (samples * samples)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            report.Add(file + " icon");
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool Ellipse(float u, float v, float cx, float cy, float rx, float ry) =>
            (u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry) <= 1f;

        private static bool Box(float u, float v, float x0, float y0, float x1, float y1) => u >= x0 && u <= x1 && v >= y0 && v <= y1;

        // A seat with a raised back and front horn, and a stirrup hanging below.
        public static bool SaddleGlyph(float u, float v)
        {
            bool seat = Ellipse(u, v, 0.5f, 0.56f, 0.38f, 0.13f) && !Ellipse(u, v, 0.5f, 0.66f, 0.26f, 0.1f);
            bool back = Ellipse(u, v, 0.2f, 0.66f, 0.08f, 0.1f);
            bool horn = Ellipse(u, v, 0.79f, 0.68f, 0.05f, 0.08f);
            bool strap = Box(u, v, 0.47f, 0.26f, 0.53f, 0.46f);
            bool stirrup = Ellipse(u, v, 0.5f, 0.2f, 0.1f, 0.08f) && !Ellipse(u, v, 0.5f, 0.2f, 0.06f, 0.045f);
            return seat || back || horn || strap || stirrup;
        }

        // A cloth over the body with a zigzag hem.
        public static bool BardingGlyph(float u, float v)
        {
            if (!Box(u, v, 0.14f, 0f, 0.86f, 0.8f)) return false;
            float zig = Mathf.Abs((u * 8f) % 2f - 1f);
            if (v < 0.24f + 0.12f * zig) return false;
            return !(v > 0.62f && v < 0.66f);
        }

        // A face plate that narrows to the nose, with two eye holes.
        public static bool ChanfronGlyph(float u, float v)
        {
            if (v < 0.12f || v > 0.88f) return false;
            float half = 0.07f + 0.2f * (v - 0.12f) / 0.76f;
            if (Mathf.Abs(u - 0.5f) > half) return false;
            return !Ellipse(u, v, 0.37f, 0.66f, 0.05f, 0.04f) && !Ellipse(u, v, 0.63f, 0.66f, 0.05f, 0.04f);
        }

        // An open U with nail holes.
        public static bool HorseshoeGlyph(float u, float v)
        {
            float dx = u - 0.5f, dy = v - 0.52f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool ring = r >= 0.2f && r <= 0.34f && v >= 0.52f;
            bool arms = (Box(u, v, 0.16f, 0.16f, 0.3f, 0.52f) || Box(u, v, 0.7f, 0.16f, 0.84f, 0.52f));
            bool hole = Ellipse(u, v, 0.23f, 0.42f, 0.025f, 0.025f) || Ellipse(u, v, 0.77f, 0.42f, 0.025f, 0.025f) ||
                        Ellipse(u, v, 0.27f, 0.68f, 0.025f, 0.025f) || Ellipse(u, v, 0.73f, 0.68f, 0.025f, 0.025f);
            return (ring || arms) && !hole;
        }

        // A bag with a flap and a carry loop.
        public static bool PackGlyph(float u, float v)
        {
            bool bag = Box(u, v, 0.2f, 0.12f, 0.8f, 0.66f);
            bool flapLine = Box(u, v, 0.2f, 0.48f, 0.8f, 0.52f);
            bool buckle = Box(u, v, 0.45f, 0.38f, 0.55f, 0.48f);
            float dx = u - 0.5f, dy = v - 0.66f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool loop = v > 0.66f && r >= 0.1f && r <= 0.15f;
            return (bag && !flapLine) || buckle || loop;
        }
    }
}
