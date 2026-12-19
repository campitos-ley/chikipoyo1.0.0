using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Gives a scene a permanent ID, so its saved chests, shops and pickups are found again after the scene is renamed
    /// or moved. One-Click Setup adds it; without it the scene's path is used. Put one in each scene.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Malbers/Inventory V3/Inventory Scene Identity")]
    public sealed class InventorySceneIdentity : MonoBehaviour
    {
        [Tooltip("Generated automatically. Change it only to hand one scene's saved state to another scene.")]
        [SerializeField] private string sceneId;

        // Keyed by Scene, not scene.handle: the handle stops being an int in Unity 6000.6.
        private static readonly Dictionary<Scene, InventorySceneIdentity> byScene = new Dictionary<Scene, InventorySceneIdentity>();

        // While a scene unloads its objects go one by one, and those still saving must find its ID after this has gone.
        private static readonly Dictionary<Scene, string> closing = new Dictionary<Scene, string>();

        public string SceneId => sceneId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            byScene.Clear();
            closing.Clear();
            SceneManager.sceneUnloaded -= Forget;
            SceneManager.sceneUnloaded += Forget;
        }

        private static void Forget(Scene scene) => closing.Remove(scene);

        /// <summary>The ID of a loaded scene, or null when it has no identity.</summary>
        public static string IdFor(Scene scene)
        {
            if (byScene.TryGetValue(scene, out InventorySceneIdentity identity) && identity != null) return identity.sceneId;
            if (closing.TryGetValue(scene, out string last)) return last;
            // Registration happens in Awake; also cover identities that have not woken yet (inactive objects).
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                identity = root.GetComponentInChildren<InventorySceneIdentity>(true);
                if (identity != null) return identity.sceneId;
            }
            return null;
        }

        private void Awake()
        {
            if (string.IsNullOrWhiteSpace(sceneId)) sceneId = InventoryPersistentIds.New();
            byScene[gameObject.scene] = this;
            closing.Remove(gameObject.scene);
        }

        private void OnDestroy()
        {
            if (byScene.TryGetValue(gameObject.scene, out InventorySceneIdentity identity) && identity == this)
            {
                byScene.Remove(gameObject.scene);
                closing[gameObject.scene] = sceneId;
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            if (InventoryPersistentIds.CanAssignInEditor(this)) sceneId = InventoryPersistentIds.New();
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(sceneId) && InventoryPersistentIds.CanAssignInEditor(this)) sceneId = InventoryPersistentIds.New();
        }

        public void EditorSetId(string id) => sceneId = id;
#endif
    }
}
