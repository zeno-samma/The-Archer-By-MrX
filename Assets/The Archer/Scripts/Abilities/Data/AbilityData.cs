using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Abilities
{
    public abstract class AbilityData : ScriptableObject
    {
        [InspectorName("Mã thẻ"), Tooltip("Mỗi thẻ có một mã riêng. Mã được lưu trong lượt chơi nên không đổi sau khi phát hành.")]
        [SerializeField] protected AbilityType type;
        public AbilityType AbilityType => type;

        [InspectorName("Thẻ cần có trước"), Tooltip("Chỉ cần đã có một thẻ trong danh sách là thẻ này được phép xuất hiện.")]
        [SerializeField] protected List<AbilityType> prerequisites;
        public List<AbilityType> Prerequisites => prerequisites;

        [InspectorName("Phẩm chất")]
        [Tooltip("The grouping of an ability")]
        [SerializeField] protected AbilityRarity rarity;
        public AbilityRarity Rarity => rarity;

        [InspectorName("Chọn được nhiều lần"), Tooltip("Thẻ luôn ở cấp 1 và có thể nhận lại nhiều lần.")]
        [SerializeField] protected bool isRepeatedAbiltiy;
        public bool IsRepeatedAbility => isRepeatedAbiltiy;

        [InspectorName("Thẻ bù"), Tooltip("Chỉ xuất hiện khi không còn đủ thẻ cùng phẩm chất để chọn.")]
        [SerializeField] protected bool isEndgameAbility;
        public bool IsEndgameAbility => isEndgameAbility;

        [InspectorName("Tên thẻ"), Tooltip("Tên gốc tiếng Anh, nên ngắn gọn. Tên tiếng Việt lấy từ bảng dịch theo tên này.")]
        [SerializeField] string title;
        public string Title => string.IsNullOrEmpty(HeroVariant?.Title) ? title : HeroVariant.Title;

        [InspectorName("Mô tả"), Tooltip("Mô tả gốc tiếng Anh. Bản tiếng Việt lấy từ bảng dịch.")]
        [SerializeField] string description;
        public string Description => string.IsNullOrEmpty(HeroVariant?.Description) ? description : HeroVariant.Description;

        [InspectorName("Biểu tượng")]
        [Tooltip("Image that will appear on the ui")]
        [SerializeField] Sprite icon;
        public Sprite Icon => HeroVariant != null && HeroVariant.Icon != null ? HeroVariant.Icon : icon;

        // Arrow cards act differently for heroes that cast or slash, so they carry that hero's name and picture.
        private MrX.Armory.HeroAbilityVariant HeroVariant => GameController.ArmoryManager?.EquippedHero?.GetAbilityVariant(type);

        [InspectorName("Vật thể chạy hiệu ứng của thẻ")]
        [Tooltip("Prefab with the implementation of the ability")]
        [SerializeField] GameObject prefab;
        public GameObject Prefab => prefab;

        public abstract AbilityLevel[] Levels { get; }
        public int LevelsCount => Levels.Length;

        public event UnityAction<int> onAbilityUpgraded;

        public virtual void Upgrade(int level)
        {
            onAbilityUpgraded?.Invoke(level);
        }

        public virtual AbilityLevel GetLevel(int index)
        {
            return Levels[index];
        }
    }
}