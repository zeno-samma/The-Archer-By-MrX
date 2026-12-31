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

        [InspectorName("Danh sách rune"), Tooltip("Rune dùng cho phần thưởng, túi đồ và bảng khảm.")]
        [SerializeField] private RuneData[] runes;

        // Keep old save IDs readable. These definitions cannot enter the active catalogue.
        [SerializeField, HideInInspector] private RuneData[] retiredRunes;

        private static Dictionary<string, RuneData> byId;
        private static IReadOnlyList<RuneData> available, rewardCandidates, definitions;
        private static Dictionary<(EquipmentSlot, RuneBonusType, RuneQuality), RuneData> active;
        private static bool filtersDirty;

        public static IReadOnlyList<RuneData> Available { get { EnsureLoaded(); return available; } }
        internal static IReadOnlyList<RuneData> RewardCandidates { get { EnsureLoaded(); return rewardCandidates; } }
        internal static IReadOnlyList<RuneData> UnbannedDefinitions { get { EnsureLoaded(); return definitions; } }

        public static IEnumerable<RuneData> InBag(ArmorySave save)
        {
            foreach (var rune in UnbannedDefinitions)
                if (HasAvailableCopy(rune, save)) yield return rune;
        }

        public static bool HasAvailableCopy(RuneData rune, ArmorySave save) =>
            rune != null && save != null && !RuneAvailabilitySettings.IsBanned(rune) && save.AvailableRuneAmount(rune.Id) > 0;

        public static RuneData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureLoaded();
            return byId.TryGetValue(id, out var rune) ? rune : null;
        }

        public static RuneData Resolve(EquipmentSlot slot, RuneBonusType bonus, RuneQuality quality)
        {
            EnsureLoaded();
            return active.TryGetValue((slot, bonus, quality), out var rune) ? rune : null;
        }

        public static bool HasRunesFor(EquipmentSlot slot) => Available.Any(r => EquipmentRuneSockets.IsCompatible(slot, r));

        // Draw the effect first, then choose a compatible position uniformly. Old aliases
        // must never give a second ticket to the same effect or slot.
        public static RuneData Roll(IEnumerable<RuneData> eligible, Func<int, int> roll)
        {
            var groups = eligible.Where(r => r != null && !RuneAvailabilitySettings.IsBanned(r))
                .GroupBy(r => r.BonusType)
                .Select(g => (Weight: RuneBalanceSettings.DropWeight(g.Key), Items: g))
                .Where(g => g.Weight > 0).ToList();
            int total = groups.Sum(g => g.Weight);
            if (total == 0) return null;
            int ticket = roll(total);
            if (ticket < 0 || ticket >= total) return null;
            foreach (var group in groups)
            {
                ticket -= group.Weight;
                if (ticket >= 0) continue;
                var choices = group.Items.GroupBy(r => r.TargetSlot).Select(g => g.First()).ToArray();
                int index = roll(choices.Length);
                return index >= 0 && index < choices.Length ? choices[index] : null;
            }
            return null;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorReset()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            // Unity destroys the generated tiers on exit, but static lookups can outlive them.
            if (state == UnityEditor.PlayModeStateChange.EnteredEditMode) ResetInventory();
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInventory()
        {
            available = rewardCandidates = definitions = null;
            byId = null;
            active = null;
        }

        internal static void InvalidateFilters() => filtersDirty = true;

        private static void EnsureLoaded()
        {
            if (byId == null)
            {
                var inventory = Resources.Load<RuneInventory>(ResourcePath);
                var ids = new Dictionary<string, RuneData>(StringComparer.Ordinal);
                if (inventory != null)
                {
                    RegisterDefinitions(inventory.runes, ids);
                    RegisterDefinitions(inventory.retiredRunes, ids);
                }
                byId = ids;
                filtersDirty = true;
            }

            if (!filtersDirty) return;
            filtersDirty = false;
            active = new Dictionary<(EquipmentSlot, RuneBonusType, RuneQuality), RuneData>();
            var canonical = new List<RuneData>();
            var usable = new List<RuneData>();
            foreach (var rune in byId.Values)
            {
                if (RuneAvailabilitySettings.IsBanned(rune)) continue;
                usable.Add(rune);
                if (active.TryAdd((rune.TargetSlot, rune.BonusType, rune.Quality), rune))
                    canonical.Add(rune);
            }
            definitions = usable.AsReadOnly();
            available = canonical.AsReadOnly();
            rewardCandidates = canonical.Where(r => r.Quality == RuneQuality.Standard || r.Quality == RuneQuality.Good)
                .ToList().AsReadOnly();
        }

        private static void RegisterDefinitions(RuneData[] authored, Dictionary<string, RuneData> ids)
        {
            if (authored == null) return;
            foreach (var rune in authored)
                if (rune != null && !string.IsNullOrEmpty(rune.Id)) ids.TryAdd(rune.Id, rune);

            foreach (var basis in authored)
            {
                if (basis == null || basis.Quality != RuneQuality.Standard ||
                    !EquipmentRuneSockets.IsValidSlot(basis.TargetSlot) || basis.BonusType == RuneBonusType.None) continue;

                for (var tier = RuneQuality.Good; tier <= RuneQuality.Mythic; tier++)
                {
                    string id = $"fusion-rune:{(int)basis.TargetSlot}:{(int)basis.BonusType}:{(int)tier}";
                    if (!ids.ContainsKey(id)) ids.Add(id, basis.CreateFusionVariant(id, tier));
                }
            }
        }
    }
}
