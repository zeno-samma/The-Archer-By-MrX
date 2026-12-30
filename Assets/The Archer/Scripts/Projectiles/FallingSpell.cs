using System;
using System.Collections.Generic;
using MrX.Enemy;
using UnityEngine;

namespace MrX.Projectile
{
    /// <summary>The visible body of a spell that drops on one enemy and follows it down. The owner deals the damage.</summary>
    public sealed class FallingSpell : MonoBehaviour
    {
        [SerializeField, Tooltip("Vị trí xuất hiện so với mục tiêu.")] private Vector3 startOffset = new Vector3(-0.5f, 6f, 0f);
        [SerializeField, Tooltip("Phần rơi xuống.")] private Transform body;
        [SerializeField, Tooltip("Vòng báo dưới chân mục tiêu. Có thể để trống.")] private Transform groundMarker;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Tooltip("Độ xoay mỗi giây khi rơi.")] private Vector3 spin;

        private EnemyBehavior target;
        private Vector3 ground;
        private float duration, elapsed, delay;
        private Action<Vector3> landed;

        internal static FallingSpell Take(FallingSpell prefab, List<FallingSpell> pool)
        {
            foreach (var spell in pool)
                if (!spell.gameObject.activeSelf) return spell;

            var created = Instantiate(prefab);
            created.gameObject.SetActive(false);
            pool.Add(created);
            return created;
        }

        internal void Fall(EnemyBehavior enemy, float fallTime, Action<Vector3> onLanded, float startDelay = 0f)
        {
            target = enemy;
            ground = enemy.Position;
            duration = Mathf.Max(0.02f, fallTime);
            delay = startDelay;
            elapsed = 0f;
            landed = onLanded;
            Place(0f);
            body.gameObject.SetActive(delay <= 0f);
            gameObject.SetActive(true);
            if (trail != null) trail.Clear();
        }

        internal void Cancel()
        {
            landed = null;
            target = null;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (target != null && target.gameObject.activeSelf && target.IsAlive) ground = target.Position;
            if (delay > 0f)
            {
                delay -= Time.deltaTime;
                Place(0f);
                if (delay > 0f) return;
                body.gameObject.SetActive(true);
                if (trail != null) trail.Clear();
            }

            elapsed += Time.deltaTime;
            Place(elapsed / duration);
            if (spin != Vector3.zero) body.Rotate(spin * Time.deltaTime, Space.Self);
            if (elapsed < duration) return;

            var callback = landed;
            Cancel();
            callback?.Invoke(ground);
        }

        private void Place(float progress)
        {
            float t = Mathf.Clamp01(progress);
            body.position = ground + startOffset * (1f - t * t);
            if (groundMarker != null) groundMarker.position = ground + Vector3.up * 0.05f;
        }
    }
}
