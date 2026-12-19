namespace MalbersAnimations.InventorySystem.V3
{
    /// <summary>
    /// Unity APIs that differ between editor versions. From Unity 6000.5 <c>Object.GetInstanceID()</c> is an error, replaced by
    /// <c>GetEntityId()</c>; everything here works on both. Values are for this session only: never save them.
    /// </summary>
    public static class InventoryUnityCompat
    {
        /// <summary>A number that tells this object apart from others this session (seeds, hashes). 0 for null.</summary>
        public static int ObjectHash(UnityEngine.Object value)
        {
            if (ReferenceEquals(value, null)) return 0;
#if UNITY_6000_5_OR_NEWER
            return value.GetEntityId().GetHashCode();
#else
            return value.GetInstanceID();
#endif
        }

        /// <summary>A text key unique to this object this session (cache and dedupe keys). "0" for null.</summary>
        public static string ObjectKey(UnityEngine.Object value)
        {
            if (ReferenceEquals(value, null)) return "0";
#if UNITY_6000_5_OR_NEWER
            return value.GetEntityId().ToString();
#else
            return value.GetInstanceID().ToString();
#endif
        }
    }
}
