using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Changes scene the inventory-safe way. Call <see cref="Load"/> from a UnityEvent (a door, a menu button), or turn on
    /// <see cref="loadOnTriggerEnter"/> for a doorway the player walks into. The scene must be in the Build Settings.
    /// </summary>
    [AddComponentMenu("Malbers/Inventory V3/Inventory Scene Transition")]
    public sealed class InventorySceneTransition : MonoBehaviour
    {
        [Tooltip("The scene to load (its name in the Build Settings).")]
        [SerializeField] private string sceneName;
        [SerializeField] private LoadSceneMode mode = LoadSceneMode.Single;
        [Tooltip("Load in the background instead of all at once.")]
        [SerializeField] private bool loadInBackground;
        [Tooltip("Load the scene when the player walks into this object's trigger collider.")]
        [SerializeField] private bool loadOnTriggerEnter;
        [Tooltip("The player's character. Empty uses the character whose status effects are the player's, or else the tag below.")]
        [InventoryShowIf(nameof(loadOnTriggerEnter))]
        [SerializeField] private GameObject player;
        [Tooltip("Used only when the player can't be found another way. Animal Controller characters use \"Animal\", as do other animals, so prefer the player.")]
        [InventoryShowIf(nameof(loadOnTriggerEnter))]
        [InventoryShowIf(nameof(player), InventoryShowWhen.NotSet)]
        [SerializeField] private string playerTag = "Animal";
        [Tooltip("On: the animal the player is riding comes through too. Off (a house, a ladder): the player arrives on foot and the animal waits here.")]
        [SerializeField] private bool animalsComeThrough = true;
        [SerializeField] private UnityEvent onLoading = new UnityEvent();

        // A player who arrives standing in a doorway (more likely on a horse) hasn't walked into it.
        private const float ArrivalSeconds = 1.5f;

        private bool loading;
        private readonly HashSet<Collider> arrived = new HashSet<Collider>();
        private const float Clearance = 0.4f;
        private const float LongestStep = 1.5f;
        private Collider area;
        private Vector3? lastClear;

        /// <summary>Whether the animal the player is riding comes through this door.</summary>
        public bool AnimalsComeThrough
        {
            get => animalsComeThrough;
            set => animalsComeThrough = value;
        }

        public string SceneName
        {
            get => sceneName;
            set => sceneName = value;
        }

        /// <summary>Loads the configured scene.</summary>
        public void Load() => Load(sceneName);

        /// <summary>Loads a scene by name.</summary>
        public void Load(string target)
        {
            if (loading || string.IsNullOrWhiteSpace(target)) return;
            if (!Application.CanStreamedLevelBeLoaded(target))
            {
                // Stop before anything gets ready to leave, so the door, the player and their animal carry on as they were.
                Debug.LogError($"[Inventory V3] The door '{name}' can't load the scene '{target}'. Check the name, and add the scene to the Build Settings.", this);
                return;
            }
            loading = true;
            onLoading.Invoke();
            InventoryV3Session.AnimalStaysBehind = !animalsComeThrough && mode == LoadSceneMode.Single;
            if (loadInBackground) InventoryV3Session.LoadSceneAsync(target, mode);
            else InventoryV3Session.LoadScene(target, mode);
            // Additive loads keep this object; let it be used again.
            if (mode == LoadSceneMode.Additive) loading = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Characters carry large trigger spheres (targeting, sensing); only a solid collider walking in counts.
            if (!loadOnTriggerEnter || other == null || other.isTrigger) return;
            Transform root = other.transform.root;
            if (root == null || !IsPlayer(root)) return;
            arrived.RemoveWhere(body => body == null || !body.enabled || !body.gameObject.activeInHierarchy);
            if (arrived.Count > 0 || (Time.timeSinceLevelLoad < ArrivalSeconds && !WalkedIn(root)))
            {
                // Standing in the doorway since the scene began: step out of it first.
                arrived.Add(other);
                return;
            }
            Load();
        }

        private void OnTriggerExit(Collider other) => arrived.Remove(other);

        // While players are still arriving: where the player last stood clear of the doorway.
        private void Update()
        {
            if (!loadOnTriggerEnter || Time.timeSinceLevelLoad >= ArrivalSeconds) return;
            Transform root = PlayerRoot();
            if (root == null) return;
            if (area == null) area = GetComponent<Collider>();
            Vector3 at = root.position;
            if (area != null && area.bounds.SqrDistance(at + Vector3.up) > Clearance * Clearance) lastClear = at;
        }

        // Walked in from outside, rather than starting (or being put) in the doorway.
        private bool WalkedIn(Transform root) => lastClear.HasValue && (root.position - lastClear.Value).sqrMagnitude < LongestStep * LongestStep;

        private Transform PlayerRoot()
        {
            if (player != null) return player.transform.root;
            foreach (InventoryStatusReceiver receiver in InventoryStatusReceiver.All)
                if (receiver != null && receiver.IsPlayer) return receiver.transform.root;
            return null;
        }

        // Other characters (enemies, practice targets, animals) must not use the door.
        private bool IsPlayer(Transform root)
        {
            Transform known = PlayerRoot();
            if (known != null) return root == known;
            return string.IsNullOrEmpty(playerTag) || root.CompareTag(playerTag);
        }
    }
}
