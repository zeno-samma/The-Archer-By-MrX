using MrX.Pool;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Particles
{
    public class ParticlesManager : MonoBehaviour
    {
        private const int DefaultPoolSize = 5;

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
            particlesPools.Add(particlePrefab, GraphicsEffectsSettings.IsHigh ? CreatePool(particlePrefab) : null);
        }

        private static PoolComponent<ParticleSystem> CreatePool(GameObject particlePrefab)
        {
            int limit = particlePrefab.TryGetComponent<ParticleDisablerBehavior>(out var disabler) ? disabler.MaxActiveCopies : 0;

            // The pool creates one copy more than its starting size.
            int startingSize = limit > 0 ? limit - 1 : DefaultPoolSize;
            return new PoolComponent<ParticleSystem>(particlePrefab.name, particlePrefab, startingSize) { MaxSize = limit };
        }

        public virtual ParticleSystem GetParticle(GameObject particlePrefab)
        {
            if (!GraphicsEffectsSettings.IsHigh || particlePrefab == null ||
                !particlesPools.TryGetValue(particlePrefab, out var pool)) return null;

            if (pool == null)
            {
                pool = CreatePool(particlePrefab);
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
