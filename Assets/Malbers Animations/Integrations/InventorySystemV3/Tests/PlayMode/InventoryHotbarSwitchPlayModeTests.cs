using System;
using System.Collections;
using System.IO;
using System.Linq;
using MalbersAnimations.InventorySystem.V3.Malbers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MalbersAnimations.InventorySystem.V3.Tests
{
    /// <summary>
    /// A game without a hotbar: switched off, the hotbar is hidden, its keys do nothing, Add to hotbar is hidden and
    /// equipping from the bag still works. Its slots are kept, and switching it back on restores them.
    /// </summary>
    public sealed class InventoryHotbarSwitchPlayModeTests
    {
        private IDisposable storageScope;
        private string storageRoot;
        private string preferenceNamespace;
        private InputSettings.BackgroundBehavior inputBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;
        private Keyboard keyboard;

        [UnitySetUp]
        public IEnumerator LoadDemo()
        {
            inputBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            string identity = Guid.NewGuid().ToString("N");
            storageRoot = Path.Combine(Application.temporaryCachePath, "InventoryV3Tests", identity);
            preferenceNamespace = $"InventoryV3.Tests.{identity}";
            Directory.CreateDirectory(storageRoot);
            storageScope = InventoryStorageEnvironment.PushScope(storageRoot, preferenceNamespace);
            SceneManager.LoadScene("InventoryV3Demo", LoadSceneMode.Single);
            yield return null;
            yield return null;
            keyboard = InputSystem.AddDevice<Keyboard>("InventoryV3HotbarSwitchKeyboard");
        }

        [UnityTearDown]
        public IEnumerator UnloadDemo()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            foreach (GameObject root in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (root != null && (root.name == "Inventory V3 QuestForge Reporter" || root.name == "Inventory V3 QuestForge Demo"))
                    UnityEngine.Object.Destroy(root);
            yield return null;

            InputSystem.settings.backgroundBehavior = inputBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
            PlayerPrefs.DeleteKey($"{preferenceNamespace}.Malbers.InventoryV3.InputOverrides");
            storageScope?.Dispose();
            storageScope = null;
            string expectedParent = Path.GetFullPath(Path.Combine(Application.temporaryCachePath, "InventoryV3Tests"));
            string resolved = Path.GetFullPath(storageRoot);
            if (resolved.StartsWith(expectedParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Directory.Exists(resolved))
                Directory.Delete(resolved, true);
        }

        private static T Find<T>() where T : Component =>
            UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A weapon in the bag that can go on the hotbar, not equipped.</summary>
        private static InventorySlotState Weapon(InventoryV3Controller inventory, InventoryLoadoutController loadout)
        {
            InventorySlotState slot = inventory.Container.Slots.FirstOrDefault(value => !value.IsEmpty && value.Definition.IsEquippable &&
                                                                                       value.Definition.CanUseOnHotbar && !string.IsNullOrEmpty(value.InstanceId));
            if (slot == null) Assert.Ignore("The demo bag has no weapon to put on the hotbar.");
            if (loadout.Equipment.IsInstanceEquipped(slot.InstanceId))
            {
                inventory.TrySelectInstance(slot.InstanceId);
                loadout.TryUnequipSelectedItem();
            }
            return slot;
        }

        [UnityTest]
        public IEnumerator WithoutAHotbar_ItsHidden_ItsKeysDoNothing_ItsSlotsAreKept_AndEquippingStillWorks()
        {
            var loadout = Find<InventoryLoadoutController>();
            var inventory = Find<InventoryV3Controller>();
            var router = Find<InventoryInputRouter>();
            Window()?.Close();
            yield return null;
            InventorySlotState weapon = Weapon(inventory, loadout);
            bool Equipped() => loadout.Equipment.IsInstanceEquipped(weapon.InstanceId);
            Assert.That(loadout.Hotbar.Assign(0, weapon.Definition, weapon.InstanceId).Succeeded, Is.True);
            yield return new WaitForSeconds(0.5f);

            // With the hotbar on, key 1 reaches it, so a press that does nothing later means the switch did it.
            yield return Press(Key.Digit1);
            Assert.That(Equipped(), Is.True, "Key 1 equips the weapon on hotbar slot 1.");
            yield return Press(Key.Digit1);
            Assert.That(Equipped(), Is.False, "…and again puts it away.");

            loadout.SetHotbarEnabled(false);
            yield return null;
            Assert.That(loadout.HotbarRoot().gameObject.activeSelf, Is.False, "The hotbar is hidden.");
            Assert.That(router.HotbarKeysEnabled, Is.False);
            Assert.That(InventoryLoadoutController.AnyHotbarOn, Is.False);
            Assert.That(MalbersInventoryControlLayout.HotbarOwnsTheDpad, Is.False, "The D-pad goes back to the character (holster buttons on).");
            Assert.That(router.BindingProvider.Rows.Where(row => row.Section == InventoryRouterBindingProvider.HotbarSection).All(row => row.Hidden), Is.True,
                "The Controls screen lists no hotbar keys.");

            yield return Press(Key.Digit1);
            Assert.That(Equipped(), Is.False, "Key 1 does nothing.");
            loadout.ActivateHotbarSlot(0);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Equipped(), Is.False, "Nor does activating a slot from code.");
            Assert.That(loadout.Hotbar.GetAssignment(0), Is.SameAs(weapon.Definition), "The slot is kept.");

            Assert.That(inventory.TrySelectInstance(weapon.InstanceId), Is.True);
            Assert.That(loadout.TryAssignSelectedToHotbar(), Is.False, "Nothing can be put on it.");
            Assert.That(loadout.TryEquipSelectedItem(), Is.True, "Equipping from the bag still works.");
            yield return new WaitForSeconds(0.5f);
            Assert.That(Equipped(), Is.True);
            loadout.TryUnequipSelectedItem();
            yield return new WaitForSeconds(0.5f);

            loadout.SetHotbarEnabled(true);
            yield return null;
            Assert.That(loadout.HotbarRoot().gameObject.activeSelf, Is.True, "Back on, it shows…");
            Assert.That(router.HotbarKeysEnabled, Is.True);
            Assert.That(InventoryLoadoutController.AnyHotbarOn, Is.True);
            Assert.That(router.BindingProvider.Rows.Where(row => row.Section == InventoryRouterBindingProvider.HotbarSection).Any(row => row.Hidden), Is.False);
            Assert.That(loadout.Hotbar.GetAssignment(0), Is.SameAs(weapon.Definition), "…with its slots as they were…");
            yield return Press(Key.Digit1);
            Assert.That(Equipped(), Is.True, "…and its keys work again.");
        }

        [UnityTest]
        public IEnumerator WithoutAHotbar_AddToHotbarIsHidden()
        {
            var loadout = Find<InventoryLoadoutController>();
            var inventory = Find<InventoryV3Controller>();
            InventoryWindowController window = Window();
            InventorySlotState weapon = Weapon(inventory, loadout);

            loadout.SetHotbarEnabled(false);
            window.Open();
            yield return null;
            Assert.That(inventory.TrySelectInstance(weapon.InstanceId), Is.True);
            yield return null;
            yield return null;
            InventoryUIAnchor action = InventoryUIAnchor.FindInScene(InventoryUIIds.ActionHotbar);
            if (action == null) Assert.Ignore("The demo screens have no Add to hotbar action.");
            Assert.That(action.gameObject.activeInHierarchy, Is.False, "Add to hotbar is hidden.");

            loadout.SetHotbarEnabled(true);
            inventory.TrySelectItem(inventory.Container.Slots.First(value => !value.IsEmpty && value.Definition != weapon.Definition).Definition.ItemId);
            yield return null;
            Assert.That(inventory.TrySelectInstance(weapon.InstanceId), Is.True);
            yield return null;
            yield return null;
            Assert.That(action.gameObject.activeInHierarchy, Is.True, "Back on, it shows again.");
            window.Close();
        }

        private static InventoryWindowController Window() => Find<InventoryWindowController>();
    }
}
