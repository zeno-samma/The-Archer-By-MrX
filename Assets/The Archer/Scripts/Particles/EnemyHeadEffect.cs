using MrX.Enemy;
using UnityEngine;

namespace MrX.Particles
{
    /// <summary>Keeps an effect above one enemy's head until the time runs out or the enemy dies.</summary>
    public sealed class EnemyHeadEffect : MonoBehaviour
    {
        [SerializeField, Tooltip("Khoảng cách từ đỉnh đầu quái (m).")] private float height = 0.35f;

        private EnemyBehavior enemy;
        private float endTime;

        internal void Follow(EnemyBehavior target, float duration)
        {
            enemy = target;
            endTime = Time.time + duration;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (enemy == null || Time.time >= endTime || !HeroStrikes.CanHit(enemy)) gameObject.SetActive(false);
            else transform.position = enemy.HeadPosition + Vector3.up * height;
        }

        private void OnDisable() => enemy = null;
    }
}
