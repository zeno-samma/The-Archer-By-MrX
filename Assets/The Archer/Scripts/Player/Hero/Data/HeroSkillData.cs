using UnityEngine;

namespace MrX.Player
{
    public abstract class HeroSkillData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField, Range(0f, HeroRunResources.MaxMana)] private float manaCost;
        [SerializeField, Min(0.1f)] private float cooldown = 12f;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public float ManaCost => manaCost;
        public float Cooldown => cooldown;
    }
}
