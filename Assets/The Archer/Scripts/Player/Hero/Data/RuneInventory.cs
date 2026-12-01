using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Inventory", menuName = "MrX Studio/Armory/Rune Inventory")]
    public sealed class RuneInventory : ScriptableObject
    {
        private const string ResourcePath = "Rune Inventory";

        [Tooltip("Runes available in the bag and the equipment socket picker. Each rune has an equipment group.")]
        [SerializeField] private RuneData[] runes;

        private static IReadOnlyList<RuneData> available;
        public static IReadOnlyList<RuneData> Available => available ??= LoadAvailable();

        public static IEnumerable<RuneData> InBag(ArmorySave save)
        {
            foreach (var rune in Available)
                if (HasAvailableCopy(rune, save)) yield return rune;
        }

        public static bool HasAvailableCopy(RuneData rune, ArmorySave save) =>
            rune != null && (rune.Quality == RuneQuality.Standard || (save?.AvailableRuneAmount(rune.Id) ?? 0) > 0);

        public static RuneData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            foreach (var rune in Available)
                if (rune.Id == id) return rune;

            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInventory() => available = null;

        private static IReadOnlyList<RuneData> LoadAvailable()
        {
            var inventory = Resources.Load<RuneInventory>(ResourcePath);
            if (inventory == null || inventory.runes == null) return Array.Empty<RuneData>();

            var entries = new List<RuneData>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rune in inventory.runes)
                if (rune != null && !string.IsNullOrEmpty(rune.Id) && ids.Add(rune.Id)) entries.Add(rune);

            return entries.AsReadOnly();
        }
    }
}
