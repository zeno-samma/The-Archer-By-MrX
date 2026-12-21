using MrX.Audio;
using MrX.Easing;
using System.Collections;
using UnityEngine;

namespace MrX.Projectile
{
    public class CactusSpikeBehavior : AbstractProjectile
    {
        public static readonly int HIDE_TRIGGER = Animator.StringToHash("Hide");

        [SerializeField] protected Collider trigger;
        [SerializeField] protected ParticleSystem spawnParticle;

        [Space]
        [SerializeField] protected GameObject spikeObject;
        [SerializeField] protected Animator spikeAnimator;
        [SerializeField] protected float spikeLifetime;

        [Space]
        [SerializeField] protected Transform warningTransform;
        [SerializeField] protected float warningSpawnDuration = 0.1f;
        [SerializeField] protected float warningStayDuration = 0.5f;

        [Space]
        [SerializeField] protected AudioData spikeSpawnSound;
        protected override Transform AttackWarning => warningTransform;

        private IEasingCoroutine warningTween;
        private bool towerSpike;
        private bool damageDisabled;
        private float towerWarningSeconds;

        // The whole unblocked root gets one contact roll, even when colliders overlap.
        internal sealed class RootStrike
        {
            internal bool Consumed;
        }

        private RootStrike rootStrike;
        internal bool IsTriggerActive => isActiveAndEnabled && trigger.enabled;

        // Tower spikes belong to their attack sequence, which clears them when the pattern ends.
        internal void LaunchTower(float damage, int accuracy, WuxingElement element, float warningSeconds, RootStrike strike = null)
        {
            rootStrike = strike;
            towerSpike = true;
            towerWarningSeconds = Mathf.Max(0f, warningSeconds);
            LaunchFromEnemy(damage, accuracy, element);
        }

        internal void DisableDamage()
        {
            damageDisabled = true;
            trigger.enabled = false;
        }

        public override void Launch(float damage)
        {
            Damage = damage;
            damageDisabled = false;
            spikeObject.SetActive(false);

            StartCoroutine(LifetimeCoroutine());
            GraphicsEffectsSettings.PlayEffect(spawnParticle);
        }

        protected virtual IEnumerator LifetimeCoroutine()
        {
            trigger.enabled = false;
            float grow = towerSpike ? Mathf.Min(0.16f, towerWarningSeconds * 0.5f) : warningSpawnDuration;
            float stay = towerSpike ? towerWarningSeconds - grow : warningStayDuration;

            warningTransform.gameObject.SetActive(true);
            warningTransform.localScale = Vector3.zero;

            if (grow > 0f)
            {
                warningTween = warningTransform.DoLocalScale(Vector3.one, grow).SetEasing(EasingType.SineOut);
                yield return warningTween;
            }
            if (stay > 0f) yield return new WaitForSeconds(stay);

            trigger.enabled = !damageDisabled;

            GameController.AudioManager.PlayAudio(spikeSpawnSound);

            if (grow > 0f)
                warningTween = warningTransform.DoLocalScale(Vector3.zero, grow).SetEasing(EasingType.SineIn);
            spikeObject.SetActive(true);
            if (towerSpike) yield break;

            yield return new WaitForSeconds(spikeLifetime);

            Hide();
        }

        public virtual void OnHideAnimationEndedEventTriggered()
        {
            if (!towerSpike) Clear();
        }

        public override void Hide()
        {
            base.Hide();

            if (towerSpike || !spikeObject.activeSelf)
            {
                Clear();
                return;
            }

            spikeAnimator.SetTrigger(HIDE_TRIGGER);
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (!IsTriggerActive || StageController.Room == null || StageController.Room.AliveEnemiesCount == 0) return;

            var target = other.GetComponent<IProjectileTarget>();

            if (target != null)
            {
                if (rootStrike != null)
                {
                    if (!(target is PlayerBehavior) || rootStrike.Consumed) return;
                    rootStrike.Consumed = true;
                }

                // A heavy root still respects dodge, shields and resistances. No extra burn ticks.
                if (TryDamageTarget(target, Damage, DamageType.Physical, applyElementStatus: rootStrike == null))
                    target.ShowHitEffect(Vector3.zero, false);
            }
        }

        protected override float GetDamageDistanceMultiplier()
        {
            return 1f; // Cactus spikes deal full damage at all distances
        }

        public override void SetBounceData(int maxBounceCount, float bounceDamageMultiplier)
        {
            return; // Cactus spikes do not bounce
        }

        public override void SetRicochetData(int maxRecochetCount, float recochetDamageMultiplier)
        {
            return; // Cactus spikes do not ricochet;
        }

        public override void Clear()
        {
            base.Clear();
            trigger.enabled = false;
            warningTransform.gameObject.SetActive(false);
            spikeObject.SetActive(false);
            gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAllCoroutines();
            warningTween?.Stop();
            warningTween = null;
            rootStrike = null;
            towerSpike = false;
            towerWarningSeconds = 0f;
            damageDisabled = false;
            if (spawnParticle != null)
                spawnParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
