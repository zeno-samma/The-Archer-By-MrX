using UnityEngine;
using UnityEngine.Rendering;

namespace MrX.Projectile
{
    internal sealed class ReducedProjectileBody
    {
        private static Material playerMaterial, enemyMaterial;
        private static Mesh bolt, cylinder, box;
        private readonly Transform body;
        private readonly Collider collider;
        private readonly Mesh mesh;
        private readonly bool ground;

        internal ReducedProjectileBody(GameObject projectile, bool ground, bool beam)
        {
            this.ground = ground;
            collider = projectile.GetComponent<Collider>() ?? projectile.GetComponentInChildren<Collider>(true);
            mesh = beam ? box ??= Resources.GetBuiltinResource<Mesh>("Cube.fbx")
                : ground ? cylinder ??= Resources.GetBuiltinResource<Mesh>("Cylinder.fbx")
                : bolt ??= CreateBoltMesh();
            var model = new GameObject("Reduced projectile body", typeof(MeshFilter), typeof(MeshRenderer));
            model.layer = projectile.layer;
            body = model.transform;
            body.SetParent(collider != null ? collider.transform : projectile.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = model.GetComponent<MeshRenderer>();
            if (playerMaterial == null) playerMaterial = Resources.Load<Material>("Reduced Projectile Body");
            if (enemyMaterial == null) enemyMaterial = Resources.Load<Material>("Reduced Enemy Projectile Body");
            renderer.sharedMaterial = projectile.layer == LayerMask.NameToLayer("Enemy Projectile")
                ? enemyMaterial : playerMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Mesh CreateBoltMesh()
        {
            var mesh = new Mesh { name = "Reduced projectile bolt" };
            mesh.vertices = new[]
            {
                Vector3.up * 0.5f, Vector3.down * 0.5f,
                Vector3.forward * 0.5f, Vector3.right * 0.5f,
                Vector3.back * 0.5f, Vector3.left * 0.5f,
            };
            mesh.triangles = new[]
            {
                0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2,
                1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5,
            };
            mesh.UploadMeshData(true);
            return mesh;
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
            if (mesh == bolt)
            {
                size.x = Mathf.Max(size.x, 0.20f);
                size.y = Mathf.Max(size.y, 0.20f);
                size.z = Mathf.Max(size.z, 0.20f);
            }
            Vector3 meshSize = mesh.bounds.size;
            body.localPosition = center;
            body.localScale = new Vector3(size.x / meshSize.x, size.y / meshSize.y, size.z / meshSize.z);
        }
    }
}
