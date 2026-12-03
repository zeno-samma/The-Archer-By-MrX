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
        [SerializeField] private bool hasSeparateProjectileModel;

        [Space]
        [SerializeField] GameObject burningTrail;
        [SerializeField] GameObject freezeTrail;
        [SerializeField] GameObject poisonTrail;
        [SerializeField] GameObject shockTrail;

        protected Dictionary<StatusEffectType, GameObject> effectTrails = new Dictionary<StatusEffectType, GameObject>();
        protected override bool ShowExtraProjectileEffects => GraphicsEffectsSettings.IsHigh;

        // The wand uses these objects to show the projectile body as well as its trail.
        private bool ShowDefaultAndCriticalTrails => GraphicsEffectsSettings.IsHigh || !hasSeparateProjectileModel;

        protected override void Awake()
        {
            base.Awake();

            effectTrails = new Dictionary<StatusEffectType, GameObject>()
            {
                { StatusEffectType.Ignite, burningTrail},
                { StatusEffectType.Freeze, freezeTrail},
                { StatusEffectType.Poison, poisonTrail},
                { StatusEffectType.Shock, shockTrail},
            };
        }

        public override void ResetOverrides()
        {
            base.ResetOverrides();

            foreach (var effectType in effectTrails.Keys)
            {
                effectTrails[effectType].SetActive(false);
            }

            defaultTrail.SetActive(false);
            critTrail.SetActive(false);
        }

        public override void Launch(float damage)
        {
            base.Launch(damage);

            bool hasStatusTrail = appliedStatusEffects != null && appliedStatusEffects.Count > 0;
            if (IsCriticalHit && (ShowDefaultAndCriticalTrails || !hasStatusTrail))
            {
                foreach (var effectType in effectTrails.Keys)
                {
                    effectTrails[effectType].SetActive(false);
                }

                defaultTrail.SetActive(false);
                critTrail.SetActive(ShowDefaultAndCriticalTrails);
            }
            else if (!hasStatusTrail)
            {
                defaultTrail.SetActive(ShowDefaultAndCriticalTrails);
                critTrail.SetActive(false);
            }
        }

        public override void ApplyStatusEffect(StatusEffect effect)
        {
            base.ApplyStatusEffect(effect);

            defaultTrail.SetActive(false);
            critTrail.SetActive(false);

            foreach (var effectType in effectTrails.Keys)
            {
                effectTrails[effectType].SetActive(effect.Type == effectType);
            }
        }

        public override void ApplyStatusEffects(List<StatusEffect> effects)
        {
            if (effects.Count == 0) return;
            base.ApplyStatusEffects(effects);

            defaultTrail.SetActive(false);
            critTrail.SetActive(false);

            foreach (var effectType in effectTrails.Keys)
            {
                effectTrails[effectType].SetActive(effects[^1].Type == effectType);
            }
        }

        public override void Hide()
        {
            base.Hide();

            defaultTrail.SetActive(ShowDefaultAndCriticalTrails);
            critTrail.SetActive(false);

            foreach (var effectType in effectTrails.Keys)
            {
                effectTrails[effectType].SetActive(false);
            }
        }
    }

}
