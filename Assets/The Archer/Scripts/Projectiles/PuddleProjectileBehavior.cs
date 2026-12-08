using MrX.Easing;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Projectile
{
    public class PuddleProjectileBehavior : SimpleProjectile
    {
        [SerializeField] float damageInterval = 1f;

        protected Dictionary<IProjectileTarget, float> targetsInside = new Dictionary<IProjectileTarget, float>();
        protected IEasingCoroutine scaleEasing;

        protected bool isHiding;
        protected override bool UsesGroundMarker => true;

        public override void Launch(float damage)
        {
            base.Launch(damage);

            transform.localScale = Vector3.zero;
            scaleEasing = transform.DoLocalScale(Vector3.one, 0.1f).SetEasing(EasingType.SineOut);
        }

        public override void ResetOverrides()
        {
            base.ResetOverrides();
            isHiding = false;
        }

        protected override void OnTriggerEnter(Collider other)
        {
            if (!IsLaunched || isHiding) return;

            var target = other.GetComponent<IProjectileTarget>();
            if (target != null && targetsInside.TryAdd(target, Time.time))
            {
                DamageTarget(target);
            }
        }

        protected virtual void OnTriggerStay(Collider other)
        {
            if (!IsLaunched || isHiding) return;

            var target = other.GetComponent<IProjectileTarget>();
            if (target != null && targetsInside.TryGetValue(target, out var lastDamageTime)
                && lastDamageTime + damageInterval <= Time.time)
            {
                targetsInside[target] = Time.time;
                DamageTarget(target);
            }
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            var target = other.GetComponent<IProjectileTarget>();
            if (target != null)
            {
                targetsInside.Remove(target);
            }
        }

        protected virtual bool DamageTarget(IProjectileTarget target)
        {
            return TryDamageTarget(target, Damage, DamageType.Physical);
        }

        protected override void Update()
        {
            if (IsLaunched && !isHiding && CheckLifetime()) Hide();
        }

        public override void Hide()
        {
            if (isHiding) return;
            isHiding = true;

            scaleEasing?.Stop();

            scaleEasing = transform.DoLocalScale(Vector3.zero, 0.3f).SetEasing(EasingType.SineIn).SetOnFinish(() =>
            {
                scaleEasing = null;
                base.Hide();
            });
        }

        protected override void OnDisable()
        {
            scaleEasing?.Stop();
            scaleEasing = null;
            targetsInside.Clear();
            base.OnDisable();
        }
    }
}
