using UnityEngine;

namespace MrX.Player
{
    /// <summary>What the player sees of one Arrow Rain. RunSkillController decides the hits.</summary>
    public sealed class ArrowRainZone : MonoBehaviour
    {
        [SerializeField, Min(0.1f), Tooltip("Bán kính của vòng báo khi chưa phóng to.")] private float baseRadius = 3f;
        [SerializeField, InspectorName("Vòng báo (luôn hiện)")] private ParticleSystem ring;
        [SerializeField, InspectorName("Mũi tên rơi (ẩn khi giảm hiệu ứng)")] private ParticleSystem arrows;

        internal void Show(Vector3 center, float radius)
        {
            transform.position = center;
            transform.localScale = Vector3.one * (radius / baseRadius);
            gameObject.SetActive(true);
            Restart(ring);
            if (GraphicsEffectsSettings.ReduceEffects) arrows.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else Restart(arrows);
        }

        internal void Hide() => gameObject.SetActive(false);

        private static void Restart(ParticleSystem particles)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(true);
        }
    }
}
