using MrX.Projectile;
using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Abilities
{
    public class ArrowProjectileBehavior : SimpleProjectile
    {
        [Header("Trails")]
        [SerializeField] GameObject defaultTrail;
        [SerializeField] GameObject critTrail;

        [Space]
        [SerializeField] GameObject burningTrail;
        [SerializeField] GameObject freezeTrail;
        [SerializeField] GameObject poisonTrail;
        [SerializeField] GameObject shockTrail;

        protected Dictionary<StatusEffectType, GameObject> effectTrails = new Dictionary<StatusEffectType, GameObject>();

        protected override void Awake()
        {
            base.Awake();
            effectTrails = new Dictionary<StatusEffectType, GameObject>()
            {
                { StatusEffectType.Ignite, burningTrail },
                { StatusEffectType.Freeze, freezeTrail },
                { StatusEffectType.Poison, poisonTrail },
                { StatusEffectType.Shock, shockTrail },
            };
        }

        public override void ResetOverrides()
        {
            base.ResetOverrides();
            RefreshTrails();
        }

        public override void Launch(float damage)
        {
            base.Launch(damage);
            RefreshTrails();
        }

        public override void ApplyStatusEffect(StatusEffect effect)
        {
            base.ApplyStatusEffect(effect);
            RefreshTrails();
        }

        public override void ApplyStatusEffects(List<StatusEffect> effects)
        {
            if (effects.Count == 0) return;
            base.ApplyStatusEffects(effects);
            RefreshTrails();
        }

        protected override void RefreshProjectileGraphics()
        {
            base.RefreshProjectileGraphics();
            RefreshTrails();
        }

        private void RefreshTrails()
        {
            bool show = IsLaunched && GraphicsEffectsSettings.IsHigh;
            bool critical = show && IsCriticalHit;
            StatusEffectType? element = show && !critical && appliedStatusEffects.Count > 0
                ? appliedStatusEffects[^1].Type
                : null;
            defaultTrail.SetActive(show && !critical && !element.HasValue);
            critTrail.SetActive(critical);
            foreach (var trail in effectTrails)
                trail.Value.SetActive(element == trail.Key);
        }
    }
}
