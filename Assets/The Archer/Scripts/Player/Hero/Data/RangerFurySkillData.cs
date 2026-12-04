using UnityEngine;

namespace MrX.Player
{
    [CreateAssetMenu(fileName = "Ranger Fury", menuName = "MrX Studio/Armory/Hero Skills/Ranger Fury")]
    public sealed class RangerFurySkillData : HeroSkillData
    {
        [SerializeField, Min(0.1f)] private float duration = 5f;
        [SerializeField, Min(1f)] private float attackSpeedMultiplier = 3.5f;
        [SerializeField, Min(1f)] private float damageMultiplier = 1.5f;
        [SerializeField, Min(0.02f)] private float shotInterval = 0.15f;

        public float Duration => duration;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
        public float DamageMultiplier => damageMultiplier;
        public float ShotInterval => shotInterval;
    }
}
