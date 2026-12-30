using UnityEngine;

namespace MrX.Player
{
    public abstract class HeroSkillData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Tooltip("Để trống sẽ dùng tên ở trên.")] private string vietnameseName;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f)] private float manaCost;
        [SerializeField, Min(0.1f)] private float cooldown = 12f;

        public string DisplayName => string.IsNullOrEmpty(vietnameseName) || Localization.MenuLanguage.Code != "vi"
            ? displayName : vietnameseName;
        public Sprite Icon => icon;
        public float ManaCost => manaCost;
        public float Cooldown => cooldown;
    }
}
