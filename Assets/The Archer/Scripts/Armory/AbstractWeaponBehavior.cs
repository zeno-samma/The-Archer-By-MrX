using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Weapon
{
    public abstract class AbstractWeaponBehavior : MonoBehaviour
    {
        public WeaponData WeaponData { get; protected set; }
        public bool IsDetached { get; set; }
        public bool IsRightHandWeapon => WeaponData.IsRightHandWeapon;

        public abstract Vector3 DetachedPosition { get; }
        public abstract Vector3 DetachedRotation { get; }
        public abstract Vector3 DetachedScale { get; }

        protected List<StatusEffect> appliedEffects = new List<StatusEffect>();
        private StatusEffect sealEffect;

        public virtual void Init(WeaponData weaponData)
        {
            WeaponData = weaponData;
        }

        public virtual void ApplyStatusEffect(StatusEffect statusEffect)
        {
            appliedEffects.Add(statusEffect);
        }

        public virtual void RemoveStatusEffect(StatusEffect statusEffect)
        {
            appliedEffects.Remove(statusEffect);
        }

        protected StatusEffect GetSealEffect(WuxingElement element)
        {
            switch (element)
            {
                case WuxingElement.Wood:
                    if (sealEffect is PoisonStatusEffect poisonEffect) return poisonEffect;
                    var poison = gameObject.AddComponent<PoisonStatusEffect>();
                    poison.TargetDamageReductionMultiplier = 1f;
                    return SetSealEffect(poison, 1.6f, 0.5f, 0.08f);
                case WuxingElement.Water:
                    if (sealEffect is FreezeStatusEffect freezeEffect) return freezeEffect;
                    var freeze = gameObject.AddComponent<FreezeStatusEffect>();
                    freeze.TargetSpeedMultiplier = 0.75f;
                    return SetSealEffect(freeze, 0.85f, 0f, 0f);
                case WuxingElement.Fire:
                    if (sealEffect is IgniteStatusEffect igniteEffect) return igniteEffect;
                    return SetSealEffect(gameObject.AddComponent<IgniteStatusEffect>(), 0.85f, 0.35f, 0.14f);
                case WuxingElement.Earth:
                    if (sealEffect is ShockStatusEffect shockEffect) return shockEffect;
                    return SetSealEffect(gameObject.AddComponent<ShockStatusEffect>(), 0.5f, 0.27f, 0.2f);
                default:
                    return null;
            }
        }

        private StatusEffect SetSealEffect(StatusEffect effect, float duration, float damageInterval, float damagePerTickMultiplier)
        {
            effect.Duration = duration;
            effect.DamageInterval = damageInterval;
            effect.EffectDamageMultiplier = damagePerTickMultiplier;
            sealEffect = effect;
            return effect;
        }

        public abstract void SetAnimationLength(float length);
        public abstract void Shoot(Transform target, Vector3 direction);
        public abstract void OnShootEventFired();

        public abstract void OnAttachedToHero();
        public abstract void OnDetachedFromHero();
    }
}
