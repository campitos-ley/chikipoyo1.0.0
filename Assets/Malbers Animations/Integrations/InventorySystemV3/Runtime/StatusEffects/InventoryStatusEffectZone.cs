using System.Collections.Generic;
using UnityEngine;

namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// An area that applies status effects to whatever walks into it (a poison cloud, a fire pit, a healing spring), and
    /// again at an interval while they stay inside. Needs a trigger collider on the same object. Put it on anything and
    /// choose the effects; the characters need no setup.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Malbers/Inventory V3/Status Effect Zone")]
    public sealed class InventoryStatusEffectZone : MonoBehaviour
    {
        [SerializeField] private List<InventoryStatusEffectApplication> effects = new List<InventoryStatusEffectApplication>();
        [Tooltip("Seconds between applications while something stays inside. 0 applies only on entering.")]
        [SerializeField, Min(0f)] private float repeatSeconds = 1f;
        [Tooltip("Only affect the player.")]
        [SerializeField] private bool playerOnly;
        [Tooltip("Only colliders on these layers are affected.")]
        [SerializeField] private LayerMask layers = ~0;

        private readonly Dictionary<GameObject, float> inside = new Dictionary<GameObject, float>();
        // The collider each target came in with: teleporting out does not always raise a trigger exit, so the zone checks.
        private readonly Dictionary<GameObject, Collider> entered = new Dictionary<GameObject, Collider>();
        private readonly List<GameObject> buffer = new List<GameObject>();
        private Collider area;

        public IReadOnlyList<InventoryStatusEffectApplication> Effects => effects;
        public int InsideCount => inside.Count;

        public void Configure(IEnumerable<InventoryStatusEffectApplication> values, float repeat = 1f, bool onlyPlayer = false)
        {
            effects = new List<InventoryStatusEffectApplication>(values ?? System.Array.Empty<InventoryStatusEffectApplication>());
            repeatSeconds = Mathf.Max(0f, repeat);
            playerOnly = onlyPlayer;
        }

        private void OnTriggerEnter(Collider other)
        {
            GameObject target = Accept(other);
            if (target == null || inside.ContainsKey(target)) return;
            inside[target] = Time.time + repeatSeconds;
            entered[target] = other;
            Apply(target);
        }

        private void OnTriggerExit(Collider other)
        {
            GameObject target = other != null ? InventoryStatusEffects.ResolveRoot(other.gameObject) : null;
            // Only the collider it came in with decides: a targeting sphere or a limb leaving isn't the character leaving.
            if (target == null || !entered.TryGetValue(target, out Collider tracked) || tracked != other) return;
            if (!Retrack(target, other)) Leave(target);
        }

        private void Update()
        {
            if (inside.Count == 0) return;
            buffer.Clear();
            foreach (KeyValuePair<GameObject, float> pair in inside)
                if (pair.Key == null || Time.time >= pair.Value) buffer.Add(pair.Key);
            foreach (GameObject target in buffer)
            {
                if (target == null || !(StillInside(target) || Retrack(target, null))) { Leave(target); continue; }
                if (repeatSeconds <= 0f) continue; // only on entering, but a missed exit must not block the next visit
                inside[target] = Time.time + repeatSeconds;
                Apply(target);
            }
        }

        private bool StillInside(GameObject target)
        {
            if (area == null) area = GetComponent<Collider>();
            if (!entered.TryGetValue(target, out Collider other) || other == null || !other.enabled || !other.gameObject.activeInHierarchy) return false;
            return area == null || area.bounds.Intersects(other.bounds);
        }

        // Another solid part of the same character is still inside (a head left, the body didn't): follow that one instead.
        private bool Retrack(GameObject target, Collider left)
        {
            if (area == null) area = GetComponent<Collider>();
            if (area == null) return false;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
            {
                if (part == left || !part.enabled || part.isTrigger || !area.bounds.Intersects(part.bounds)) continue;
                entered[target] = part;
                return true;
            }
            return false;
        }

        private void Leave(GameObject target)
        {
            if (target == null)
            {
                // Destroyed while inside: forget it.
                var gone = new List<GameObject>();
                foreach (GameObject key in inside.Keys) if (key == null) gone.Add(key);
                foreach (GameObject key in gone) { inside.Remove(key); entered.Remove(key); }
                return;
            }
            inside.Remove(target);
            entered.Remove(target);
        }

        private void OnDisable()
        {
            inside.Clear();
            entered.Clear();
        }

        private GameObject Accept(Collider other)
        {
            if (other == null || (layers.value & (1 << other.gameObject.layer)) == 0) return null;
            GameObject root = InventoryStatusEffects.ResolveRoot(other.gameObject);
            if (root == null) return null;
            // Characters carry large trigger spheres (targeting, sensing, interaction) that would bring them into a zone from
            // metres away, so only their solid colliders count. Something with no solid collider comes in with its triggers.
            if (other.isTrigger && HasSolidCollider(root)) return null;
            if (playerOnly)
            {
                InventoryStatusReceiver receiver = root.GetComponent<InventoryStatusReceiver>();
                if (receiver == null || !receiver.IsPlayer) return null;
            }
            return root;
        }

        private static bool HasSolidCollider(GameObject root)
        {
            foreach (Collider part in root.GetComponentsInChildren<Collider>())
                if (part.enabled && !part.isTrigger) return true;
            return false;
        }

        /// <summary>Applies the zone's effects to <paramref name="target"/> now.</summary>
        public void Apply(GameObject target) => InventoryStatusEffects.ApplyAll(target, effects, "zone:" + name);
    }
}
