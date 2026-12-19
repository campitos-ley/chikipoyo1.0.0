using System;
using System.Collections;
using MalbersAnimations.Controller;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MalbersAnimations.InventorySystem.V3.Integrations
{
    /// <summary>
    /// Lets the player open the saddlebags of the animal they ride. It talks only to the <see cref="IRider"/> interface
    /// that ships with Animal Controller, so it works with any riding system that implements it (Horse AnimSet Pro
    /// today) and does nothing at all without one: the bags then open on foot, next to the animal.
    /// Beside an animal the player could get on, Interact gets on it, so the same button opens the bags there too.
    /// Put it on the player. While riding it also tells the inventory which animal is under the player, so pickups that
    /// don't fit the player's bag go to that animal's bags.
    /// It also holds the animal still while an inventory screen is open, and brings it through scene doors: the animal is
    /// found or created in the new scene and the player put back on it, through events the Helper connects to the riding
    /// system, so nothing here depends on one.
    /// </summary>
    [InventoryDescription("Opens the saddlebags of the animal the player rides")]
    [AddComponentMenu("Malbers/Inventory V3/Malbers Carrier Riding")]
    [DisallowMultipleComponent]
    public sealed class MalbersCarrierRiding : MonoBehaviour
    {
        [Tooltip("The rider. Its IRider is found on it or its children. Empty: this object.")]
        [SerializeField] private GameObject rider;
        [Tooltip("Opens the bags of the animal being ridden, or of the rideable animal the player stands beside. Hold B, or Select on a gamepad, by default.")]
        [SerializeField] private InputAction openBags = new InputAction("Open Saddlebags", InputActionType.Button, DefaultKey, Hold);

        [Tooltip("The animals that can come through scene doors, and their prefabs. The Helper fills this in.")]
        [SerializeField] private InventoryAnimalList animals;
        [Tooltip("Gets the animal to ride, just before Get on. With Horse AnimSet Pro: MRider > Set_StoredMount.")]
        [SerializeField] private AnimalEvent setMount = new AnimalEvent();
        [Tooltip("Puts the player straight onto that animal. With Horse AnimSet Pro: MRider > Start_Mounted.")]
        [SerializeField] private UnityEvent getOn = new UnityEvent();
        [Tooltip("Takes the player straight off, when a loaded save has them on foot. With Horse AnimSet Pro: MRider > ForceDismount.")]
        [SerializeField] private UnityEvent getOff = new UnityEvent();

        [Serializable] public sealed class AnimalEvent : UnityEvent<GameObject> { }

        private const string DefaultKey = "<Keyboard>/b";
        private const string DefaultPad = "<Gamepad>/select";
        private const string Hold = "hold(duration=0.35)";

        // The gamepad button is added here and not in the field: Unity can't load a saved action over one with added bindings.
        private void Reset() => openBags = DefaultOpenAction();

        private static InputAction DefaultOpenAction()
        {
            var action = new InputAction("Open Saddlebags", InputActionType.Button, DefaultKey, Hold);
            action.AddBinding(DefaultPad);
            return action;
        }

        private IRider riderComponent;
        private MalbersAnimalTravel riding;
        private InventoryPersistenceCoordinator saves;
        private InventoryUIStateCoordinator screens;
        private Behaviour heldControls;
        private Coroutine arriving;
        private ComboManager unlocked;

        /// <summary>The animal being ridden now, or null.</summary>
        public GameObject Mount => riderComponent != null && riderComponent.IsRiding ? riderComponent.Mount : null;
        /// <summary>
        /// The rideable animal the player stands beside, or null. Not IRider.CanMount: that is only worked out on arriving, so
        /// it can stay off after the animal settles, while Interact still gets on.
        /// </summary>
        public GameObject Mountable => riderComponent != null && riderComponent.InMountTrigger && !riderComponent.Mounted && !riderComponent.IsOnHorse
            ? riderComponent.Mount : null;
        public InputAction OpenAction => openBags;
        public InventoryAnimalList Animals => animals;
        /// <summary>True when a riding system is connected, so the player can arrive in a scene riding.</summary>
        public bool CanArriveRiding => riderComponent != null && setMount.GetPersistentEventCount() > 0 && getOn.GetPersistentEventCount() > 0;
        // From the first step of getting on to the first step of getting off.
        private GameObject OnAnimal => riderComponent != null && riderComponent.Mounted ? riderComponent.Mount : null;

        private void OnEnable()
        {
            Resolve();
            Connect();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            if (openBags != null)
            {
                // Added from a script, or saved before the gamepad button existed, and never changed: give it the button too.
                if (openBags.bindings.Count == 1 && openBags.bindings[0].path == DefaultKey) openBags = DefaultOpenAction();
                openBags.performed += HandleOpen;
                openBags.Enable();
            }
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (saves != null) saves.SceneStateRestored -= HandleSceneRestored;
            saves = null;
            LetGo();
            AllowCombos(false);
            if (openBags != null)
            {
                openBags.performed -= HandleOpen;
                openBags.Disable();
            }
            if (InventoryCarrierRegistry.RiddenAnimal != null && riderComponent != null && InventoryCarrierRegistry.RiddenAnimal == riderComponent.Mount)
                InventoryCarrierRegistry.RiddenAnimal = null;
            InventoryCarrierRegistry.MountableAnimal = null;
        }

        private void Update()
        {
            if (riderComponent == null) Resolve();
            if (riderComponent == null) return;
            HoldWhileScreenOpen();
            TellAnimal();
            AllowCombos(OnAnimal != null);
            GameObject mount = Mount;
            if (InventoryCarrierRegistry.RiddenAnimal != mount) InventoryCarrierRegistry.RiddenAnimal = mount;
            GameObject mountable = Mountable;
            if (InventoryCarrierRegistry.MountableAnimal == mountable) return;
            InventoryCarrierRegistry.MountableAnimal = mountable;
            if (mountable != null) InventoryCarrierRegistry.OpenButton = ButtonName();
        }

        // A player kept from scene to scene meets each scene's own canvas, which has the screens and the save.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Connect();

        private void Connect()
        {
            if (screens == null) screens = FindFirstObjectByType<InventoryUIStateCoordinator>(FindObjectsInactive.Include);
            if (saves != null) return;
            saves = FindFirstObjectByType<InventoryPersistenceCoordinator>(FindObjectsInactive.Include);
            if (saves == null) return;
            saves.SceneStateRestored += HandleSceneRestored;
            if (saves.IsReady) HandleSceneRestored(PlayerScene);
        }

        // The scene the player is in. One kept alive between scenes belongs to none, so that's the active scene.
        private Scene PlayerScene => gameObject.scene.name == "DontDestroyOnLoad" ? SceneManager.GetActiveScene() : gameObject.scene;

        private void Resolve()
        {
            GameObject root = rider != null ? rider : gameObject;
            riderComponent = root.GetComponentInChildren<IRider>(true) ?? root.GetComponentInParent<IRider>();
        }

        // ─── Screens ──────────────────────────────────────────────────────────────────────────────────────────────

        // Opening a screen switches off the player's controls, but a ridden animal has its own.
        private void HoldWhileScreenOpen()
        {
            GameObject animal = OnAnimal;
            if (animal == null || screens == null || !screens.BlocksGameplay) { LetGo(); return; }
            IInputSource source = animal.GetComponent<IInputSource>();
            if (!(source is Behaviour controls) || !controls.enabled) return;
            source.MoveAxis = Vector3.zero;
            controls.enabled = false;
            heldControls = controls;
            MAnimal controller = animal.GetComponent<MAnimal>();
            if (controller != null) controller.StopMoving();
        }

        private void LetGo()
        {
            if (heldControls != null && heldControls.gameObject == OnAnimal) heldControls.enabled = true;
            heldControls = null;
        }

        // Riding puts the player's own controller to sleep, which counts as locked input, and combo weapons (two-handed axes)
        // don't swing then. Let them while riding.
        private void AllowCombos(bool riding)
        {
            if (riding == (unlocked != null)) return;
            if (!riding)
            {
                unlocked.DisableOnLockInput = true;
                unlocked = null;
                return;
            }
            if (!(riderComponent is Component body)) return;
            ComboManager combos = body.GetComponentInChildren<ComboManager>();
            if (combos == null || !combos.DisableOnLockInput) return;
            combos.DisableOnLockInput = false;
            unlocked = combos;
        }

        // ─── Travelling ───────────────────────────────────────────────────────────────────────────────────────────

        private void TellAnimal()
        {
            GameObject animal = OnAnimal;
            if (riding != null && riding.gameObject == animal) return;
            if (riding != null) riding.SetRidden(false);
            riding = animal != null ? animal.GetComponent<MalbersAnimalTravel>() : null;
            if (riding != null) riding.SetRidden(true);
            if (animal != null) LeaveOthers(riding);
        }

        // Only one animal can be with the player. Another can still be marked when it couldn't be brought along (its prefab
        // was missing): now the player is on a different one, it stays where it was last seen.
        private void LeaveOthers(MalbersAnimalTravel mine)
        {
            foreach (MalbersAnimalTravel other in FindObjectsByType<MalbersAnimalTravel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (other != mine && other.WithPlayer) other.SetRidden(false);
            InventorySceneSaveData section = saves != null && saves.Document != null ? saves.Document.Scene(InventorySceneKeys.TravellingKey) : null;
            if (section == null) return;
            foreach (InventoryWorldRecord record in section.records)
                if (record != null && record.kind == MalbersAnimalTravel.Kind && (mine == null || record.id != mine.PersistentId) &&
                    MalbersAnimalTravel.LeaveBehind(record)) saves.MarkDirty();
        }

        private void HandleSceneRestored(Scene scene)
        {
            if (scene != PlayerScene || !isActiveAndEnabled) return;
            if (arriving != null) StopCoroutine(arriving);
            arriving = StartCoroutine(Arrive(scene));
        }

        // Brings every travelled animal that belongs in this scene, and puts the player on the one they were riding.
        private IEnumerator Arrive(Scene scene)
        {
            string key = InventorySceneKeys.KeyFor(scene);
            InventorySceneSaveData section = saves != null && saves.Document != null ? saves.Document.Scene(InventorySceneKeys.TravellingKey) : null;
            MalbersAnimalTravel mine = null;
            if (section != null)
                foreach (InventoryWorldRecord record in section.records.ToArray())
                {
                    if (record == null || record.kind != MalbersAnimalTravel.Kind) continue;
                    MalbersAnimalTravelData data = MalbersAnimalTravel.Read(record.json);
                    if (data == null || !data.withPlayer && data.sceneKey != key) continue;
                    MalbersAnimalTravel animal = MalbersAnimalTravel.Find(record.id, scene);
                    if (animal == null) animal = Create(record.id, data, scene);
                    if (animal == null) continue;
                    if (!animal.gameObject.activeSelf) animal.gameObject.SetActive(true);
                    if (data.withPlayer) mine = animal;
                }

            // A save loaded in the middle of a ride that had the player on foot, or on another animal.
            GameObject now = OnAnimal;
            if (now != null && (mine == null || now != mine.gameObject) && now.GetComponent<MalbersAnimalTravel>() != null)
            {
                getOff.Invoke();
                yield return null;
                // Beside it, not where the saddle was.
                MAnimal self = GetComponentInParent<MAnimal>();
                if (self != null && OnAnimal == null) self.Teleport(now.transform.position - now.transform.right * 1.4f);
            }
            if (mine == null || OnAnimal == mine.gameObject) { arriving = null; yield break; }

            yield return null; // the animal's own components start first
            bool canRide = CanArriveRiding;
            mine.Place(ClearSpot(transform.position + (canRide ? Vector3.zero : transform.right * 2f), mine.gameObject), transform.rotation);
            if (canRide)
            {
                yield return null;
                setMount.Invoke(mine.gameObject);
                getOn.Invoke();
                yield return null;
            }
            if (OnAnimal != mine.gameObject)
            {
                mine.SetRidden(false);
                Debug.LogWarning($"[Inventory V3] {name} isn't set up to ride in this scene, so {mine.Carrier.DisplayName} arrived beside them. " +
                                 "Set the player up here too: Helper > Scene > Animal that carries things.", this);
            }
            arriving = null;
        }

        private MalbersAnimalTravel Create(string id, MalbersAnimalTravelData data, Scene scene)
        {
            InventoryAnimalList.Entry entry = animals != null ? animals.Find(id) : null;
            if (entry == null || entry.prefab == null || entry.prefab.GetComponent<MalbersAnimalTravel>() == null)
            {
                Debug.LogWarning($"[Inventory V3] {data.displayName} can't come into {scene.name}: " +
                                 (animals == null ? "this scene's player has no animal list." : "its prefab is missing from the animal list.") +
                                 " Its bags stay saved. Update the animal in the Helper (Scene > Animal that carries things).", this);
                return null;
            }
            // Made while switched off, so it has its id before anything on it starts.
            var shelf = new GameObject("Arriving");
            shelf.SetActive(false);
            SceneManager.MoveGameObjectToScene(shelf, scene);
            GameObject made = Instantiate(entry.prefab, data.position, data.rotation, shelf.transform);
            made.name = entry.prefab.name;
            made.GetComponent<InventoryCarrier>().AssignId(id);
            made.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(made, scene);
            Destroy(shelf);
            return made.GetComponent<MalbersAnimalTravel>();
        }

        // The wanted spot, or the nearest one around it where the animal fits, on the ground.
        private Vector3 ClearSpot(Vector3 wanted, GameObject animal)
        {
            for (int ring = 0; ring <= 3; ring++)
                for (int step = 0; step < (ring == 0 ? 1 : 8); step++)
                {
                    Vector3 spot = wanted + Quaternion.Euler(0f, step * 45f, 0f) * transform.forward * (ring * 1.5f);
                    if (OnGround(ref spot, animal) && Fits(spot, animal)) return spot;
                }
            return wanted;
        }

        private bool OnGround(ref Vector3 spot, GameObject animal)
        {
            MAnimal controller = animal.GetComponent<MAnimal>();
            int ground = controller != null && controller.GroundLayer.value != 0 ? controller.GroundLayer.value : Physics.DefaultRaycastLayers;
            float nearest = float.MaxValue;
            Vector3 point = spot;
            foreach (RaycastHit hit in Physics.RaycastAll(spot + Vector3.up * 1.5f, Vector3.down, 5f, ground, QueryTriggerInteraction.Ignore))
                if (hit.distance < nearest && !Ours(hit.collider, animal)) { nearest = hit.distance; point = hit.point; }
            spot = point;
            return nearest < float.MaxValue;
        }

        private bool Fits(Vector3 spot, GameObject animal)
        {
            Vector3 middle = spot + Vector3.up * 1.2f, ends = transform.forward * 0.6f;
            foreach (Collider hit in Physics.OverlapCapsule(middle - ends, middle + ends, 0.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!Ours(hit, animal)) return false;
            return true;
        }

        private bool Ours(Collider hit, GameObject animal) => hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(animal.transform);

        // ─── Opening ──────────────────────────────────────────────────────────────────────────────────────────────

        private void HandleOpen(InputAction.CallbackContext context)
        {
            // Inside a menu the button means something else (a letter in a search box, for one).
            if (screens == null || !screens.BlocksGameplay) OpenRidden();
        }

        // The button for the device in use, for the prompt.
        private string ButtonName()
        {
            InventoryInputRouter router = FindFirstObjectByType<InventoryInputRouter>();
            string device = router != null && router.DeviceMode != InventoryInputDeviceMode.KeyboardMouse ? "<Gamepad>" : "<Keyboard>";
            foreach (InputBinding binding in openBags.bindings)
                if (!string.IsNullOrEmpty(binding.effectivePath) && binding.effectivePath.StartsWith(device, StringComparison.OrdinalIgnoreCase))
                    return InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
            return "B";
        }

        /// <summary>Opens the bags of the ridden animal, or of the rideable one beside the player. False when there's neither, or it carries nothing.</summary>
        public bool OpenRidden()
        {
            GameObject mount = Mount;
            InventoryCarrier carrier = InventoryCarrierRegistry.On(mount != null ? mount : Mountable);
            if (carrier == null) return false;
            carrier.Open();
            return true;
        }

#if UNITY_EDITOR
        /// <summary>For tests and setup tools: uses <paramref name="value"/> as the rider.</summary>
        public void EditorSetRider(IRider value) => riderComponent = value;

        public void EditorSetAnimals(InventoryAnimalList list) => animals = list;

        /// <summary>The events the Helper connects to a riding system.</summary>
        public (AnimalEvent setMount, UnityEvent getOn, UnityEvent getOff) EditorEvents => (setMount, getOn, getOff);
#endif
    }
}
