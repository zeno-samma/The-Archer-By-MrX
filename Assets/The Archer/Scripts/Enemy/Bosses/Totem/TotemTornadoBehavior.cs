using MrX.Easing;
using UnityEngine;

namespace MrX.Projectile
{
    public class TotemTornadoBehavior : SimpleProjectile
    {
        [Space]
        [SerializeField] protected float waveLength = 3f;
        [SerializeField] protected float waveSize = 1f;
        [SerializeField] protected Collider tornadoCollider;

        protected float prevTime;

        // Keep the gap in a moving gate aligned with its floor seal.
        internal bool TowerGate { get; set; }

        protected override void OnDisable()
        {
            TowerGate = false;
            base.OnDisable();
        }

        public override void Launch(float damage)
        {
            base.Launch(damage);

            prevTime = 0;

            tornadoCollider.enabled = true;
            transform.localScale = Vector3.one;
        }

        protected override void Update()
        {
            base.Update();
            if (TowerGate || !IsLaunched) return;

            var waveLengthTime = waveLength / speed;

            var time = Time.time - launchTime;
            time /= waveLengthTime;

            var prevShift = Mathf.Sin(prevTime);
            var shift = Mathf.Sin(time);
            var difference = shift - prevShift;

            transform.position -= transform.right * difference * waveSize;

            prevTime = time;
        }

        public override void Hide()
        {
            if (TowerGate)
            {
                InvokeOnProjectileHiddenEvent();
                Clear();
                return;
            }
            if (onDeathParticlePrefab != null)
            {
                StageController.ParticlesManager.PlayParticle(onDeathParticlePrefab, transform.position);
            }

            ResetOverrides();

            for (int i = 0; i < trailsToDisableOnHit.Count; i++)
            {
                trailsToDisableOnHit[i].Clear();
                trailsToDisableOnHit[i].enabled = false;
            }

            transform.DoLocalScale(Vector3.zero, 0.2f).SetEasing(EasingType.SineIn).SetOnFinish(() => gameObject.SetActive(false));
        }
    }
}
