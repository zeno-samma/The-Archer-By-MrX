using UnityEngine;

namespace MrX.Projectile
{
    public sealed class RogueCrowProjectile : SimpleProjectile
    {
        protected override void TryBounce(Collider obstacle)
        {
            if (!obstacle.CompareTag("Wall")) base.TryBounce(obstacle);
        }
    }
}
