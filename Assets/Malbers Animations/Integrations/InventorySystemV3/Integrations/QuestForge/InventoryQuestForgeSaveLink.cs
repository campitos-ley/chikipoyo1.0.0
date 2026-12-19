#if MALBERS_INVENTORYV3_QUESTFORGE
using System.Collections;
using System.Collections.Generic;
using MalbersAnimations.QuestForge;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3.QuestForge
{
    /// <summary>
    /// Keeps QuestForge's save in step with the Inventory V3 save slot, so quest progress and the items it gave are
    /// always saved and loaded together (no finishing a quest twice for double rewards after a reload).
    /// <list type="bullet">
    /// <item>Every Inventory V3 save also saves QuestForge to this slot's QuestForge file.</item>
    /// <item>A QuestForge change (a quest step, reputation) marks Inventory V3's save as changed, so its autosave and
    /// quit-save write both, even when no item changed.</item>
    /// <item>QuestForge is loaded when a slot is first loaded, when the slot changes, and when the player goes back to a
    /// save (a reload of the same slot); not when a new scene loads the slot to carry on.</item>
    /// <item>While this is active, QuestForge's own Load On Start, autosave and save-on-quit are off (they would write or
    /// read a different file); they are put back when this is removed or turned off.</item>
    /// </list>
    /// Put it on the player next to the Inventory Persistence Coordinator.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Malbers/Inventory V3/QuestForge Save Link")]
    public sealed class InventoryQuestForgeSaveLink : MonoBehaviour
    {
        [SerializeField] private InventoryPersistenceCoordinator coordinator;
        [Tooltip("Save QuestForge every time Inventory V3 saves.")]
        [SerializeField] private bool saveWithInventory = true;
        [Tooltip("Load QuestForge's matching save when a slot is loaded: the first time, when the slot changes, and when the " +
                 "player goes back to a save. Not when a new scene loads the slot to carry on.")]
        [SerializeField] private bool loadWithInventory = true;
        [Tooltip("QuestForge save file name for each slot; {0} is the Inventory V3 slot.")]
        [SerializeField] private string fileNameFormat = "InventoryV3_{0}_Quests";

        // The slot whose quests QuestForge holds. Null until they have really been loaded: nothing is saved before that, and a
        // scene change in between only means the next scene loads them.
        private static string loadedSlot;
        // QuestForge's managers live on between scenes, so a new game in the same session needs their untouched state back.
        private static QuestManager knownManager;
        private static string freshState;
        private static string heldSlot;
        // Slots deleted (or started afresh) whose QuestForge save has not been dealt with yet.
        private static readonly HashSet<string> deletedSlots = new HashSet<string>();

        private static readonly List<InventoryQuestForgeSaveLink> links = new List<InventoryQuestForgeSaveLink>();
        // This link's scene is closing and quests that belong to it are being taken out of QuestForge.
        private bool finished;

        // QuestForge's own save settings while this link owns saving, so they can be put back.
        private QuestSaveSystem tamed;
        private bool tamedLoadOnStart, tamedAutoSave, tamedSaveOnQuit;
        private Coroutine loading;
        // The slot this scene's inventory was loaded from, which is where it saves even after the active slot was changed.
        private string slotInPlay;

        /// <summary>The QuestForge save name used for the active Inventory V3 slot.</summary>
        public string QuestSaveName => SaveNameFor(InventoryV3Saves.ActiveSlot);

        private string SaveNameFor(string slot) => string.Format(fileNameFormat, slot);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loadedSlot = heldSlot = freshState = null;
            knownManager = null;
            deletedSlots.Clear();
            links.Clear();
            InventoryV3Saves.SlotDeleted -= HandleSlotDeleted;
            InventoryV3Saves.SlotDeleted += HandleSlotDeleted;
        }

        private static void HandleSlotDeleted(string slot) => deletedSlots.Add(slot);

        private void Awake()
        {
            if (coordinator == null) coordinator = GetComponent<InventoryPersistenceCoordinator>();
        }

        /// <summary>
        /// Call before taking a closing scene's own quests out of QuestForge. Anything not saved yet is saved with those quests
        /// still in, and the inventory's last save as the scene goes (scripts close in no fixed order) then leaves them alone.
        /// </summary>
        public static void SaveBeforeQuestsLeave(Scene closing)
        {
            foreach (InventoryQuestForgeSaveLink link in links.ToArray())
            {
                if (link == null) continue;
                if (link.coordinator != null) link.coordinator.Flush();
                if (link.gameObject.scene == closing) link.finished = true;
            }
        }

        private void OnEnable()
        {
            links.Add(this);
            QuestSaveSystem.StateChanged += HandleQuestForgeChanged;
            TakeOverQuestForgeSaving();
            if (coordinator == null) return;
            coordinator.Saved += HandleSaved;
            coordinator.PlayerRestored += HandleRestored;
            if (coordinator.IsReady) HandleRestored();
        }

        // QuestForge's save system may only exist after this enables (it's made later, or comes with the next scene).
        private void Start() => TakeOverQuestForgeSaving();

        private void OnDisable()
        {
            links.Remove(this);
            QuestSaveSystem.StateChanged -= HandleQuestForgeChanged;
            GiveBackQuestForgeSaving();
            loading = null;
            if (coordinator == null) return;
            coordinator.Saved -= HandleSaved;
            coordinator.PlayerRestored -= HandleRestored;
        }

        private void TakeOverQuestForgeSaving()
        {
            QuestSaveSystem saves = QuestSaveSystem.Instance;
            if (saves == null || saves == tamed || (!saveWithInventory && !loadWithInventory)) return;
            GiveBackQuestForgeSaving();
            tamed = saves;
            tamedLoadOnStart = saves.loadOnStart;
            tamedAutoSave = saves.autoSaveEnabled;
            tamedSaveOnQuit = saves.saveOnQuit;
            if (loadWithInventory) saves.loadOnStart = false;
            if (saveWithInventory)
            {
                saves.autoSaveEnabled = false;
                saves.saveOnQuit = false;
            }
        }

        private void GiveBackQuestForgeSaving()
        {
            if (tamed == null) return;
            tamed.loadOnStart = tamedLoadOnStart;
            tamed.autoSaveEnabled = tamedAutoSave;
            tamed.saveOnQuit = tamedSaveOnQuit;
            tamed = null;
        }

        // A quest step or reputation change: make Inventory V3 save soon (and on quit), which saves QuestForge with it.
        private void HandleQuestForgeChanged(SaveDomain domain)
        {
            if (finished || !saveWithInventory || coordinator == null || !coordinator.IsReady) return;
            coordinator.MarkDirty();
        }

        private void HandleSaved(InventoryPersistenceResult result)
        {
            if (finished || !saveWithInventory || !result.Succeeded) return;
            // Before the load, QuestForge holds a fresh start: saving that would write it over the player's quests.
            if (loadWithInventory && loadedSlot == null) return;
            QuestSaveSystem saves = QuestSaveSystem.Instance;
            if (saves == null || QuestManager.Instance == null) return;
            string slot = slotInPlay ?? InventoryV3Saves.ActiveSlot;
            if (saves.SaveGame(SaveNameFor(slot))) deletedSlots.Remove(slot);
        }

        private void HandleRestored()
        {
            string slot = slotInPlay = InventoryV3Saves.ActiveSlot;
            if (!loadWithInventory || !isActiveAndEnabled) return;
            bool reload = coordinator != null && coordinator.LastLoadReplacedState;
            // A new scene loading the slot to carry on keeps QuestForge as it is (its managers carry on too).
            if (loadedSlot == slot && !reload && !deletedSlots.Contains(slot)) return;
            loadedSlot = null;
            if (loading != null) StopCoroutine(loading);
            loading = StartCoroutine(LoadWhenQuestForgeIsReady(slot, reload));
        }

        private IEnumerator LoadWhenQuestForgeIsReady(string slot, bool reload)
        {
            // QuestForge finds its manager in Start; wait for it rather than failing on the first frame.
            do
            {
                while (QuestSaveSystem.Instance == null || QuestManager.Instance == null) yield return null;
                yield return null;
            }
            while (QuestSaveSystem.Instance == null || QuestManager.Instance == null);

            QuestSaveSystem saves = QuestSaveSystem.Instance;
            string saveName = SaveNameFor(slot);
            if (knownManager != QuestManager.Instance)
            {
                // Managers met for the first time hold no game yet.
                knownManager = QuestManager.Instance;
                heldSlot = null;
                freshState = CaptureState(saves);
            }
            bool startOver = deletedSlots.Remove(slot);
            if (startOver) saves.DeleteSave(saveName);

            if (saves.SaveFileExists(saveName)) saves.LoadGame(saveName);
            else if (heldSlot != null && (startOver || heldSlot != slot)) PutBackFreshState(saves);
            else if (reload)
                Debug.LogWarning($"[Inventory V3] Went back to the Inventory V3 save, but there's no matching QuestForge save " +
                                 $"('{saveName}'), so quests were left as they are.");
            heldSlot = loadedSlot = slot;
            loading = null;
        }

        // QuestForge can only save to and load from a file, so its untouched state goes through one that is deleted at once.
        private string ScratchName => SaveNameFor("new-game") + "_scratch";

        private string CaptureState(QuestSaveSystem saves)
        {
            try { return saves.SaveGame(ScratchName) ? saves.ExportSaveAsJson(ScratchName) : null; }
            finally { saves.DeleteSave(ScratchName); }
        }

        private void PutBackFreshState(QuestSaveSystem saves)
        {
            bool position = saves.savePlayerPosition;
            saves.savePlayerPosition = false; // the new game decides where the player starts
            try
            {
                if (string.IsNullOrEmpty(freshState) || !saves.ImportSaveFromJson(freshState, ScratchName) || !saves.LoadGame(ScratchName))
                    Debug.LogWarning("[Inventory V3] QuestForge's quests couldn't be put back to the start for a new game.");
            }
            finally
            {
                saves.savePlayerPosition = position;
                saves.DeleteSave(ScratchName);
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(InventoryPersistenceCoordinator value) => coordinator = value;
#endif
    }
}
#endif
