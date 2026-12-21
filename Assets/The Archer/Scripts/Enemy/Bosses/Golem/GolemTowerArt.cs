using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrX.Enemy
{
    // One world-space draw for the whole encounter. Geometry follows the combat clock and hit shapes.
    internal sealed class GolemTowerArt : System.IDisposable
    {
        const float Tau = Mathf.PI * 2f;
        const float Floor = .085f;
        readonly List<Vector3> vertices = new List<Vector3>(24576);
        readonly List<Color32> colors = new List<Color32>(24576);
        readonly List<int> indices = new List<int>(36864);
        readonly Mesh mesh;
        readonly MeshRenderer view;
        readonly Material ink;
        float time;
        bool high;

        static readonly Color32 stone = Tint(0x14122c), basalt = Tint(0x352551), wine = Tint(0x730d31);
        static readonly Color32 red = Tint(0xfb2542), fire = Tint(0xff6613), gold = Tint(0xffc225);
        static readonly Color32 light = Tint(0xfff8be), jade = Tint(0x00e9a6), mint = Tint(0xacfff4);
        static readonly Color32 deep = Tint(0x035462), sea = Tint(0x029f96);

        static Color32 Tint(int hex)
        {
            Color c = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        static Color32 Fade(Color32 c, float amount)
        {
            c.a = (byte)(Mathf.Clamp01(amount) * 255f);
            return c;
        }

        static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        static Vector3 Left(Vector3 n) => new Vector3(-n.z, 0, n.x);
        static Vector3 OnFloor(Vector3 v) => new Vector3(Mathf.Clamp(v.x,-6.5f,6.5f),v.y,Mathf.Clamp(v.z,-13f,13f));

        public GolemTowerArt()
        {
            var go = new GameObject("Ancient Golem • Obsidian") { hideFlags = HideFlags.HideAndDontSave };
            mesh = new Mesh { name = go.name, hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            ink = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit"))
                { hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = ink;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.sortingOrder = 2;
            view.enabled = false;
        }

        public void Begin(float clock)
        {
            time = clock;
            high = GraphicsEffectsSettings.IsHigh;
            vertices.Clear();
            colors.Clear();
            indices.Clear();
        }

        public void End()
        {
            if (!view) return;
            view.enabled = vertices.Count > 0;
            if (!view.enabled) return;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        public void Dispose()
        {
            if (view) { view.enabled = false; Object.Destroy(view.gameObject); }
            if (mesh) Object.Destroy(mesh);
            if (ink) Object.Destroy(ink);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 start, Color32 end)
        {
            int i = vertices.Count;
            vertices.Add(OnFloor(a)); vertices.Add(OnFloor(b)); vertices.Add(OnFloor(c)); vertices.Add(OnFloor(d));
            colors.Add(start); colors.Add(start); colors.Add(end); colors.Add(end);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        void Strip(Vector3 a, Vector3 b, Vector3 w, Color32 c) => Quad(a-w, b-w, b+w, a+w, c, c);
        void Gem(Vector3 p, Vector3 x, Vector3 z, Color32 a, Color32 b) => Quad(p+x, p+z, p-x, p-z, a, b);

        void Ring(Vector3 p, float inner, float outer, Color32 a, Color32 b, float start=0, float arc=Tau)
        {
            if (arc <= 0f || outer <= 0f) return;
            float step = arc / Mathf.Clamp(Mathf.CeilToInt(arc * (high ? 7f : 4f)), 1, 48);
            var prev = Dir(start);
            for (float x = step; x < arc + .5f * step; x += step)
            {
                var n = Dir(start+x);
                Quad(p+inner*prev, p+inner*n, p+outer*n, p+outer*prev, a, b);
                prev = n;
            }
        }

        // Obsidian faces split by an incandescent vein. Keep the base at the real impact point.
        void Shard(Vector3 p, Vector3 w, Vector3 tip, float alpha)
        {
            var ridge = p + tip * .69f;
            var peak = p + tip;
            var a = p + w + tip * .48f;
            var b = p - w * .83f + tip * .36f;
            Quad(p, p+w*.68f, a, ridge, Fade(wine,alpha), Fade(stone,alpha));
            Quad(p-w*.56f, p, ridge, b, Fade(stone,alpha), Fade(basalt,alpha));
            Quad(b, ridge, a, peak, Fade(fire,alpha), Fade(gold,alpha));
            Quad(b, ridge, peak, peak, Fade(gold,alpha), Fade(light,alpha));
            Quad(p, p, ridge+w*.11f, ridge-w*.11f, Fade(red,alpha), Fade(light,alpha));
        }

        // The fixed outline is the strike radius. Moving teeth count down to impact.
        public void Disc(Vector3 center, float radius, float progress, bool live)
        {
            if (radius <= 0) return;
            center.y = Floor;
            float t = Mathf.Clamp01(progress);
            float opacity = live ? 1f-t : 1f;
            Ring(center, 0f, radius, Fade(live ? light : wine, .8f*opacity), Fade(live ? fire : red, .76f*opacity));
            Ring(center, .9f*radius, radius, Fade(fire,opacity), Fade(light,opacity));
            float sweep = radius * (live ? .92f - .75f*opacity*opacity : .82f-.46f*t);
            Ring(center, sweep-.055f*radius, sweep, Fade(gold,opacity), Fade(light,opacity));
            if (!high) return;
            for (int i = 0; i < 8; ++i)
            {
                Vector3 n = Dir(i*Tau/8f + (live ? 0 : t*.54f));
                Vector3 w = Left(n);
                if (!live)
                {
                    var hub = center+n*(radius*.81f);
                    Gem(hub, n*(radius*.18f), w*(radius*.14f), wine, stone);
                    Gem(hub, n*(radius*.14f), w*(radius*.096f), light, fire);
                    Gem(center+n*sweep, n*(radius*.1f), w*(radius*.055f), gold, light);
                }
                else
                {
                    var pos = center+n*(radius*(.36f+.38f*t));
                    Strip(center, pos, w*(radius*.033f*opacity), Fade(light,opacity));
                    float h = (i%2 == 0 ? .96f : .51f) * radius * opacity;
                    Shard(pos, w*(radius*.18f), Vector3.up*h+n*(radius*.18f), opacity);
                    var chip = pos + Vector3.up*(3f*t*opacity*radius);
                    Gem(chip, n*(.14f*radius), w*(.071f*radius), Fade(gold,opacity), Fade(light,opacity));
                }
            }
            if (!live)
            {
                // A faceted falling sun and tapering contrail, only on the last beat.
                float u = Mathf.Clamp01((t-.56f)/.44f);
                var p = center + Vector3.up*((1f-u*u)*3.2f);
                var x = Vector3.right*(radius*.31f*u);
                var y = (Vector3.forward+Vector3.up)*(.24f*radius*u);
                Quad(p-x, p+x, p+Vector3.up*2.2f+x*.2f, p+Vector3.up*2.2f-x*.2f, Fade(fire,u), Fade(red,0));
                Gem(p, x, y, light, fire);
                Gem(p, x*.73f, y*.73f, wine, stone);
                Gem(p, x*.44f, y*.44f, gold, light);
            }
        }

        public void Band(Vector3 from, Vector3 to, float halfWidth, float progress, bool live)
        {
            from.y = to.y = Floor;
            float length = (to-from).magnitude;
            if (length <= .01f || halfWidth <= 0f) return;
            var n = (to-from)/length;
            var w = Left(n)*halfWidth;
            float t = Mathf.Clamp01(progress), opacity = live ? 1f-t : 1f;
            Strip(from, to, w, Fade(wine, .8f*opacity));
            var edge = Fade(live ? gold : red, opacity);
            Strip(from+w*.93f, to+w*.93f, w*.07f, edge);
            Strip(from-w*.93f, to-w*.93f, w*.07f, edge);
            if (!high)
            {
                Strip(from, to, w*(live ? .65f : .08f+.23f*t), Fade(live ? light : fire, opacity));
                return;
            }
            // Both endpoints close the footprint. Seeded bends stay still while the fissure ignites.
            var cap = n*Mathf.Min(length*.05f, .04f);
            Strip(from-w+cap, from+w+cap, cap, edge);
            Strip(to-w-cap, to+w-cap, cap, edge);
            int count = Mathf.Clamp(Mathf.CeilToInt(length/.57f), 2, 36);
            var prev = from;
            for (int i = 1; i <= count; ++i)
            {
                float f = i/(float)count;
                float bend = i == count ? 0 : Mathf.Sin(i*2.43f + from.x)*.35f;
                var p = from+n*(length*f)+w*bend;
                bool lit = live || f <= t;
                Quad(prev, p, p+w*.54f, prev+w*.54f, Fade(lit ? fire : red,opacity), Fade(red,0));
                Quad(prev, p, p-w*.54f, prev-w*.54f, Fade(lit ? fire : red,opacity), Fade(red,0));
                Strip(prev, p, w*(live ? .14f : .071f), Fade(lit ? light : fire,opacity));
                if (live && i < count && i%2 == 1)
                {
                    float h = Mathf.Min(halfWidth*1.62f, 1.3f) * (.9f+bend) * opacity;
                    var tip = Vector3.up*h - w*bend;
                    Shard(p, n*(length/count*.52f)+w*.18f, tip, opacity);
                }
                prev = p;
            }
            if (live) return;
            int arrows = Mathf.Clamp(Mathf.FloorToInt(length/2.15f), 1, 9);
            for (int i = 0; i < arrows; ++i)
            {
                var p = from+n*((i+.28f+.61f*t)*length/arrows);
                var back = n*Mathf.Min(.26f,.22f*length/arrows);
                Quad(p, p-back+w*.56f, p-back*.6f, p-back-w*.56f, light, gold);
            }
        }

        public void Wave(Vector3 center, float radius, float halfWidth, float gapAngle, float gapHalf, bool live)
        {
            if (radius <= 0f || halfWidth <= 0f || gapHalf >= Mathf.PI) return;
            center.y = Floor;
            gapHalf = Mathf.Max(0f, gapHalf);
            float inner = Mathf.Max(0f,radius-halfWidth), outer = radius+halfWidth;
            float start = gapAngle+gapHalf, arc = Tau-2f*gapHalf;
            int count = Mathf.Clamp(Mathf.CeilToInt(outer*arc/(high ? .62f : .87f)), 24, 164);
            float step = arc/count;
            var prev = Dir(start);
            var rim = live ? light : gold;
            for (int i = 1; i <= count; ++i)
            {
                var n = Dir(start+step*i);
                var a = center+prev*inner;
                var b = center+n*inner;
                var c = center+n*outer;
                var d = center+prev*outer;
                // Skip the part beyond the two stone parapets, including its upright shards.
                var mid = (n+prev)*.5f;
                if (Mathf.Abs(center.x+mid.x*inner)>6.56f || Mathf.Abs(center.z+mid.z*inner)>13.06f)
                {
                    prev=n;
                    continue;
                }
                Quad(a, b, c, d, Fade(wine, .78f), live ? fire : red);
                Quad(c, d, d-prev*(halfWidth*.28f), c-n*(halfWidth*.28f), rim, fire);
                if (high)
                {
                    Quad(a, b, b+n*(halfWidth*.29f), a+prev*(halfWidth*.29f), gold, wine);
                    var p = center+mid*radius;
                    var wing = (n-prev)*(radius*.49f);
                    if (live)
                    {
                        float h = (i%3 == 1 ? 1.14f : .68f) + .13f*Mathf.Sin(time*10f+i);
                        Shard(p, wing, Vector3.up*h+mid*(halfWidth*.66f), 1f);
                        Gem(p+Vector3.up*(h*.4f),wing*.5f,Vector3.up*(.21f*h),wine,fire);
                        Gem(p+Vector3.up*(h*.4f),wing*.3f,Vector3.up*(.14f*h),gold,light);
                    }
                    else Gem(p, wing*.65f, mid*(halfWidth*.54f), gold, fire);
                }
                prev = n;
            }
            if (gapHalf <= 0f) return;
            // Paired jade gateposts sit on the dangerous side. No triangles bridge the opening.
            for (int sign=-1; sign<=1; sign+=2)
            {
                var n = Dir(gapAngle+sign*gapHalf);
                var side = Left(n)*sign*Mathf.Min(.2f,arc*radius*.15f);
                var p = center+n*radius+side;
                if (Mathf.Abs(p.x)>6.55f || Mathf.Abs(p.z)>13.05f) continue;
                var axis = n*halfWidth;
                Gem(p, axis, side, stone, deep);
                Gem(p, axis*.82f, side*.8f, mint, jade);
                if (high)
                {
                    var lift = Vector3.up*(.52f+.10f*Mathf.Sin(8f*time));
                    Quad(p-side*.53f, p+side*.53f, p+lift+side*.33f, p+lift-side*.33f, jade, Fade(mint,0));
                    Gem(p+lift, side*.9f, Vector3.up*.27f, mint, jade);
                }
            }
        }

        // The same jade gate is visible from inside a returning wave and before its first frame.
        public void Gate(Vector3 p,Vector3 direction,float gap,bool returning)
        {
            p.y=Floor;
            var side=Left(direction);
            var forward=direction*(returning ? -1f : 1f);
            for(int i=0;i<3;i++)
            {
                var a=p+forward*((i-1)*.46f+Mathf.Repeat(time*1.5f,.46f));
                var w=side*(gap*.21f);
                var tail=forward*.26f;
                Quad(a-w-tail,a,a-tail*.52f,a-w-tail*1.52f,deep,mint);
                Quad(a+w-tail,a,a-tail*.52f,a+w-tail*1.52f,deep,mint);
            }
            if(!high) return;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var edge=p+side*(sign*gap*.5f);
                var w=side*.045f;
                Quad(edge-forward*1.45f-w, edge-forward*1.45f+w, edge+w, edge-w, Fade(jade,0), mint);
                Quad(edge-w,edge+w,edge+forward*1.45f+w,edge+forward*1.45f-w, mint, Fade(jade,0));
            }
        }

        public void Halo(Vector3 center, float radius, float progress, bool exposed)
        {
            if (radius <= 0f) return;
            center.y = Floor;
            float t = Mathf.Clamp01(progress);
            var c = exposed ? light : jade;
            Ring(center, .72f*radius, radius, Fade(deep,.24f), Fade(stone,.89f));
            Ring(center, .93f*radius, radius, exposed ? gold : sea, c, .25f*Tau, t*Tau);
            if (!high) return;
            float spin = time*(exposed ? -1.15f : .57f);
            for (int i=0; i<8; i++)
            {
                var n = Dir(spin+i*Tau/8f);
                var w = Left(n);
                var p = center+n*(radius*(exposed ? 1.01f : .84f));
                var axis = n*(radius*(exposed ? .21f : .14f));
                var side = w*(radius*.18f);
                Strip(p-side, p+side, axis, stone);
                Strip(p-side*.89f, p+side*.89f, axis*.82f, exposed ? fire : deep);
                Strip(p-side*.89f+axis*.72f, p+side*.89f+axis*.72f, axis*.14f, gold);
                Gem(p, axis*1.15f, side*.78f, light, gold);
                Gem(p, axis*.77f, side*.51f, c, exposed ? fire : sea);
            }
        }
    }
}
