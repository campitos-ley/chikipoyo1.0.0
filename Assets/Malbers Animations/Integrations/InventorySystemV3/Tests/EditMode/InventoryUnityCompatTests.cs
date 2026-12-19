using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>Per-object and per-scene keys that no longer rely on GetInstanceID (an error from Unity 6000.5) or Scene.handle (Unity 6000.6).</summary>
    public sealed class InventoryUnityCompatTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object value in created) if (value != null) Object.DestroyImmediate(value);
            created.Clear();
        }

        [Test]
        public void ObjectIds_AreStablePerObject_AndDifferBetweenObjects()
        {
            GameObject a = Make("a"), b = Make("b");
            Assert.That(InventoryUnityCompat.ObjectHash(a), Is.EqualTo(InventoryUnityCompat.ObjectHash(a)));
            Assert.That(InventoryUnityCompat.ObjectKey(a), Is.EqualTo(InventoryUnityCompat.ObjectKey(a)));
            Assert.That(InventoryUnityCompat.ObjectHash(a), Is.Not.EqualTo(InventoryUnityCompat.ObjectHash(b)));
            Assert.That(InventoryUnityCompat.ObjectKey(a), Is.Not.EqualTo(InventoryUnityCompat.ObjectKey(b)));
            Assert.That(InventoryUnityCompat.ObjectHash(null), Is.EqualTo(0));
            Assert.That(InventoryUnityCompat.ObjectKey(null), Is.EqualTo("0"));
        }

        [Test]
        public void SpellHeld_IsTrackedPerCaster()
        {
            GameObject a = Make("caster a"), b = Make("caster b");
            InventorySpellCaster.SetHeld(a, InventorySpellWhen.OnSwing, true);
            Assert.That(InventorySpellCaster.IsHeld(a, InventorySpellWhen.OnSwing), Is.True);
            Assert.That(InventorySpellCaster.IsHeld(b, InventorySpellWhen.OnSwing), Is.False);
            InventorySpellCaster.SetHeld(a, InventorySpellWhen.OnSwing, false);
            Assert.That(InventorySpellCaster.IsHeld(a, InventorySpellWhen.OnSwing), Is.False);
        }

        [Test]
        public void TeleportCooldown_IsTrackedPerCharacter()
        {
            GameObject a = Make("character a"), b = Make("character b"), destination = Make("destination");
            Assert.That(InventoryTeleport.Move(a, destination.transform), Is.True);
            Assert.That(InventoryTeleport.IsCoolingDown(a), Is.True);
            Assert.That(InventoryTeleport.IsCoolingDown(b), Is.False);
        }

        [Test]
        public void SceneIdentity_IsFoundForTheSceneItLivesIn()
        {
            GameObject holder = Make("identity");
            var identity = holder.AddComponent<InventorySceneIdentity>();
            Scene scene = holder.scene;
            Assert.That(InventorySceneIdentity.IdFor(scene), Is.EqualTo(identity.SceneId));
        }

        private GameObject Make(string name)
        {
            var value = new GameObject(name);
            created.Add(value);
            return value;
        }
    }
}
