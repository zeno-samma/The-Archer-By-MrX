using UnityEngine;

namespace MrX.Projectile
{
    public class IcePuddleBehavior : PuddleProjectileBehavior
    {
        [SerializeField] float slowDownMultiplier = 0.3f;

        protected override bool DamageTarget(IProjectileTarget target)
        {
            if (!base.DamageTarget(target)) return false;
            target.SlowDown(slowDownMultiplier);
            return true;
        }
    }
}
