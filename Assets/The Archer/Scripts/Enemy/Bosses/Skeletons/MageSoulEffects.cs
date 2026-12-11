using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MrX.Enemy
{
    internal sealed class MageSoulEffects : IDisposable
    {
        private readonly Transform parent;
        private readonly GameObject skullModel;
        private readonly Material soul;
        private readonly Material ringLink;
        private Material soulCore;
        private Material fireCore;
        private Material fireShell;
        private Mesh fireMesh;
        private readonly Dictionary<Transform, GameObject> fireCharges = new(2);

        public MageSoulEffects(Transform parent, GameObject skullModel)
        {
            this.parent = parent;
            this.skullModel = skullModel;
            soul = CreateUnlit(new Color(0.16f, 0.92f, 1f));
            ringLink = CreateUnlit(new Color(0.61f, 0.32f, 0.82f));
        }

        public Transform CreateTravelOrb(Vector3 origin)
        {
            var orb = new GameObject("Tráo Hồn – travelling soul");
            orb.transform.SetParent(parent, false);
            orb.transform.position = origin;
            AddOrbSphere(orb.transform, Vector3.zero, 0.48f, soul);
            if (GraphicsEffectsSettings.ReduceEffects) return orb.transform;

            soulCore ??= CreateUnlit(new Color(0.85f, 1f, 1f));
            AddOrbSphere(orb.transform, Vector3.up * 0.16f, 0.30f, soulCore);
            var trail = orb.AddComponent<TrailRenderer>();
            trail.sharedMaterial = soul;
            trail.widthMultiplier = 0.28f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.time = 0.23f;
            trail.minVertexDistance = 0.045f;
            trail.numCapVertices = 3;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            return orb.transform;
        }

        public Ring CreateRing(Vector3 center, Rect arena) => new(parent, center, arena, skullModel, ringLink);

        public void SetFireCharge(Transform muzzle, float strength)
        {
            if (muzzle == null) return;
            if (GraphicsEffectsSettings.ReduceEffects)
            {
                if (fireCharges.TryGetValue(muzzle, out var previousCharge) && previousCharge != null)
                    previousCharge.SetActive(false);
                return;
            }

            if (!fireCharges.TryGetValue(muzzle, out var fireCharge) || fireCharge == null)
            {
                fireCore ??= CreateUnlit(new Color(0.93f, 0.57f, 1f));
                fireShell ??= CreateUnlit(new Color(0.66f, 0.11f, 0.96f));
                fireMesh ??= MageSoulFireProjectile.CreateFlameMesh();
                fireCharge = new GameObject("Hỏa Hồn – gathering flame");
                fireCharge.transform.SetParent(muzzle, false);
                fireCharge.AddComponent<MeshFilter>().sharedMesh = fireMesh;
                var renderer = fireCharge.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { fireCore, fireShell };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                fireCharges[muzzle] = fireCharge;
            }

            var flame = fireCharge.transform;
            flame.localPosition = Vector3.up * Mathf.Lerp(0.15f, 0.70f, strength);
            flame.localRotation = Quaternion.Euler(0f, Time.time * 170f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
            flame.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.83f, strength);
            if (!fireCharge.activeSelf) fireCharge.SetActive(true);
        }

        public void HideFireCharge()
        {
            foreach (var fireCharge in fireCharges.Values)
                if (fireCharge != null) fireCharge.SetActive(false);
        }

        public void Dispose()
        {
            foreach (var fireCharge in fireCharges.Values)
                if (fireCharge != null) Object.Destroy(fireCharge);
            fireCharges.Clear();
            Object.Destroy(soul);
            Object.Destroy(soulCore);
            Object.Destroy(ringLink);
            Object.Destroy(fireCore);
            Object.Destroy(fireShell);
            Object.Destroy(fireMesh);
        }

        private static void AddOrbSphere(Transform parent, Vector3 localPosition, float scale, Material material)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = localPosition;
            sphere.transform.localScale = Vector3.one * scale;
            var collider = sphere.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            var renderer = sphere.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Material CreateUnlit(Color color)
        {
            var material = new Material(MageSoulFireProjectile.FindVisualShader());
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            return material;
        }

        internal sealed class Ring : IDisposable
        {
            private const int SkullCount = 20;
            private const int LinkVertices = 81;
            private const int MaxClippedArcs = 5;
            private const float Height = 0.43f;
            private const float LinkWidth = 0.11f;
            private readonly GameObject root;
            private readonly GameObject skullModel;
            private readonly Transform[] skulls = new Transform[SkullCount];
            private readonly LineRenderer[] links = new LineRenderer[MaxClippedArcs];
            private readonly List<Vector3> segment = new(LinkVertices + 1);
            private readonly Rect arena;
            private float skullScale;

            public bool ReachedWall { get; private set; }

            public Ring(Transform parent, Vector3 center, Rect arena, GameObject model, Material material)
            {
                this.arena = arena;
                skullModel = model;
                root = new GameObject("Vòng Tang – open skull ring");
                root.transform.SetParent(parent, false);
                root.transform.position = center;
                for (int i = 0; i < links.Length; i++)
                {
                    var strand = new GameObject($"Vòng Tang arc {i + 1}");
                    strand.transform.SetParent(root.transform, false);
                    var line = strand.AddComponent<LineRenderer>();
                    line.useWorldSpace = false;
                    line.sharedMaterial = material;
                    line.widthMultiplier = LinkWidth;
                    line.numCapVertices = 3;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    links[i] = line;
                }
            }

            public void Draw(float radius, float gapCenter, float gapHalf)
            {
                float first = gapCenter + gapHalf;
                float arc = 360f - gapHalf * 2f;
                if (GraphicsEffectsSettings.IsHigh) DrawSkulls(radius, first, arc);
                else HideSkulls();
                DrawLinks(radius, first, arc);
            }

            private void DrawSkulls(float radius, float first, float arc)
            {
                if (skullModel == null) return;
                skullScale = Mathf.Lerp(0.49f, 0.78f, Mathf.InverseLerp(2.1f, 6.8f, radius));
                for (int i = 0; i < skulls.Length; i++)
                {
                    var skull = skulls[i];
                    if (skull == null)
                    {
                        skull = Object.Instantiate(skullModel, root.transform, false).transform;
                        skulls[i] = skull;
                        foreach (var renderer in skull.GetComponentsInChildren<Renderer>())
                            renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    float angle = first + arc * i / (skulls.Length - 1);
                    var direction = AtAngle(angle);
                    var position = direction * radius;
                    float clearance = skullScale * 0.43f;
                    bool withinWalls = position.x - clearance >= arena.xMin && position.x + clearance <= arena.xMax &&
                        position.z - clearance >= arena.yMin && position.z + clearance <= arena.yMax;
                    if (skull.gameObject.activeSelf != withinWalls) skull.gameObject.SetActive(withinWalls);
                    if (!withinWalls) continue;
                    skull.SetLocalPositionAndRotation(position + Vector3.up * Height, Quaternion.LookRotation(direction));
                    skull.localScale = Vector3.one * skullScale;
                }
            }

            private void HideSkulls()
            {
                foreach (var skull in skulls)
                    if (skull != null && skull.gameObject.activeSelf) skull.gameObject.SetActive(false);
            }

            public void Dissolve(float progress)
            {
                if (GraphicsEffectsSettings.IsHigh)
                {
                    foreach (var skull in skulls)
                        if (skull != null) skull.localScale = Vector3.one * (skullScale * (1f - progress));
                }
                else HideSkulls();
                foreach (var line in links) line.widthMultiplier = LinkWidth * (1f - progress);
            }

            private void DrawLinks(float radius, float firstAngle, float sweep)
            {
                int linkIndex = 0;
                segment.Clear();
                var lift = Vector3.up * (Height + 0.12f);
                var previous = AtAngle(firstAngle) * radius + lift;
                for (int i = 1; i < LinkVertices; i++)
                {
                    var current = AtAngle(firstAngle + sweep * i / (LinkVertices - 1)) * radius + lift;
                    var step = current - previous;
                    float enter = 0f;
                    float exit = 1f;
                    bool visible = ClipAxis(previous.x, step.x, arena.xMin, arena.xMax, ref enter, ref exit) &&
                        ClipAxis(previous.z, step.z, arena.yMin, arena.yMax, ref enter, ref exit);
                    if (visible)
                    {
                        if (enter > 0f || exit < 1f) ReachedWall = true;
                        if (segment.Count == 0) segment.Add(previous + step * enter);
                        segment.Add(previous + step * exit);
                    }
                    if (!visible || exit < 1f) FlushSegment(ref linkIndex);
                    previous = current;
                }
                FlushSegment(ref linkIndex);
                for (int i = linkIndex; i < links.Length; i++) links[i].enabled = false;
            }

            private void FlushSegment(ref int linkIndex)
            {
                if (segment.Count > 1 && linkIndex < links.Length)
                {
                    var line = links[linkIndex++];
                    line.positionCount = segment.Count;
                    for (int i = 0; i < segment.Count; i++) line.SetPosition(i, segment[i]);
                    line.enabled = true;
                }
                segment.Clear();
            }

            private static bool ClipAxis(float start, float step, float min, float max, ref float enter, ref float exit)
            {
                if (Mathf.Abs(step) < 0.0001f) return start >= min && start <= max;
                float from = (min - start) / step;
                float to = (max - start) / step;
                enter = Mathf.Max(enter, Mathf.Min(from, to));
                exit = Mathf.Min(exit, Mathf.Max(from, to));
                return enter <= exit;
            }

            private static Vector3 AtAngle(float angle)
            {
                float radians = angle * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
            }

            public void Dispose()
            {
                if (root != null) Object.Destroy(root);
            }
        }
    }
}
