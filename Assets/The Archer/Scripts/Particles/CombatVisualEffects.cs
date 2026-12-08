using System.Collections.Generic;
using MrX.Projectile;
using UnityEngine;

namespace MrX.Particles
{
    internal sealed class CombatVisualEffects
    {
        private readonly List<(Renderer renderer, bool wasHidden)> renderers = new();
        private readonly List<(ParticleSystem system, bool wasEmitting)> particles = new();
        private readonly List<(TrailRenderer trail, bool wasEmitting)> trails = new();
        private readonly List<(Light light, bool wasEnabled)> lights = new();
        private bool reduced;

        internal CombatVisualEffects(GameObject owner, bool hideModels = false, Transform warning = null)
        {
            bool IsCosmetic(Component component)
            {
                if (warning != null && component.transform.IsChildOf(warning)) return false;
                if (!hideModels) return true;
                var projectile = component.GetComponentInParent<AbstractProjectile>(true);
                return projectile == null || projectile.gameObject == owner;
            }

            foreach (var renderer in owner.GetComponentsInChildren<Renderer>(true))
            {
                if ((hideModels || renderer is ParticleSystemRenderer or TrailRenderer or LineRenderer) && IsCosmetic(renderer))
                    renderers.Add((renderer, false));
            }
            foreach (var system in owner.GetComponentsInChildren<ParticleSystem>(true))
                if (IsCosmetic(system)) particles.Add((system, false));
            foreach (var trail in owner.GetComponentsInChildren<TrailRenderer>(true))
                if (IsCosmetic(trail)) trails.Add((trail, false));
            foreach (var light in owner.GetComponentsInChildren<Light>(true))
                if (IsCosmetic(light)) lights.Add((light, false));
        }

        internal void SetReduced(bool value)
        {
            if (reduced == value) return;
            reduced = value;

            for (int i = 0; i < renderers.Count; i++)
            {
                var (renderer, wasHidden) = renderers[i];
                if (renderer == null) continue;
                if (value) renderers[i] = (renderer, renderer.forceRenderingOff);
                renderer.forceRenderingOff = value || wasHidden;
            }
            for (int i = 0; i < trails.Count; i++)
            {
                var (trail, wasEmitting) = trails[i];
                if (trail == null) continue;
                if (value) trails[i] = (trail, trail.emitting);
                trail.Clear();
                trail.emitting = !value && wasEmitting;
            }
            for (int i = 0; i < particles.Count; i++)
            {
                var (system, wasEmitting) = particles[i];
                if (system == null) continue;
                var emission = system.emission;
                if (value) particles[i] = (system, emission.enabled);
                emission.enabled = !value && wasEmitting;
                if (value) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (system.gameObject.activeInHierarchy && system.main.loop && (wasEmitting || system.main.playOnAwake))
                    system.Play(false);
            }
            for (int i = 0; i < lights.Count; i++)
            {
                var (light, wasEnabled) = lights[i];
                if (light == null) continue;
                if (value) lights[i] = (light, light.enabled);
                light.enabled = !value && wasEnabled;
            }
        }
    }
}
