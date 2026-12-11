using MrX.Pool;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Particles
{
    public class ParticlesManager : MonoBehaviour
    {
        protected Dictionary<GameObject, PoolComponent<ParticleSystem>> particlesPools = new Dictionary<GameObject, PoolComponent<ParticleSystem>>();

        protected virtual void Awake()
        {
            particlesPools = new Dictionary<GameObject, PoolComponent<ParticleSystem>>();
            StageController.RegisterParticlesManager(this);
        }

        private void OnEnable()
        {
            GraphicsEffectsSettings.Changed += RefreshEffects;
        }

        private void OnDisable()
        {
            GraphicsEffectsSettings.Changed -= RefreshEffects;
        }

        private void RefreshEffects()
        {
            if (GraphicsEffectsSettings.IsHigh) return;
            foreach (var pool in particlesPools.Values) pool?.DisableAllEntities();
        }

        public virtual void RegisterParticle(GameObject particlePrefab)
        {
            if (particlePrefab == null || particlesPools.ContainsKey(particlePrefab)) return;
            var pool = GraphicsEffectsSettings.IsHigh ? new PoolComponent<ParticleSystem>(particlePrefab.name, particlePrefab, 5) : null;
            particlesPools.Add(particlePrefab, pool);
        }

        public virtual ParticleSystem GetParticle(GameObject particlePrefab)
        {
            if (!GraphicsEffectsSettings.IsHigh || particlePrefab == null ||
                !particlesPools.TryGetValue(particlePrefab, out var pool)) return null;

            if (pool == null)
            {
                pool = new PoolComponent<ParticleSystem>(particlePrefab.name, particlePrefab, 5);
                particlesPools[particlePrefab] = pool;
            }
            return pool.GetEntity();
        }

        public T GetParticle<T>(GameObject particlePrefab) where T : Component => GetParticle(particlePrefab) as T;

        internal void PlayParticle(GameObject particlePrefab, Vector3 position)
        {
            var particle = GetParticle(particlePrefab);
            if (particle == null) return;
            particle.transform.position = position;
            particle.Play();
        }
    }
}
