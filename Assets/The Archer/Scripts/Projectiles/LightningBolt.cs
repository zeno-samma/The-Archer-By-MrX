using System.Collections.Generic;
using UnityEngine;

namespace MrX.Projectile
{
    /// <summary>One flash of lightning from the sky to the ground. Visual only.</summary>
    public sealed class LightningBolt : MonoBehaviour
    {
        [SerializeField, Tooltip("Các lớp của tia, vẽ cùng một đường.")] private LineRenderer[] lines;
        [SerializeField, Min(0.05f)] private float lifetime = 0.32f;
        [SerializeField, Min(1f)] private float height = 9f;
        [SerializeField, Min(0f)] private float jitter = 0.55f;
        [SerializeField, Range(3, 16)] private int points = 9;

        private float[] widths;
        private float elapsed;

        internal static LightningBolt Take(LightningBolt prefab, List<LightningBolt> pool)
        {
            foreach (var bolt in pool)
                if (!bolt.gameObject.activeSelf) return bolt;

            var created = Instantiate(prefab);
            created.gameObject.SetActive(false);
            pool.Add(created);
            return created;
        }

        internal void Strike(Vector3 ground)
        {
            if (widths == null)
            {
                widths = new float[lines.Length];
                for (int i = 0; i < lines.Length; i++) widths[i] = lines[i].widthMultiplier;
            }

            transform.position = ground;
            elapsed = 0f;
            var top = ground + new Vector3(Random.Range(-1.2f, 1.2f), height, 0f);
            foreach (var line in lines) line.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f);
                var point = Vector3.Lerp(top, ground, t);
                if (i > 0 && i < points - 1) point += new Vector3(Random.Range(-jitter, jitter), 0f, Random.Range(-jitter, jitter));
                foreach (var line in lines) line.SetPosition(i, point);
            }
            Fade(1f);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= lifetime)
            {
                gameObject.SetActive(false);
                return;
            }
            Fade(1f - Mathf.Clamp01((elapsed / lifetime - 0.5f) * 2f));
        }

        private void Fade(float amount)
        {
            for (int i = 0; i < lines.Length; i++) lines[i].widthMultiplier = widths[i] * amount;
        }
    }
}
