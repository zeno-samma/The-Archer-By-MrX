using UnityEngine;

namespace MrX.Enemy
{
    public sealed class DirectionalSpriteRenderers : RenderersHandler
    {
        [SerializeField] private DirectionalSpriteAnimator spriteAnimator;

        // Status particles still use the renderer list. Sprite colors replace the mesh rim material.
        protected override void Awake() { }

        public override void SetStatusEffect(RimData rimData)
        {
            if (rimData == null)
            {
                RemoveStatusEffect();
                return;
            }

            var color = rimData.RimColor;
            color.a = 1f;
            spriteAnimator.SetStatusTint(Color.Lerp(Color.white, color, .45f));
        }

        public override void RemoveStatusEffect() => spriteAnimator.SetStatusTint(Color.white);

        protected override void OnDisable()
        {
            if (spriteAnimator != null) RemoveStatusEffect();
        }
    }
}
