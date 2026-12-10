using UnityEngine;

namespace MrX.Projectile
{
    public sealed class MaskWaveProjectile : SimpleProjectile
    {
        [SerializeField] private float turnDegreesPerSecond = 80f;
        [SerializeField, Min(0f)] private float turnDuration = 0.9f;

        protected override void Update()
        {
            if (IsLaunched && Time.time - launchTime < turnDuration)
                transform.Rotate(Vector3.up, turnDegreesPerSecond * Time.deltaTime, Space.World);

            base.Update();
        }
    }
}
