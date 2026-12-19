using System;
using System.Collections;
using System.Collections.Generic;
using MalbersAnimations.Controller;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3.Integrations
{
    /// <summary>Where a travelling animal is and how it was, as saved. Its bags and gear are saved by its carrier.</summary>
    [Serializable]
    public sealed class MalbersAnimalTravelData
    {
        [Serializable]
        public sealed class StatValue
        {
            public string name;
            public float value;
        }

        public int schemaVersion = 1;
        public string sceneKey;
        public string sceneName;
        public string displayName;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        /// <summary>The player is riding it, so it goes wherever the player goes.</summary>
        public bool withPlayer;
        public List<StatValue> stats = new List<StatValue>();
        public List<InventoryStatusEffectSaveData> effects = new List<InventoryStatusEffectSaveData>();
    }

    /// <summary>
    /// Lets an animal go through scene doors with its rider, and stay where it was left. Once the player has ridden it, its
    /// place, stats and status effects are saved: it is in one scene at a time, and its copies in other scenes are hidden.
    /// An animal nobody has ridden behaves as if this weren't here. The player's Malbers Carrier Riding brings it along.
    /// </summary>
    [InventoryDescription("Lets an animal travel between scenes with its rider")]
    [AddComponentMenu("Malbers/Inventory V3/Malbers Animal Travel")]
    [RequireComponent(typeof(InventoryCarrier))]
    [DisallowMultipleComponent]
    public sealed class MalbersAnimalTravel : MonoBehaviour, IInventoryTravellingState
    {
        public const string Kind = "animal";
        private const string Health = "Health";

        private InventoryCarrier carrier;
        private Stats stats;
        private bool tracked;
        private bool withPlayer;
        private bool staysBehind;
        private MalbersAnimalTravelData waiting;

        public InventoryCarrier Carrier => carrier != null ? carrier : carrier = GetComponent<InventoryCarrier>();
        /// <summary>True once the player has ridden it: from then on its place is saved.</summary>
        public bool IsTracked => tracked;
        /// <summary>True while the player rides it, and while it waits for a rider who just came through a door.</summary>
        public bool WithPlayer => withPlayer;
        private Stats Stats => stats != null ? stats : stats = GetComponentInChildren<Stats>(true);

        private bool IsDead
        {
            get
            {
                IMStat health = Stats != null ? Stats.Stat_Get(Health) : null;
                return health != null && health.Value <= 0f;
            }
        }

        private void OnEnable()
        {
            InventoryWorldStateRegistry.Register(this);
            InventoryV3Session.PreparingForSceneChange += HandleLeaving;
        }

        private void OnDisable()
        {
            InventoryV3Session.PreparingForSceneChange -= HandleLeaving;
            InventoryWorldStateRegistry.Unregister(this);
        }

        /// <summary>Told by the player's riding component when they get on or off.</summary>
        public void SetRidden(bool value)
        {
            if (!value) staysBehind = false; // got off: if the player gets on again, they never left
            if (staysBehind || withPlayer == value) return;
            withPlayer = value;
            if (value) tracked = true;
            StateChanged?.Invoke();
        }

        // A door animals can't use: the player goes on alone and the animal waits here.
        private void HandleLeaving()
        {
            if (!InventoryV3Session.AnimalStaysBehind || !withPlayer) return;
            withPlayer = false;
            staysBehind = true;
            StateChanged?.Invoke();
        }

        // ─── Saving ───────────────────────────────────────────────────────────────────────────────────────────────

        public event Action StateChanged;
        public string PersistentId => Carrier.PersistentId;
        string IInventoryWorldState.StateKind => Kind;
        public Scene StateScene => gameObject.scene;
        public bool IsPersistent => tracked;

        public string CaptureState()
        {
            Scene scene = gameObject.scene;
            var data = new MalbersAnimalTravelData
            {
                sceneKey = InventorySceneKeys.KeyFor(scene),
                sceneName = scene.name,
                displayName = Carrier.DisplayName,
                position = transform.position,
                rotation = transform.rotation,
                withPlayer = withPlayer && !IsDead
            };
            if (waiting != null)
            {
                // Saved before its stats were put back: keep the ones it came with.
                data.withPlayer = withPlayer;
                data.stats = waiting.stats;
                data.effects = waiting.effects;
                return JsonUtility.ToJson(data);
            }
            if (Stats != null)
                foreach (Stat stat in Stats.stats)
                    if (stat != null && stat.ID != null) data.stats.Add(new MalbersAnimalTravelData.StatValue { name = stat.Name, value = stat.Value });
            InventoryStatusReceiver effects = GetComponent<InventoryStatusReceiver>();
            if (effects != null) data.effects = effects.Capture();
            return JsonUtility.ToJson(data);
        }

        public static MalbersAnimalTravelData Read(string json)
        {
            try { return JsonUtility.FromJson<MalbersAnimalTravelData>(json); }
            catch (Exception) { return null; }
        }

        /// <summary>Changes a saved animal that was with the player to one left where it was last seen. False when it wasn't with them.</summary>
        public static bool LeaveBehind(InventoryWorldRecord record)
        {
            MalbersAnimalTravelData data = Read(record.json);
            if (data == null || !data.withPlayer) return false;
            data.withPlayer = false;
            record.json = JsonUtility.ToJson(data);
            return true;
        }

        public bool TryRestoreState(string json, InventoryItemCatalog catalog, out string error)
        {
            MalbersAnimalTravelData data = Read(json);
            if (data == null || string.IsNullOrEmpty(data.sceneKey)) { error = "The saved place is missing."; return false; }
            error = null;
            tracked = true;
            staysBehind = false;
            withPlayer = data.withPlayer;
            if (!data.withPlayer && data.sceneKey != InventorySceneKeys.KeyFor(gameObject.scene))
            {
                // It was left in another scene, so this copy isn't the animal.
                gameObject.SetActive(false);
                return true;
            }
            if (!data.withPlayer) Place(data.position, data.rotation);
            waiting = data;
            StartCoroutine(RestoreStats(data));
            return true;
        }

        // After the animal has started and its gear has raised its stats' limits.
        private IEnumerator RestoreStats(MalbersAnimalTravelData data)
        {
            yield return null;
            yield return null;
            if (waiting != data) yield break;
            waiting = null;
            InventoryStatusReceiver effects = GetComponent<InventoryStatusReceiver>();
            if (effects != null) effects.Restore(data.effects);
            if (Stats == null) yield break;
            foreach (MalbersAnimalTravelData.StatValue saved in data.stats)
                Stats.Stat_Get(saved.name)?.SetValue(saved.value);
        }

        /// <summary>Puts the animal somewhere at once.</summary>
        public void Place(Vector3 position, Quaternion rotation)
        {
            MAnimal animal = GetComponent<MAnimal>();
            if (animal != null && animal.isActiveAndEnabled) animal.Teleport(position);
            transform.SetPositionAndRotation(position, rotation);
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null) return;
            body.position = position;
            body.rotation = rotation;
        }

        /// <summary>The animal with this id in a scene, also when it is hidden.</summary>
        public static MalbersAnimalTravel Find(string id, Scene scene)
        {
            MalbersAnimalTravel hidden = null;
            foreach (MalbersAnimalTravel animal in FindObjectsByType<MalbersAnimalTravel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (animal.gameObject.scene != scene || animal.PersistentId != id) continue;
                if (animal.isActiveAndEnabled) return animal;
                hidden = animal;
            }
            return hidden;
        }
    }
}
