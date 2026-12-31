using UnityEngine;

namespace MrX.Player
{
    public abstract class HeroSkillData : ScriptableObject
    {
        [InspectorName("Tên kỹ năng (tiếng Anh)")]
        [SerializeField] private string displayName;
        [InspectorName("Tên kỹ năng (tiếng Việt)")]
        [SerializeField, Tooltip("Để trống sẽ dùng tên ở trên.")] private string vietnameseName;
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f), InspectorName("Nội lực mỗi lần")] private float manaCost;
        [SerializeField, Min(0f), InspectorName("Nội lực thêm mỗi cấp"), Tooltip("Cộng vào mức tốn cho mỗi cấp trong cây kỹ năng có tác dụng lên kỹ năng này.")] private float manaCostPerRank = 4f;
        [InspectorName("Hồi chiêu (giây)")]
        [SerializeField, Min(0.1f)] private float cooldown = 12f;

        public string DisplayName => string.IsNullOrEmpty(vietnameseName) || Localization.MenuLanguage.Code != "vi"
            ? displayName : vietnameseName;
        public Sprite Icon => icon;
        /// <summary>Before the skill tree. SkillTree.GetManaCost gives what the player pays.</summary>
        public float ManaCost => manaCost;
        public float ManaCostPerRank => manaCostPerRank;
        public float Cooldown => cooldown;
    }
}
