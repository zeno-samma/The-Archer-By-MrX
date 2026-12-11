using System.Collections.Generic;
using MrX.Projectile;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrX.Enemy
{
    public sealed class MageSoulFireProjectile : SimpleProjectile
    {
        private const int RingSides = 8;
        private Transform flame;
        private Mesh flameMesh;
        private Material coreMaterial;
        private Material flameMaterial;

        internal SkeletonEnemyBehavior Owner { get; set; }

        public override void ResetOverrides()
        {
            base.ResetOverrides();
            Owner = null;
        }

        protected override void RefreshProjectileGraphics()
        {
            base.RefreshProjectileGraphics();
            bool showFlame = GraphicsEffectsSettings.IsHigh;
            if (showFlame && flame == null) CreateFlameVisual();
            if (flame != null) flame.gameObject.SetActive(showFlame);
        }

        private void CreateFlameVisual()
        {
            var shader = FindVisualShader();
            if (shader == null) return;

            coreMaterial = CreateMaterial(shader, new Color(1f, 0.84f, 1f));
            flameMaterial = CreateMaterial(shader, new Color(0.50f, 0.055f, 0.92f));
            flameMesh = CreateFlameMesh();
            var body = new GameObject("Hỏa Hồn body");
            flame = body.transform;
            flame.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = flameMesh;
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { coreMaterial, flameMaterial };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        protected override DamageType GetDamageType() => DamageType.Burning;

        protected override void Update()
        {
            if (IsLaunched && GraphicsEffectsSettings.IsHigh && flame != null)
            {
                float flicker = Mathf.Sin((Time.time - launchTime) * 19f);
                flame.localRotation = Quaternion.Euler(0f, 0f, flicker * 9f);
                flame.localScale = new Vector3(1f, 1f, 1f + 0.06f * flicker);
            }

            base.Update();
        }

        private void OnDestroy()
        {
            Destroy(flameMesh);
            Destroy(coreMaterial);
            Destroy(flameMaterial);
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            return material;
        }

        internal static Shader FindVisualShader() => Shader.Find("Universal Render Pipeline/Unlit") ??
            Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");

        internal static Mesh CreateFlameMesh()
        {
            var vertices = new List<Vector3>(168);
            var coreFaces = new List<int>(12);
            var flameFaces = new List<int>(840);
            AppendFlameTongue(vertices, flameFaces,
                new[] { new Vector3(0f, 0f, 0.46f), new Vector3(0f, 0f, 0.24f),
                    new Vector3(0f, 0f, -0.08f), new Vector3(0.04f, 0f, -0.42f),
                    new Vector3(-0.07f, 0.035f, -0.83f), new Vector3(-0.24f, 0.08f, -1.27f) },
                new[] { new Vector2(0.10f, 0.09f), new Vector2(0.33f, 0.24f),
                    new Vector2(0.40f, 0.28f), new Vector2(0.28f, 0.18f), new Vector2(0.13f, 0.10f), Vector2.zero });

            for (int side = -1; side <= 1; side += 2)
            {
                AppendFlameTongue(vertices, flameFaces,
                    new[] { new Vector3(side * 0.19f, 0.03f, -0.18f), new Vector3(side * 0.40f, 0.06f, -0.06f),
                        new Vector3(side * 0.52f, 0.09f, 0.17f), new Vector3(side * 0.49f, 0.15f, 0.39f),
                        new Vector3(side * 0.33f, 0.21f, 0.58f) },
                    new[] { new Vector2(0.14f, 0.12f), new Vector2(0.13f, 0.14f),
                        new Vector2(0.10f, 0.12f), new Vector2(0.065f, 0.07f), Vector2.zero });

                int eye = vertices.Count;
                vertices.Add(new Vector3(side * 0.075f, 0.275f, 0.22f));
                vertices.Add(new Vector3(side * 0.30f, 0.24f, 0.33f));
                vertices.Add(new Vector3(side * 0.255f, 0.28f, 0.17f));
                vertices.Add(new Vector3(side * 0.13f, 0.31f, 0.12f));
                AddFace(coreFaces, eye, eye + 1, eye + 2);
                AddFace(coreFaces, eye, eye + 2, eye + 3);
            }
            AppendFlameTongue(vertices, flameFaces,
                new[] { new Vector3(0.13f, 0.015f, -0.30f), new Vector3(0.32f, 0.024f, -0.50f),
                    new Vector3(0.41f, 0.05f, -0.80f), new Vector3(0.30f, 0.10f, -1.03f) },
                new[] { new Vector2(0.10f, 0.09f), new Vector2(0.09f, 0.09f),
                    new Vector2(0.05f, 0.05f), Vector2.zero });

            var mesh = new Mesh { name = "Hỏa Hồn demon flame", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(coreFaces, 0);
            mesh.SetTriangles(flameFaces, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendFlameTongue(List<Vector3> vertices, List<int> faces, Vector3[] spine, Vector2[] sizes)
        {
            int start = vertices.Count;
            for (int ring = 0; ring < spine.Length; ring++)
            {
                var axis = spine[Mathf.Min(ring + 1, spine.Length - 1)] - spine[Mathf.Max(ring - 1, 0)];
                var across = Vector3.Cross(Vector3.up, axis).normalized;
                var up = Vector3.Cross(axis.normalized, across);
                for (int i = 0; i < RingSides; i++)
                {
                    float angle = i * (2f * Mathf.PI / RingSides);
                    var offset = across * (Mathf.Cos(angle) * sizes[ring].x) +
                                 up * (Mathf.Sin(angle) * sizes[ring].y);
                    vertices.Add(spine[ring] + offset);
                    if (ring == 0) continue;
                    int previous = start + (ring - 1) * RingSides;
                    int next = (i + 1) % RingSides;
                    AddFace(faces, previous + i, previous + RingSides + i, previous + next);
                    AddFace(faces, previous + next, previous + RingSides + i, previous + RingSides + next);
                }
            }
            for (int i = 2; i < RingSides; i++)
                AddFace(faces, start, start + i, start + i - 1);
        }

        private static void AddFace(List<int> faces, int a, int b, int c)
        {
            faces.Add(a);
            faces.Add(b);
            faces.Add(c);
        }
    }
}
