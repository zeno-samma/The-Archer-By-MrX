using UnityEngine;
using UnityEngine.Rendering;

namespace MrX.Projectile
{
    internal sealed class ReducedProjectileBody
    {
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static Material material;
        private static Mesh sphere, cylinder, box;
        private readonly Transform body;
        private readonly Collider collider;
        private readonly Mesh mesh;
        private readonly bool ground;

        internal static bool HasModel(GameObject projectile)
        {
            foreach (var renderer in projectile.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || renderer is not (MeshRenderer or SkinnedMeshRenderer or SpriteRenderer)) continue;
                var branch = renderer.transform;
                while (branch != projectile.transform && branch.gameObject.activeSelf) branch = branch.parent;
                if (branch == projectile.transform) return true;
            }
            return false;
        }

        internal ReducedProjectileBody(GameObject projectile, bool ground, bool beam)
        {
            this.ground = ground;
            collider = projectile.GetComponent<Collider>() ?? projectile.GetComponentInChildren<Collider>(true);
            mesh = beam ? box ??= Resources.GetBuiltinResource<Mesh>("Cube.fbx")
                : ground ? cylinder ??= Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")
                : sphere ??= Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var model = new GameObject("Reduced projectile body", typeof(MeshFilter), typeof(MeshRenderer));
            model.layer = projectile.layer;
            body = model.transform;
            body.SetParent(collider != null ? collider.transform : projectile.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = model.GetComponent<MeshRenderer>();
            if (material == null) material = Resources.Load<Material>("Reduced Projectile Body");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var properties = new MaterialPropertyBlock();
            properties.SetColor(ColorId, projectile.layer == LayerMask.NameToLayer("Enemy Projectile")
                ? new Color32(255, 157, 86, 255)
                : new Color32(136, 236, 255, 255));
            renderer.SetPropertyBlock(properties);
        }

        internal void SetVisible(bool visible)
        {
            if (visible) RefreshDimensions();
            body.gameObject.SetActive(visible);
        }

        internal void RefreshDimensions()
        {
            Vector3 size;
            Vector3 center;
            switch (collider)
            {
                case SphereCollider sphereCollider:
                    size = Vector3.one * (2f * sphereCollider.radius);
                    center = sphereCollider.center;
                    break;
                case BoxCollider boxCollider:
                    size = boxCollider.size;
                    center = boxCollider.center;
                    break;
                case CapsuleCollider capsule:
                    size = Vector3.one * (2f * capsule.radius);
                    size[capsule.direction] = capsule.height;
                    center = capsule.center;
                    break;
                default:
                    size = Vector3.one * 0.35f;
                    center = Vector3.zero;
                    break;
            }
            if (ground) size.y = 0.055f;
            Vector3 meshSize = mesh.bounds.size;
            body.localPosition = center;
            body.localScale = new Vector3(size.x / meshSize.x, size.y / meshSize.y, size.z / meshSize.z);
        }
    }
}
