using UnityEngine;

namespace MrX.Projectile
{
    public class IcePuddleBehavior : PuddleProjectileBehavior
    {
        [SerializeField] float slowDownMultiplier = 0.3f;

        protected override bool DamageTarget(IProjectileTarget target)
        {
            var incomingWaterPlayer = EnemyElement == WuxingElement.Water ? target as PlayerBehavior : null;
            if (!TryDamageTarget(target, Damage, DamageType.Physical, applyElementStatus: incomingWaterPlayer == null))
                return false;
            if (incomingWaterPlayer == null || incomingWaterPlayer.CanReceiveElementStatus(WuxingElement.Water, 1f))
                target.SlowDown(slowDownMultiplier);
            return true;
        }
    }
}
