using System.Collections.Generic;
using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Run Ability Roll Settings", menuName = "MrX Studio/Abilities/Run Ability Roll Settings")]
    public sealed class RunAbilityRollSettings : ScriptableObject
    {
        [InspectorName("commonWeight · Trọng số Common")]
        [Tooltip(nameof(commonWeight) + "\nTỉ lệ gốc của Common bằng trọng số Common chia tổng bốn trọng số. Game bốc một phẩm chất cho cả bảng. Khi cả bốn bằng 0, game dùng trọng số trong Abilities Database.")]
        [SerializeField, Range(0, 100)] private int commonWeight = 50;
        [InspectorName("rareWeight · Trọng số Rare")]
        [Tooltip(nameof(rareWeight) + "\nTỉ lệ gốc của Rare bằng trọng số Rare chia tổng bốn trọng số.")]
        [SerializeField, Range(0, 100)] private int rareWeight = 30;
        [InspectorName("mysticWeight · Trọng số Mystic")]
        [Tooltip(nameof(mysticWeight) + "\nTỉ lệ gốc của Mystic bằng trọng số Mystic chia tổng bốn trọng số.")]
        [SerializeField, Range(0, 100)] private int mysticWeight = 15;
        [InspectorName("legendaryWeight · Trọng số Legendary")]
        [Tooltip(nameof(legendaryWeight) + "\nTỉ lệ gốc của Legendary bằng trọng số Legendary chia tổng bốn trọng số. Tỉ lệ thực tế còn chịu ảnh hưởng của applyRarityBonus.")]
        [SerializeField, Range(0, 100)] private int legendaryWeight = 5;
        [InspectorName("applyRarityBonus · Cho phép nâng bậc")]
        [Tooltip(nameof(applyRarityBonus) + "\nCho phép hiệu ứng như Four Leaf Clover nâng phẩm chất của cả bảng lên một bậc sau khi bốc.")]
        [SerializeField] private bool applyRarityBonus = true;

        [InspectorName("choiceCount · Số thẻ tối đa")]
        [Tooltip(nameof(choiceCount) + "\nGiới hạn số thẻ trên mỗi bảng, từ 1 đến 3. Bảng có thể hiện ít hơn nếu kho không đủ kỹ năng hợp lệ.")]
        [SerializeField, Range(1, 3)] private int choiceCount = 3;
        [InspectorName("useEndgameFallback · Dùng thẻ bù")]
        [Tooltip(nameof(useEndgameFallback) + "\nBổ sung lựa chọn Endgame cùng phẩm chất khi bảng còn chỗ trống. Các thẻ bù hiện tại là thẻ nhận vàng.")]
        [SerializeField] private bool useEndgameFallback = true;
        [InspectorName("allowRepeatAtMaxLevel · Cho lặp ở MAX")]
        [Tooltip(nameof(allowRepeatAtMaxLevel) + "\nCho phép kỹ năng có cờ Repeated xuất hiện lại khi đã đạt cấp tối đa. Lần chọn lại dùng hiệu ứng của cấp MAX.")]
        [SerializeField] private bool allowRepeatAtMaxLevel = true;
        [InspectorName("excludedAbilities · Kỹ năng bị loại")]
        [Tooltip(nameof(excludedAbilities) + "\nCác kỹ năng trong danh sách này bị lọc khỏi bảng chọn đầu run, khi lên cấp và khi roll lại các bảng đó.")]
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

        [InspectorName("exclusiveAbilityGroups · Nhóm chỉ chọn một")]
        [Tooltip(nameof(exclusiveAbilityGroups) + "\nKỹ năng đầu tiên nhận trong một nhóm sẽ khóa các kỹ năng còn lại của nhóm trong run. Kỹ năng đã có vẫn có thể nâng cấp theo quy tắc hiện hành.")]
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
            [SerializeField] private string groupName;
            [SerializeField] private bool enabled = true;
            [SerializeField] private List<AbilityType> members = new List<AbilityType>();

            internal bool Contains(AbilityType type) => enabled && members.Contains(type);
        }
    }
}
