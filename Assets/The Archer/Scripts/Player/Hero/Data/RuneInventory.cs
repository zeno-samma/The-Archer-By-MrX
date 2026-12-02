using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Inventory", menuName = "MrX Studio/Armory/Rune Inventory")]
    public sealed class RuneInventory : ScriptableObject
    {
        private const string ResourcePath = "Rune Inventory";

        [Tooltip("Rune definitions used by rewards, the bag, and socket selection.")]
        [SerializeField] private RuneData[] runes;

        [Serializable]
        private sealed class FusionTier
        {
            public RuneQuality quality;
            [Min(1f)] public float bonusMultiplier;
        }

        [SerializeField, Tooltip("Fusion-only rune variants generated for each slot and attribute. The chest and wheel continue drawing from the authored list above.")]
        private FusionTier[] fusionTiers;

        private static IReadOnlyList<RuneData> available;
        private static IReadOnlyList<RuneData> rewardCandidates;
        private static Dictionary<string, RuneData> byId;
        public static IReadOnlyList<RuneData> Available { get { EnsureLoaded(); return available; } }
        internal static IReadOnlyList<RuneData> RewardCandidates { get { EnsureLoaded(); return rewardCandidates; } }

        public static IEnumerable<RuneData> InBag(ArmorySave save)
        {
            foreach (var rune in Available)
                if (HasAvailableCopy(rune, save)) yield return rune;
        }

        public static bool HasAvailableCopy(RuneData rune, ArmorySave save) =>
            rune != null && save != null && save.AvailableRuneAmount(rune.Id) > 0;

        public static RuneData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureLoaded();
            return byId.TryGetValue(id, out var rune) ? rune : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInventory()
        {
            available = null;
            rewardCandidates = null;
            byId = null;
        }

        private static void EnsureLoaded()
        {
            if (available != null) return;
            var inventory = Resources.Load<RuneInventory>(ResourcePath);
            var entries = new List<RuneData>();
            var ids = new Dictionary<string, RuneData>(StringComparer.Ordinal);
            if (inventory != null && inventory.runes != null)
                foreach (var rune in inventory.runes)
                    if (rune != null && !string.IsNullOrEmpty(rune.Id) && ids.TryAdd(rune.Id, rune)) entries.Add(rune);

            rewardCandidates = entries.AsReadOnly();
            var catalog = new List<RuneData>(entries);
            if (inventory != null && inventory.fusionTiers != null)
                AddFusionVariants(entries, inventory.fusionTiers, catalog, ids);
            byId = ids;
            available = catalog.AsReadOnly();
        }

        private static void AddFusionVariants(IReadOnlyList<RuneData> authored, FusionTier[] tiers,
            List<RuneData> catalog, Dictionary<string, RuneData> ids)
        {
            var factors = new Dictionary<RuneQuality, float>();
            float previous = 1f;
            foreach (var tier in tiers.Where(tier => tier != null).OrderBy(tier => tier.quality))
            {
                if (tier.quality < RuneQuality.Good || tier.quality > RuneQuality.Mythic ||
                    float.IsNaN(tier.bonusMultiplier) || float.IsInfinity(tier.bonusMultiplier) ||
                    tier.bonusMultiplier <= previous || !factors.TryAdd(tier.quality, tier.bonusMultiplier)) continue;
                previous = tier.bonusMultiplier;
            }

            var families = authored.Where(rune => EquipmentRuneSockets.IsValidSlot(rune.TargetSlot) && rune.BonusType != RuneBonusType.None &&
                    rune.BonusAmount > 0f && !float.IsInfinity(rune.BonusAmount))
                .GroupBy(rune => (rune.TargetSlot, rune.BonusType));
            foreach (var family in families)
            {
                var definitions = family.ToLookup(rune => rune.Quality);
                var basis = definitions[RuneQuality.Standard].OrderByDescending(rune => rune.BonusAmount).FirstOrDefault() ?? family.First();
                var baseBonus = family.Max(rune => rune.BonusAmount /
                    (factors.TryGetValue(rune.Quality, out float factor) ? factor : 1f));
                foreach (var tier in factors)
                {
                    string id = $"fusion-rune:{(int)family.Key.TargetSlot}:{(int)family.Key.BonusType}:{(int)tier.Key}";
                    if (ids.ContainsKey(id)) continue;

                    // Front arrows use the existing integer combat limit.
                    float amount = basis.BonusType == RuneBonusType.ExtraFrontArrow ? basis.BonusAmount :
                        Mathf.Round(baseBonus * tier.Value * 100f) / 100f;
                    if (float.IsInfinity(amount)) continue;
                    var rune = basis.CreateFusionVariant(id, tier.Key, amount);
                    catalog.Add(rune);
                    ids.Add(id, rune);
                }
            }
        }
    }
}
