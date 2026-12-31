using System;
using System.Collections.Generic;
using MrX.Enemy;
using UnityEngine;

namespace MrX.Projectile
{
    /// <summary>
    /// A blade that flies a short way along the ground and passes through enemies. The owner deals the damage.
    /// It can also travel with a dashing hero, where it only shows how wide the dash hits.
    /// </summary>
    public sealed class BladeWave : MonoBehaviour
    {
        private const float HitHeight = 1.1f;
        private const float HitThickness = 0.35f;
        private const float MinRange = 0.6f;
        private const float GrowTime = 0.08f;

        [SerializeField, Min(0.1f), Tooltip("Bề rộng gây sát thương (m). Giữ bằng bề rộng của hình vẽ.")] private float width = 3f;
        [SerializeField, Min(1f), Tooltip("Tốc độ bay (m/giây).")] private float speed = 20f;
        [SerializeField, Min(0.02f), Tooltip("Thời gian mờ dần ở cuối đường bay (giây).")] private float fadeTime = 0.12f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Cỡ lúc vừa chém so với cỡ đầy đủ.")] private float startSize = 0.55f;
        [SerializeField, Tooltip("Lưỡi đao trước, rồi tới các bóng mờ phía sau.")] private SpriteRenderer[] sprites;
        [SerializeField, Min(0f), Tooltip("Khoảng cách giữa các bóng mờ (m).")] private float echoGap = 0.7f;

        private readonly List<EnemyBehavior> struck = new List<EnemyBehavior>();
        private readonly List<EnemyBehavior> found = new List<EnemyBehavior>();
        private Color[] colors;
        private Action<List<EnemyBehavior>> onHit;
        private Transform owner;
        private Vector3 origin, direction;
        private float size, range, travelled, age, followTime, fade;
        private bool stopsAtFirst;

        public float Width => width;

        /// <summary>Enemies this blade does not hit again.</summary>
        internal List<EnemyBehavior> Struck => struck;

        internal static BladeWave Take(BladeWave prefab, List<BladeWave> pool)
        {
            foreach (var blade in pool)
                if (!blade.gameObject.activeSelf) return blade;

            var created = Instantiate(prefab);
            created.gameObject.SetActive(false);
            pool.Add(created);
            return created;
        }

        /// <summary>Flies from the origin and stops at walls, or at the first enemy when asked to. The callback gets each enemy once.</summary>
        internal void Launch(Vector3 from, Vector3 towards, float distance, float scale, Action<List<EnemyBehavior>> hit, bool stopAtFirst = false)
        {
            stopsAtFirst = stopAtFirst;
            origin = from;
            direction = towards;
            range = Mathf.Max(MinRange, HeroStrikes.GetClearDistance(from, towards, distance));
            onHit = hit;
            owner = null;
            Show(scale);
        }

        /// <summary>Moves with the owner for the given time, without hitting anything.</summary>
        internal void Follow(Transform leader, float time, float scale)
        {
            owner = leader;
            origin = leader.position;
            followTime = time;
            onHit = null;
            Show(scale);
        }

        internal void Cancel()
        {
            onHit = null;
            owner = null;
            struck.Clear();
            gameObject.SetActive(false);
        }

        private void Awake()
        {
            colors = new Color[sprites.Length];
            for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;
        }

        private void Show(float scale)
        {
            size = scale;
            travelled = age = 0f;
            fade = 1f;
            struck.Clear();
            gameObject.SetActive(true);
            Place();
        }

        private void Update()
        {
            age += Time.deltaTime;
            bool flying = owner != null ? age < followTime : travelled < range;
            if (!flying) fade -= Time.deltaTime / fadeTime;
            else if (owner == null) Fly();

            // A kill can end the run, which puts this blade away.
            if (!gameObject.activeSelf) return;
            if (fade <= 0f) Cancel();
            else Place();
        }

        private void Fly()
        {
            float step = Mathf.Min(speed * Time.deltaTime, range - travelled);
            var middle = origin + direction * (travelled + step * 0.5f) + Vector3.up * HitHeight;
            travelled += step;

            HeroStrikes.CollectBox(middle, new Vector3(width * size * 0.5f, HitHeight, step * 0.5f + HitThickness),
                Quaternion.LookRotation(direction), found);
            found.RemoveAll(struck.Contains);
            if (found.Count == 0) return;
            if (stopsAtFirst)
            {
                if (found.Count > 1) found.RemoveRange(1, found.Count - 1);
                range = travelled;
            }
            struck.AddRange(found);
            onHit?.Invoke(found);
        }

        private void Place()
        {
            if (owner != null)
            {
                direction = owner.forward;
                travelled = (owner.position - origin).magnitude;
                transform.position = owner.position;
            }
            else transform.position = origin + direction * travelled;

            transform.rotation = Quaternion.LookRotation(direction);
            transform.localScale = Vector3.one * (size * Mathf.Lerp(startSize, 1f, age / GrowTime));
            for (int i = 0; i < sprites.Length; i++)
            {
                var spot = sprites[i].transform.localPosition;
                spot.z = -Mathf.Min(echoGap * i, travelled) / size;
                sprites[i].transform.localPosition = spot;
                var color = colors[i];
                color.a *= Mathf.Clamp01(fade);
                sprites[i].color = color;
            }
        }
    }
}
