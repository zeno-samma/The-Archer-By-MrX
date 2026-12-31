using System.Collections.Generic;
using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Run Ability Roll Settings", menuName = "MrX Studio/Abilities/Run Ability Roll Settings")]
    public sealed class RunAbilityRollSettings : ScriptableObject
    {
        [InspectorName("Trọng số phẩm Thường"), Tooltip("Tỉ lệ gốc = trọng số này chia tổng bốn trọng số. Game bốc một phẩm chất cho cả bảng. Khi cả bốn bằng 0, game dùng trọng số trong Abilities Database.")]
        [SerializeField, Range(0, 100)] private int commonWeight = 50;
        [InspectorName("Trọng số phẩm Hiếm"), Tooltip("Tỉ lệ gốc = trọng số này chia tổng bốn trọng số.")]
        [SerializeField, Range(0, 100)] private int rareWeight = 30;
        [InspectorName("Trọng số phẩm Thần bí"), Tooltip("Tỉ lệ gốc = trọng số này chia tổng bốn trọng số.")]
        [SerializeField, Range(0, 100)] private int mysticWeight = 15;
        [InspectorName("Trọng số phẩm Huyền thoại"), Tooltip("Tỉ lệ gốc = trọng số này chia tổng bốn trọng số. Tỉ lệ thực tế còn chịu ảnh hưởng của ô Apply Rarity Bonus.")]
        [SerializeField, Range(0, 100)] private int legendaryWeight = 5;
        [InspectorName("Cho phép nâng bậc"), Tooltip("Cho hiệu ứng như Cỏ bốn lá nâng phẩm chất của cả bảng lên một bậc sau khi bốc.")]
        [SerializeField] private bool applyRarityBonus = true;

        [InspectorName("Số thẻ tối đa"), Tooltip("Từ 1 đến 3. Bảng có thể hiện ít hơn nếu không đủ thẻ hợp lệ.")]
        [SerializeField, Range(1, 3)] private int choiceCount = 3;
        [InspectorName("Dùng thẻ bù"), Tooltip("Thêm thẻ bù cùng phẩm chất khi bảng còn chỗ trống.")]
        [SerializeField] private bool useEndgameFallback = true;
        [InspectorName("Cho lặp lại ở cấp tối đa"), Tooltip("Cho thẻ chọn được nhiều lần xuất hiện lại khi đã đạt cấp tối đa.")]
        [SerializeField] private bool allowRepeatAtMaxLevel = true;
        [InspectorName("Thẻ bị loại"), Tooltip("Không xuất hiện ở bảng chọn đầu lượt, khi lên cấp và khi đổi thẻ.")]
        [SerializeField] private List<AbilityType> excludedAbilities = new List<AbilityType>
        {
            AbilityType.Orb_VampiricOrbs,
            AbilityType.Defence_KilltoHeal,
            AbilityType.Defence_Heal,
            AbilityType.Defence_Cure,
            AbilityType.Endgame_CommonHeal,
            AbilityType.Endgame_RareHeal,
            AbilityType.Endgame_MysticHeal,
            AbilityType.Endgame_LegendaryHeal
        };

        [InspectorName("Nhóm chỉ chọn một"), Tooltip("Nhận thẻ đầu tiên trong nhóm sẽ khóa các thẻ còn lại đến hết lượt. Thẻ đã có vẫn nâng cấp được.")]
        [SerializeField] private List<ExclusiveAbilityGroup> exclusiveAbilityGroups = new List<ExclusiveAbilityGroup>();

        internal int ChoiceCount => Mathf.Clamp(choiceCount, 1, 3);
        internal bool ApplyRarityBonus => applyRarityBonus;
        internal bool UseEndgameFallback => useEndgameFallback;
        internal bool AllowRepeatAtMaxLevel => allowRepeatAtMaxLevel;

        internal int GetRarityWeight(AbilityRarity rarity) => Mathf.Max(0, rarity switch
        {
            AbilityRarity.Common => commonWeight,
            AbilityRarity.Rare => rareWeight,
            AbilityRarity.Mystic => mysticWeight,
            AbilityRarity.Legendary => legendaryWeight,
            _ => 0
        });

        internal bool IsExcluded(AbilityType type) => excludedAbilities.Contains(type);

        internal bool HasExclusiveAbilityConflict(AbilityType type, List<IAbilityBehavior> acquiredAbilities)
        {
            foreach (var group in exclusiveAbilityGroups)
            {
                if (!group.Contains(type)) continue;

                foreach (var ability in acquiredAbilities)
                {
                    if (ability.AbilityType != type && group.Contains(ability.AbilityType)) return true;
                }
            }

            return false;
        }

        [System.Serializable]
        public sealed class ExclusiveAbilityGroup
        {
            [InspectorName("Tên nhóm")]
            [SerializeField] private string groupName;
            [InspectorName("Áp dụng")]
            [SerializeField] private bool enabled = true;
            [InspectorName("Các thẻ chỉ chọn được một")]
            [SerializeField] private List<AbilityType> members = new List<AbilityType>();

            internal bool Contains(AbilityType type) => enabled && members.Contains(type);
        }
    }
}
